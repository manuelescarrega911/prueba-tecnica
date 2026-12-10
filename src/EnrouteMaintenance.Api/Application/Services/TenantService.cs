using EnrouteMaintenance.Api.Application.DTOs;
using EnrouteMaintenance.Api.Data;
using EnrouteMaintenance.Api.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EnrouteMaintenance.Api.Application.Services;

public class TenantService(
    AppDbContext dbContext,
    ILogger<TenantService> logger)
{
    public async Task<TenantHistoryResponseDto> GetHistoryAsync(
        int tenantId,
        CancellationToken cancellationToken = default)
    {
        if (tenantId <= 0)
            throw new BadRequestException("El id del inquilino debe ser mayor que cero.");

        var tenant = await dbContext.Tenants
            .AsNoTracking()
            .Where(t => t.Id == tenantId)
            .Select(t => new
            {
                t.Id,
                t.FullName,
                t.Email,
                t.Phone
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (tenant is null)
            throw new NotFoundException($"No se encontro el inquilino con Id {tenantId}.");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var leases = await dbContext.Leases
            .AsNoTracking()
            .Where(l => l.TenantId == tenantId)
            .OrderByDescending(l => l.StartDate)
            .ThenByDescending(l => l.Id)
            .Select(l => new TenantLeaseHistoryDto(
                l.Id,
                l.Unit.PropertyId,
                l.Unit.Property.Name,
                l.UnitId,
                l.Unit.Number,
                l.StartDate,
                l.EndDate,
                l.MonthlyRent,
                l.StartDate <= today && (l.EndDate == null || l.EndDate >= today)))
            .ToListAsync(cancellationToken);

        var requests = await dbContext.MaintenanceRequests
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId)
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .Select(r => new TenantMaintenanceRequestHistoryDto(
                r.Id,
                r.Unit.PropertyId,
                r.Unit.Property.Name,
                r.UnitId,
                r.Unit.Number,
                r.Category,
                r.Priority,
                r.Status,
                r.Description,
                r.CreatedAt,
                r.ClosedAt,
                r.Visits.Count,
                r.Visits.Sum(v => (decimal?)v.Cost) ?? 0m))
            .ToListAsync(cancellationToken);

        logger.LogInformation(
            "Se consulto el historial del inquilino {TenantId}: {LeasesCount} contratos y {RequestsCount} solicitudes",
            tenant.Id,
            leases.Count,
            requests.Count);

        return new TenantHistoryResponseDto(
            tenant.Id,
            tenant.FullName,
            tenant.Email,
            tenant.Phone,
            leases,
            requests);
    }
}