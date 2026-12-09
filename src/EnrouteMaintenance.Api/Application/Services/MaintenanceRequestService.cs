using EnrouteMaintenance.Api.Data;
using EnrouteMaintenance.Api.Application.DTOs;
using EnrouteMaintenance.Api.Domain.Entities;
using EnrouteMaintenance.Api.Domain.Enums;
using EnrouteMaintenance.Api.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EnrouteMaintenance.Api.Application.Services;

public class MaintenanceRequestService(
    AppDbContext dbContext,
    ILogger<MaintenanceRequestService> logger)
{
    public async Task<MaintenanceRequestResponseDto> CreateAsync(
        CreateMaintenanceRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request.UnitId <= 0)
            throw new BadRequestException("El UnitId debe ser mayor que cero.");

        if (request.TenantId <= 0)
            throw new BadRequestException("El TenantId debe ser mayor que cero.");

        if (string.IsNullOrWhiteSpace(request.Category))
            throw new BadRequestException("La categoría es obligatoria.");

        if (!Enum.IsDefined(request.Priority))
            throw new BadRequestException("El valor de prioridad no es válido.");

        if (string.IsNullOrWhiteSpace(request.Description))
            throw new BadRequestException("La descripción es obligatoria.");

        var unitExists = await dbContext.Units
            .AnyAsync(u => u.Id == request.UnitId, cancellationToken);

        if (!unitExists)
            throw new NotFoundException($"No se encontró la unidad con Id {request.UnitId}.");

        var tenantExists = await dbContext.Tenants
            .AnyAsync(t => t.Id == request.TenantId, cancellationToken);

        if (!tenantExists)
            throw new NotFoundException($"No se encontró el inquilino con Id {request.TenantId}.");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var activeLease = await dbContext.Leases
            .AsNoTracking()
            .FirstOrDefaultAsync(
                l => l.UnitId == request.UnitId
                     && l.StartDate <= today
                     && (l.EndDate == null || l.EndDate >= today),
                cancellationToken);

        if (activeLease is null)
            throw new ConflictException($"La unidad {request.UnitId} no tiene un contrato vigente.");

        if (activeLease.TenantId != request.TenantId)
            throw new ConflictException($"El inquilino {request.TenantId} no tiene un contrato vigente en la unidad {request.UnitId}.");

        var entity = new MaintenanceRequest
        {
            UnitId = request.UnitId,
            TenantId = request.TenantId,
            TechnicianId = null,
            Category = request.Category.Trim(),
            Priority = request.Priority,
            Status = RequestStatus.Abierta,
            Description = request.Description.Trim(),
            CreatedAt = DateTime.UtcNow,
            ClosedAt = null
        };

        dbContext.MaintenanceRequests.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Solicitud de mantenimiento {RequestId} creada para la unidad {UnitId} por el inquilino {TenantId}",
            entity.Id,
            entity.UnitId,
            entity.TenantId);

        return new MaintenanceRequestResponseDto(
            entity.Id,
            entity.UnitId,
            entity.TenantId,
            entity.TechnicianId,
            entity.Category,
            entity.Priority,
            entity.Status,
            entity.Description,
            entity.CreatedAt,
            entity.ClosedAt);
    }

    public async Task<MaintenanceRequestResponseDto> UpdateStatusAsync(
        int id,
        UpdateMaintenanceRequestStatusDto request,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new BadRequestException("El Id de la solicitud debe ser mayor que cero.");

        if (!Enum.IsDefined(request.Status))
            throw new BadRequestException("El valor de estado no es válido.");

        var entity = await dbContext.MaintenanceRequests
            .Include(r => r.Visits)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (entity is null)
            throw new NotFoundException($"No se encontró la solicitud de mantenimiento con Id {id}.");

        if (!IsValidTransition(entity.Status, request.Status))
            throw new ConflictException($"No es válida la transición de estado de '{entity.Status}' a '{request.Status}'.");

        if (request.Status == RequestStatus.Asignada)
        {
            if (!request.TechnicianId.HasValue || request.TechnicianId.Value <= 0)
                throw new BadRequestException("Debe enviar un TechnicianId válido para asignar la solicitud.");

            var technician = await dbContext.Technicians
                .FirstOrDefaultAsync(t => t.Id == request.TechnicianId.Value, cancellationToken);

            if (technician is null)
                throw new NotFoundException($"No se encontró el técnico con Id {request.TechnicianId.Value}.");

            if (!technician.IsActive)
                throw new ConflictException($"El técnico con Id {technician.Id} no está activo.");

            entity.TechnicianId = technician.Id;
        }

        if (request.Status == RequestStatus.Cerrada)
        {
            var hasVisits = await dbContext.Visits
                .AnyAsync(v => v.MaintenanceRequestId == id, cancellationToken);

            if (!hasVisits && entity.Visits.Count == 0)
                throw new ConflictException("No se puede cerrar una solicitud sin al menos una visita registrada.");

            entity.ClosedAt = DateTime.UtcNow;
        }

        entity.Status = request.Status;
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Solicitud de mantenimiento {RequestId} actualizada a estado {Status}",
            entity.Id,
            entity.Status);

        return new MaintenanceRequestResponseDto(
            entity.Id,
            entity.UnitId,
            entity.TenantId,
            entity.TechnicianId,
            entity.Category,
            entity.Priority,
            entity.Status,
            entity.Description,
            entity.CreatedAt,
            entity.ClosedAt);
    }

    private static bool IsValidTransition(RequestStatus current, RequestStatus next) => (current, next) switch
    {
        (RequestStatus.Abierta, RequestStatus.Asignada) => true,
        (RequestStatus.Abierta, RequestStatus.Cancelada) => true,
        (RequestStatus.Asignada, RequestStatus.EnProgreso) => true,
        (RequestStatus.Asignada, RequestStatus.Cancelada) => true,
        (RequestStatus.EnProgreso, RequestStatus.Cerrada) => true,
        _ => false
    };
}