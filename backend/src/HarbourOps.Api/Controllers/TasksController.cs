using HarbourOps.Api.Dtos;
using HarbourOps.Api.Services;
using Microsoft.AspNetCore.Mvc;
using TaskStatus = HarbourOps.Api.Domain.TaskStatus;

namespace HarbourOps.Api.Controllers;

[ApiController]
[Route("api")]
public class TasksController(IMaintenanceService service) : ControllerBase
{
    [HttpGet("tasks")]
    public Task<IReadOnlyList<TaskDto>> Get([FromQuery] int? vesselId, [FromQuery] TaskStatus? status, CancellationToken ct)
        => service.GetTasksAsync(vesselId, status, ct);

    [HttpPost("tasks")]
    public async Task<ActionResult<TaskDto>> Create(CreateTaskRequest req, CancellationToken ct)
    {
        var task = await service.CreateTaskAsync(req, ct);
        return Created($"/api/tasks/{task.Id}", task);
    }

    [HttpPost("tasks/{id:int}/complete")]
    public Task<CompleteTaskResponse> Complete(int id, CompleteTaskRequest req, CancellationToken ct)
        => service.CompleteTaskAsync(id, req.CompletedBy, ct);

    [HttpGet("dashboard")]
    public Task<DashboardDto> Dashboard(CancellationToken ct) => service.GetDashboardAsync(ct);
}
