using EnrouteMaintenance.Api.Application.DTOs;
using EnrouteMaintenance.Api.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace EnrouteMaintenance.Api.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController(ReportService reportService) : ControllerBase
{
    [HttpGet("properties-summary")]
    [ProducesResponseType(typeof(IReadOnlyList<PropertySummaryItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<PropertySummaryItemDto>>> GetPropertiesSummary(
        [FromQuery] PropertySummaryFilterDto filter,
        CancellationToken cancellationToken)
    {
        var summary = await reportService.GetPropertiesSummaryAsync(filter, cancellationToken);
        return Ok(summary);
    }

    [HttpGet("technicians-workload")]
    [ProducesResponseType(typeof(IReadOnlyList<TechnicianWorkloadItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TechnicianWorkloadItemDto>>> GetTechniciansWorkload(
        CancellationToken cancellationToken)
    {
        var workload = await reportService.GetTechniciansWorkloadAsync(cancellationToken);
        return Ok(workload);
    }
}