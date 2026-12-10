using EnrouteMaintenance.Api.Application.DTOs;
using EnrouteMaintenance.Api.Data;
using EnrouteMaintenance.Api.Domain.Enums;
using EnrouteMaintenance.Api.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EnrouteMaintenance.Api.Application.Services;

public class ReportService(
    AppDbContext dbContext,
    ILogger<ReportService> logger)
{
    public async Task<IReadOnlyList<PropertySummaryItemDto>> GetPropertiesSummaryAsync(
        PropertySummaryFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        if (filter.From.HasValue && filter.To.HasValue && filter.From.Value > filter.To.Value)
            throw new BadRequestException("La fecha 'from' no puede ser mayor que la fecha 'to'.");

        var from = filter.From;
        var to = filter.To;

        var properties = await dbContext.Properties
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .Select(p => new { p.Id, p.Name })
            .ToListAsync(cancellationToken);

        var requestsQuery = dbContext.MaintenanceRequests
            .AsNoTracking()
            .AsQueryable();

        if (from.HasValue)
            requestsQuery = requestsQuery.Where(r => r.CreatedAt >= from.Value);

        if (to.HasValue)
            requestsQuery = requestsQuery.Where(r => r.CreatedAt <= to.Value);

        var requests = await requestsQuery
            .Select(r => new
            {
                r.Id,
                PropertyId = r.Unit.PropertyId,
                r.Status,
                r.CreatedAt,
                r.ClosedAt
            })
            .ToListAsync(cancellationToken);

        var visitsQuery = dbContext.Visits
            .AsNoTracking()
            .AsQueryable();

        if (from.HasValue)
            visitsQuery = visitsQuery.Where(v => v.VisitDate >= from.Value);

        if (to.HasValue)
            visitsQuery = visitsQuery.Where(v => v.VisitDate <= to.Value);

        var visits = await visitsQuery
            .Select(v => new
            {
                PropertyId = v.MaintenanceRequest.Unit.PropertyId,
                v.Cost
            })
            .ToListAsync(cancellationToken);

        var requestsByProperty = requests.GroupBy(r => r.PropertyId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var visitsCostByProperty = visits.GroupBy(v => v.PropertyId)
            .ToDictionary(g => g.Key, g => g.Sum(v => v.Cost));

        var result = properties.Select(p =>
        {
            var propRequests = requestsByProperty.TryGetValue(p.Id, out var list) ? list : [];

            var openCount = propRequests.Count(r => r.Status == RequestStatus.Abierta);

            var closedRequests = propRequests
                .Where(r => r.Status == RequestStatus.Cerrada && r.ClosedAt.HasValue)
                .ToList();

            var closedCount = closedRequests.Count;

            double? avgHours = closedCount > 0
                ? Math.Round(
                    closedRequests.Average(r => (r.ClosedAt!.Value - r.CreatedAt).TotalHours),
                    2)
                : null;

            var totalCost = visitsCostByProperty.TryGetValue(p.Id, out var cost) ? cost : 0m;

            return new PropertySummaryItemDto(
                p.Id,
                p.Name,
                openCount,
                closedCount,
                avgHours,
                totalCost);
        }).ToList();

        logger.LogInformation(
            "Se genero el reporte properties-summary para {PropertiesCount} propiedades (From: {From}, To: {To})",
            result.Count,
            from,
            to);

        return result;
    }
}