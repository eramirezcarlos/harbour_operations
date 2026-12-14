using HarbourOps.Api.Dtos;
using HarbourOps.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskStatus = HarbourOps.Api.Domain.TaskStatus;

namespace HarbourOps.Api.Controllers;

// Reading is public so visitors can explore the demo. Writes fall under the
// default Admin-only policy set in Program.cs.
[ApiController]
[Route("api")]
public class TasksController(IMaintenanceService service) : ControllerBase
{
    [HttpGet("tasks")]
    [AllowAnonymous]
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
    [AllowAnonymous]
    public Task<DashboardDto> Dashboard(CancellationToken ct) => service.GetDashboardAsync(ct);
}
