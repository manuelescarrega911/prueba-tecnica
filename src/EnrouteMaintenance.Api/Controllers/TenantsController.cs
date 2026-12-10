using EnrouteMaintenance.Api.Application.DTOs;
using EnrouteMaintenance.Api.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace EnrouteMaintenance.Api.Controllers;

[ApiController]
[Route("api/tenants")]
public class TenantsController(TenantService tenantService) : ControllerBase
{
    [HttpGet("{id:int}/history")]
    [ProducesResponseType(typeof(TenantHistoryResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TenantHistoryResponseDto>> GetHistory(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var history = await tenantService.GetHistoryAsync(id, cancellationToken);
        return Ok(history);
    }
}