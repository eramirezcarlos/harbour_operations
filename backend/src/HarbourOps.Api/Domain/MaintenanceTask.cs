namespace HarbourOps.Api.Domain;

public class MaintenanceTask
{
    public int Id { get; set; }
    public int VesselId { get; set; }
    public Vessel? Vessel { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Normal;

    public DateOnly DueDate { get; set; }

    /// <summary>When set, completing the task schedules the next occurrence this many days later.</summary>
    public int? RecurrenceDays { get; set; }

    public DateTime? CompletedAtUtc { get; set; }
    public string? CompletedBy { get; set; }

    public bool IsCompleted => CompletedAtUtc.HasValue;
}

public enum TaskPriority
{
    Low,
    Normal,
    High,
    Critical
}

public enum TaskStatus
{
    Upcoming,
    DueSoon,
    Overdue,
    Completed
}
