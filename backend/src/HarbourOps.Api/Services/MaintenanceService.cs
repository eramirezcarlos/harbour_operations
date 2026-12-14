using HarbourOps.Api.Data;
using HarbourOps.Api.Domain;
using HarbourOps.Api.Dtos;
using Microsoft.EntityFrameworkCore;
using TaskStatus = HarbourOps.Api.Domain.TaskStatus;

namespace HarbourOps.Api.Services;

public interface IMaintenanceService
{
    Task<IReadOnlyList<VesselDto>> GetVesselsAsync(CancellationToken ct);
    Task<VesselDto> CreateVesselAsync(CreateVesselRequest req, CancellationToken ct);
    Task<IReadOnlyList<TaskDto>> GetTasksAsync(int? vesselId, TaskStatus? status, CancellationToken ct);
    Task<TaskDto> CreateTaskAsync(CreateTaskRequest req, CancellationToken ct);
    Task<CompleteTaskResponse> CompleteTaskAsync(int taskId, string completedBy, CancellationToken ct);
    Task<DashboardDto> GetDashboardAsync(CancellationToken ct);
}

public class MaintenanceService(HarbourDbContext db, TimeProvider clock) : IMaintenanceService
{
    private DateOnly Today => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

    public async Task<IReadOnlyList<VesselDto>> GetVesselsAsync(CancellationToken ct)
    {
        var today = Today;
        return await db.Vessels.AsNoTracking()
            .OrderBy(v => v.Name)
            .Select(v => new VesselDto(
                v.Id, v.Name, v.ImoNumber, v.Type, v.HomePort,
                v.Tasks.Count(t => t.CompletedAtUtc == null),
                v.Tasks.Count(t => t.CompletedAtUtc == null && t.DueDate < today)))
            .ToListAsync(ct);
    }

    public async Task<VesselDto> CreateVesselAsync(CreateVesselRequest req, CancellationToken ct)
    {
        var imo = req.ImoNumber.Trim();
        if (!MaintenanceRules.IsValidImo(imo))
            throw new DomainException("ImoNumber must be a valid 7-digit IMO number.");
        if (await db.Vessels.AnyAsync(v => v.ImoNumber == imo, ct))
            throw new DomainException($"A vessel with IMO {imo} already exists.");

        var vessel = new Vessel { Name = req.Name.Trim(), ImoNumber = imo, Type = req.Type, HomePort = req.HomePort?.Trim() ?? "" };
        db.Vessels.Add(vessel);
        await db.SaveChangesAsync(ct);
        return new VesselDto(vessel.Id, vessel.Name, vessel.ImoNumber, vessel.Type, vessel.HomePort, 0, 0);
    }

    public async Task<IReadOnlyList<TaskDto>> GetTasksAsync(int? vesselId, TaskStatus? status, CancellationToken ct)
    {
        var query = db.MaintenanceTasks.AsNoTracking().Include(t => t.Vessel).AsQueryable();
        if (vesselId is not null) query = query.Where(t => t.VesselId == vesselId);

        var today = Today;
        var soon = today.AddDays(MaintenanceRules.DueSoonWindowDays);
        // Filter in SQL so we don't pull every task into memory.
        query = status switch
        {
            TaskStatus.Completed => query.Where(t => t.CompletedAtUtc != null),
            TaskStatus.Overdue => query.Where(t => t.CompletedAtUtc == null && t.DueDate < today),
            TaskStatus.DueSoon => query.Where(t => t.CompletedAtUtc == null && t.DueDate >= today && t.DueDate <= soon),
            TaskStatus.Upcoming => query.Where(t => t.CompletedAtUtc == null && t.DueDate > soon),
            _ => query
        };

        var tasks = await query.OrderBy(t => t.CompletedAtUtc != null).ThenBy(t => t.DueDate).ToListAsync(ct);
        return tasks.Select(t => ToDto(t, today)).ToList();
    }

    public async Task<TaskDto> CreateTaskAsync(CreateTaskRequest req, CancellationToken ct)
    {
        MaintenanceRules.Validate(req.Title, req.DueDate, req.RecurrenceDays, Today);
        var vessel = await db.Vessels.FindAsync([req.VesselId], ct)
                     ?? throw new NotFoundException($"Vessel {req.VesselId} not found.");

        var task = new MaintenanceTask
        {
            VesselId = vessel.Id, Vessel = vessel, Title = req.Title.Trim(), Notes = req.Notes,
            Priority = req.Priority, DueDate = req.DueDate, RecurrenceDays = req.RecurrenceDays
        };
        db.MaintenanceTasks.Add(task);
        await db.SaveChangesAsync(ct);
        return ToDto(task, Today);
    }

    public async Task<CompleteTaskResponse> CompleteTaskAsync(int taskId, string completedBy, CancellationToken ct)
    {
        var task = await db.MaintenanceTasks.Include(t => t.Vessel).FirstOrDefaultAsync(t => t.Id == taskId, ct)
                   ?? throw new NotFoundException($"Task {taskId} not found.");

        var next = MaintenanceRules.Complete(task, clock.GetUtcNow().UtcDateTime, completedBy);
        if (next is not null)
        {
            next.Vessel = task.Vessel;
            db.MaintenanceTasks.Add(next);
        }

        await db.SaveChangesAsync(ct);
        return new CompleteTaskResponse(ToDto(task, Today), next is null ? null : ToDto(next, Today));
    }

    public async Task<DashboardDto> GetDashboardAsync(CancellationToken ct)
    {
        var today = Today;
        var soon = today.AddDays(MaintenanceRules.DueSoonWindowDays);
        var open = db.MaintenanceTasks.AsNoTracking().Where(t => t.CompletedAtUtc == null);

        var attention = await open.Include(t => t.Vessel)
            .Where(t => t.DueDate <= soon)
            .OrderBy(t => t.DueDate)
            .Take(10)
            .ToListAsync(ct);

        return new DashboardDto(
            await db.Vessels.CountAsync(ct),
            await open.CountAsync(ct),
            await open.CountAsync(t => t.DueDate < today, ct),
            await open.CountAsync(t => t.DueDate >= today && t.DueDate <= soon, ct),
            attention.Select(t => ToDto(t, today)).ToList());
    }

    private static TaskDto ToDto(MaintenanceTask t, DateOnly today) => new(
        t.Id, t.VesselId, t.Vessel?.Name ?? "", t.Title, t.Notes, t.Priority, t.DueDate,
        t.RecurrenceDays, MaintenanceRules.GetStatus(t, today), t.CompletedAtUtc, t.CompletedBy);
}

public class NotFoundException(string message) : Exception(message);
