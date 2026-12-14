using System.ComponentModel.DataAnnotations;
using HarbourOps.Api.Domain;
using TaskStatus = HarbourOps.Api.Domain.TaskStatus;

namespace HarbourOps.Api.Dtos;

public record VesselDto(int Id, string Name, string ImoNumber, VesselType Type, string HomePort, int OpenTasks, int OverdueTasks);

public record CreateVesselRequest(
    [Required, MaxLength(120)] string Name,
    [Required, MaxLength(7)] string ImoNumber,
    VesselType Type,
    [MaxLength(120)] string HomePort);

public record TaskDto(
    int Id, int VesselId, string VesselName, string Title, string? Notes, TaskPriority Priority,
    DateOnly DueDate, int? RecurrenceDays, TaskStatus Status, DateTime? CompletedAtUtc, string? CompletedBy);

public record CreateTaskRequest(
    int VesselId,
    [Required, MaxLength(200)] string Title,
    [MaxLength(2000)] string? Notes,
    TaskPriority Priority,
    DateOnly DueDate,
    [Range(1, 3650)] int? RecurrenceDays);

public record CompleteTaskRequest([Required, MaxLength(120)] string CompletedBy);

public record CompleteTaskResponse(TaskDto Completed, TaskDto? NextOccurrence);

public record DashboardDto(int Vessels, int OpenTasks, int Overdue, int DueSoon, IReadOnlyList<TaskDto> Attention);

public record LoginRequest(
    [Required, MaxLength(100)] string Username,
    [Required, MaxLength(200)] string Password);

public record CurrentUserDto(string? Username);
