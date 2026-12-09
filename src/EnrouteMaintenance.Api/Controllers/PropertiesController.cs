using EnrouteMaintenance.Api.Application.DTOs;
using EnrouteMaintenance.Api.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace EnrouteMaintenance.Api.Controllers;

[ApiController]
[Route("api/properties")]
public class PropertiesController(
    PropertyService propertyService) : ControllerBase
{
    [HttpGet("{id:int}/units")]
    [ProducesResponseType(typeof(IReadOnlyList<PropertyUnitDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<PropertyUnitDto>>> GetUnits(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var units = await propertyService.GetUnitsByPropertyAsync(id, cancellationToken);
        return Ok(units);
    }
}