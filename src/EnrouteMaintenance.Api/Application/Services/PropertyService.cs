using EnrouteMaintenance.Api.Application.DTOs;
using EnrouteMaintenance.Api.Data;
using EnrouteMaintenance.Api.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EnrouteMaintenance.Api.Application.Services;

public class PropertyService(
    AppDbContext dbContext,
    ILogger<PropertyService> logger)
{
    public async Task<IReadOnlyList<PropertyUnitDto>> GetUnitsByPropertyAsync(
        int propertyId,
        CancellationToken cancellationToken = default)
    {
        if (propertyId <= 0)
            throw new BadRequestException("El Id de la propiedad debe ser mayor que cero.");

        var propertyExists = await dbContext.Properties
            .AsNoTracking()
            .AnyAsync(p => p.Id == propertyId, cancellationToken);

        if (!propertyExists)
            throw new NotFoundException($"No se encontró la propiedad con Id {propertyId}.");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var units = await dbContext.Units
            .AsNoTracking()
            .Where(u => u.PropertyId == propertyId)
            .OrderBy(u => u.Floor)
            .ThenBy(u => u.Number)
            .Select(u => new PropertyUnitDto(
                u.Id,
                u.PropertyId,
                u.Number,
                u.Floor,
                u.Type,
                u.Leases
                    .Where(l => l.StartDate <= today && (l.EndDate == null || l.EndDate >= today))
                    .OrderByDescending(l => l.StartDate)
                    .Select(l => new CurrentTenantDto(
                        l.Tenant.Id,
                        l.Tenant.FullName,
                        l.Tenant.Email,
                        l.Tenant.Phone,
                        l.StartDate,
                        l.EndDate))
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

        logger.LogInformation(
            "Se consultaron {UnitCount} unidades para la propiedad {PropertyId}",
            units.Count,
            propertyId);

        return units;
    }
}