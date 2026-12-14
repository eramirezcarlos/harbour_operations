using HarbourOps.Api.Dtos;
using HarbourOps.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HarbourOps.Api.Controllers;

[ApiController]
[Route("api/vessels")]
public class VesselsController(IMaintenanceService service) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<VesselDto>> Get(CancellationToken ct) => service.GetVesselsAsync(ct);

    [HttpPost]
    public async Task<ActionResult<VesselDto>> Create(CreateVesselRequest req, CancellationToken ct)
    {
        var vessel = await service.CreateVesselAsync(req, ct);
        return Created($"/api/vessels/{vessel.Id}", vessel);
    }
}
