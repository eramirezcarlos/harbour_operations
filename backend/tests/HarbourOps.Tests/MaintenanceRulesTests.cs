using HarbourOps.Api.Domain;
using HarbourOps.Api.Services;
using TaskStatus = HarbourOps.Api.Domain.TaskStatus;

namespace HarbourOps.Tests;

public class MaintenanceRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 12);

    [Theory]
    [InlineData(-1, TaskStatus.Overdue)]
    [InlineData(0, TaskStatus.DueSoon)]
    [InlineData(7, TaskStatus.DueSoon)]
    [InlineData(8, TaskStatus.Upcoming)]
    public void GetStatus_uses_due_date_relative_to_today(int offsetDays, TaskStatus expected)
    {
        var task = new MaintenanceTask { DueDate = Today.AddDays(offsetDays) };
        Assert.Equal(expected, MaintenanceRules.GetStatus(task, Today));
    }

    [Fact]
    public void GetStatus_completed_wins_even_if_past_due()
    {
        var task = new MaintenanceTask { DueDate = Today.AddDays(-30), CompletedAtUtc = DateTime.UtcNow };
        Assert.Equal(TaskStatus.Completed, MaintenanceRules.GetStatus(task, Today));
    }

    [Fact]
    public void Complete_recurring_task_schedules_next_from_completion_date()
    {
        var task = new MaintenanceTask { VesselId = 4, Title = "Oil change", DueDate = Today.AddDays(-10), RecurrenceDays = 30 };
        var completedAt = new DateTime(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

        var next = MaintenanceRules.Complete(task, completedAt, "  Chief Engineer ");

        Assert.True(task.IsCompleted);
        Assert.Equal("Chief Engineer", task.CompletedBy);
        Assert.NotNull(next);
        Assert.Equal(new DateOnly(2027, 1, 11), next!.DueDate);
        Assert.Equal(4, next.VesselId);
        Assert.False(next.IsCompleted);
    }

    [Fact]
    public void Complete_one_off_task_returns_no_next_occurrence()
    {
        var task = new MaintenanceTask { Title = "Repaint hull", DueDate = Today };
        Assert.Null(MaintenanceRules.Complete(task, DateTime.UtcNow, "Bosun"));
    }

    [Fact]
    public void Complete_twice_is_rejected()
    {
        var task = new MaintenanceTask { Title = "x", DueDate = Today, CompletedAtUtc = DateTime.UtcNow };
        Assert.Throws<DomainException>(() => MaintenanceRules.Complete(task, DateTime.UtcNow, "Bosun"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Complete_requires_who_did_it(string by)
    {
        var task = new MaintenanceTask { Title = "x", DueDate = Today };
        Assert.Throws<DomainException>(() => MaintenanceRules.Complete(task, DateTime.UtcNow, by));
        Assert.False(task.IsCompleted);
    }

    [Theory]
    [InlineData("", 0, null)]
    [InlineData("Inspect", 0, 0)]
    [InlineData("Inspect", 0, -5)]
    [InlineData("Inspect", -400, null)]
    public void Validate_rejects_bad_input(string title, int dueOffset, int? recurrence)
    {
        Assert.Throws<DomainException>(() => MaintenanceRules.Validate(title, Today.AddDays(dueOffset), recurrence, Today));
    }

    [Theory]
    [InlineData("9074729", true)]
    [InlineData("9176187", true)]
    [InlineData("9074728", false)]
    [InlineData("907472", false)]
    [InlineData("90747A9", false)]
    public void IsValidImo_checks_length_digits_and_check_digit(string imo, bool expected)
    {
        Assert.Equal(expected, MaintenanceRules.IsValidImo(imo));
    }
}
