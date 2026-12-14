using HarbourOps.Api.Data;
using HarbourOps.Api.Domain;
using HarbourOps.Api.Dtos;
using HarbourOps.Api.Services;
using Microsoft.EntityFrameworkCore;
using TaskStatus = HarbourOps.Api.Domain.TaskStatus;

namespace HarbourOps.Tests;

public class MaintenanceServiceTests
{
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static (MaintenanceService svc, HarbourDbContext db) Create()
    {
        var db = new HarbourDbContext(new DbContextOptionsBuilder<HarbourDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 12, 12, 0, 0, TimeSpan.Zero));
        return (new MaintenanceService(db, clock), db);
    }

    [Fact]
    public async Task CreateVessel_rejects_duplicate_imo()
    {
        var (svc, _) = Create();
        await svc.CreateVesselAsync(new CreateVesselRequest("Tug A", "9074729", VesselType.Tug, "Vancouver"), default);

        await Assert.ThrowsAsync<DomainException>(() =>
            svc.CreateVesselAsync(new CreateVesselRequest("Tug B", "9074729", VesselType.Tug, "Seattle"), default));
    }

    [Fact]
    public async Task CreateTask_for_missing_vessel_is_not_found()
    {
        var (svc, _) = Create();
        await Assert.ThrowsAsync<NotFoundException>(() =>
            svc.CreateTaskAsync(new CreateTaskRequest(999, "Inspect", null, TaskPriority.Normal, new DateOnly(2026, 12, 20), null), default));
    }

    [Fact]
    public async Task CompleteTask_creates_next_occurrence_and_dashboard_updates()
    {
        var (svc, db) = Create();
        var vessel = await svc.CreateVesselAsync(new CreateVesselRequest("Tug A", "9074729", VesselType.Tug, "Vancouver"), default);
        var task = await svc.CreateTaskAsync(new CreateTaskRequest(vessel.Id, "Oil change", null, TaskPriority.High, new DateOnly(2026, 12, 1), 90), default);

        var before = await svc.GetDashboardAsync(default);
        Assert.Equal(1, before.Overdue);

        var result = await svc.CompleteTaskAsync(task.Id, "Chief Engineer", default);

        Assert.Equal(TaskStatus.Completed, result.Completed.Status);
        Assert.NotNull(result.NextOccurrence);
        Assert.Equal(new DateOnly(2027, 3, 12), result.NextOccurrence!.DueDate);
        Assert.Equal(2, await db.MaintenanceTasks.CountAsync());

        var after = await svc.GetDashboardAsync(default);
        Assert.Equal(0, after.Overdue);
        Assert.Equal(1, after.OpenTasks);
    }

    [Fact]
    public async Task GetTasks_filters_by_status()
    {
        var (svc, _) = Create();
        var v = await svc.CreateVesselAsync(new CreateVesselRequest("Tug A", "9074729", VesselType.Tug, "Vancouver"), default);
        await svc.CreateTaskAsync(new CreateTaskRequest(v.Id, "Late", null, TaskPriority.Normal, new DateOnly(2026, 12, 1), null), default);
        await svc.CreateTaskAsync(new CreateTaskRequest(v.Id, "Soon", null, TaskPriority.Normal, new DateOnly(2026, 12, 15), null), default);
        await svc.CreateTaskAsync(new CreateTaskRequest(v.Id, "Later", null, TaskPriority.Normal, new DateOnly(2027, 2, 1), null), default);

        var overdue = await svc.GetTasksAsync(null, TaskStatus.Overdue, default);
        var dueSoon = await svc.GetTasksAsync(null, TaskStatus.DueSoon, default);

        Assert.Equal("Late", Assert.Single(overdue).Title);
        Assert.Equal("Soon", Assert.Single(dueSoon).Title);
    }
}
