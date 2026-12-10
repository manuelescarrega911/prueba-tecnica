using EnrouteMaintenance.Api.Application.DTOs;
using EnrouteMaintenance.Api.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace EnrouteMaintenance.Api.Controllers;

[ApiController]
[Route("api/maintenance-requests")]
public class MaintenanceRequestsController(
    MaintenanceRequestService service,
    VisitService visitService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(MaintenanceRequestResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MaintenanceRequestResponseDto>> Create(
        [FromBody] CreateMaintenanceRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await service.CreateAsync(request, cancellationToken);
        return Created($"/api/maintenance-requests/{created.Id}", created);
    }

    [HttpPost("{id:int}/visits")]
    [ProducesResponseType(typeof(VisitResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VisitResponseDto>> CreateVisit(
        [FromRoute] int id,
        [FromBody] CreateVisitDto request,
        CancellationToken cancellationToken)
    {
        var created = await visitService.CreateAsync(id, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(MaintenanceRequestResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MaintenanceRequestResponseDto>> UpdateStatus(
        [FromRoute] int id,
        [FromBody] UpdateMaintenanceRequestStatusDto request,
        CancellationToken cancellationToken = default)
    {
        var updated = await service.UpdateStatusAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<MaintenanceRequestListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResultDto<MaintenanceRequestListItemDto>>> GetAll(
        [FromQuery] MaintenanceRequestFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var result = await service.GetPagedAsync(filter, cancellationToken);
        return Ok(result);
    }
}