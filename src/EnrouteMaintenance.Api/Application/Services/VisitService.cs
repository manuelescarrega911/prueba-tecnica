using EnrouteMaintenance.Api.Application.DTOs;
using EnrouteMaintenance.Api.Data;
using EnrouteMaintenance.Api.Domain.Entities;
using EnrouteMaintenance.Api.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EnrouteMaintenance.Api.Application.Services;

public class VisitService(
    AppDbContext dbContext,
    ILogger<VisitService> logger)
{
    public async Task<VisitResponseDto> CreateAsync(
        int maintenanceRequestId,
        CreateVisitDto request,
        CancellationToken cancellationToken = default)
    {
        if (maintenanceRequestId <= 0)
            throw new BadRequestException("El Id de la solicitud debe ser mayor que cero.");

        if (request.TechnicianId <= 0)
            throw new BadRequestException("El TechnicianId debe ser mayor que cero.");

        if (request.Cost < 0)
            throw new BadRequestException("El costo de la visita no puede ser negativo.");

        var requestExists = await dbContext.MaintenanceRequests
            .AnyAsync(mr => mr.Id == maintenanceRequestId, cancellationToken);

        if (!requestExists)
            throw new NotFoundException($"No se encontró la solicitud de mantenimiento con Id {maintenanceRequestId}.");

        var technicianExists = await dbContext.Technicians
            .AnyAsync(t => t.Id == request.TechnicianId, cancellationToken);

        if (!technicianExists)
            throw new NotFoundException($"No se encontró el técnico con Id {request.TechnicianId}.");

        var entity = new Visit
        {
            MaintenanceRequestId = maintenanceRequestId,
            TechnicianId = request.TechnicianId,
            VisitDate = request.VisitDate ?? DateTime.UtcNow,
            Notes = request.Notes?.Trim() ?? string.Empty,
            Cost = request.Cost
        };

        dbContext.Visits.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Visita {VisitId} registrada para la solicitud {MaintenanceRequestId} con costo {Cost}",
            entity.Id,
            entity.MaintenanceRequestId,
            entity.Cost);

        return new VisitResponseDto(
            entity.Id,
            entity.MaintenanceRequestId,
            entity.TechnicianId,
            entity.VisitDate,
            entity.Notes,
            entity.Cost);
    }
}