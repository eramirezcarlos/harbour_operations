using HarbourOps.Api.Domain;
using TaskStatus = HarbourOps.Api.Domain.TaskStatus;

namespace HarbourOps.Api.Services;

/// <summary>
/// Pure business rules for maintenance tasks. No I/O, so it is easy to unit test.
/// </summary>
public static class MaintenanceRules
{
    public const int DueSoonWindowDays = 7;

    public static TaskStatus GetStatus(MaintenanceTask task, DateOnly today)
    {
        if (task.IsCompleted) return TaskStatus.Completed;
        if (task.DueDate < today) return TaskStatus.Overdue;
        if (task.DueDate <= today.AddDays(DueSoonWindowDays)) return TaskStatus.DueSoon;
        return TaskStatus.Upcoming;
    }

    /// <summary>
    /// Marks a task complete and, for recurring tasks, returns the next occurrence.
    /// The next due date is based on the completion date, not the old due date, so a
    /// late completion does not leave the next occurrence already overdue.
    /// </summary>
    public static MaintenanceTask? Complete(MaintenanceTask task, DateTime completedAtUtc, string completedBy)
    {
        if (task.IsCompleted)
            throw new DomainException("Task is already completed.");
        if (string.IsNullOrWhiteSpace(completedBy))
            throw new DomainException("CompletedBy is required.");

        task.CompletedAtUtc = completedAtUtc;
        task.CompletedBy = completedBy.Trim();

        if (task.RecurrenceDays is not { } days) return null;

        return new MaintenanceTask
        {
            VesselId = task.VesselId,
            Title = task.Title,
            Notes = task.Notes,
            Priority = task.Priority,
            RecurrenceDays = days,
            DueDate = DateOnly.FromDateTime(completedAtUtc).AddDays(days)
        };
    }

    public static void Validate(string title, DateOnly dueDate, int? recurrenceDays, DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title is required.");
        if (title.Length > 200)
            throw new DomainException("Title must be 200 characters or fewer.");
        if (recurrenceDays is <= 0 or > 3650)
            throw new DomainException("RecurrenceDays must be between 1 and 3650.");
        if (dueDate < today.AddYears(-1))
            throw new DomainException("Due date cannot be more than a year in the past.");
    }

    public static bool IsValidImo(string imo)
    {
        // IMO check digit: first six digits weighted 7..2, sum mod 10 equals the 7th digit.
        if (imo.Length != 7 || !imo.All(char.IsDigit)) return false;
        var sum = 0;
        for (var i = 0; i < 6; i++) sum += (imo[i] - '0') * (7 - i);
        return sum % 10 == imo[6] - '0';
    }
}

public class DomainException(string message) : Exception(message);
