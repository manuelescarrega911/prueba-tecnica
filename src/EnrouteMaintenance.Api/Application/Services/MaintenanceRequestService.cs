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

    public async Task<PagedResultDto<MaintenanceRequestListItemDto>> GetPagedAsync(
        MaintenanceRequestFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        if (filter.Page <= 0)
            throw new BadRequestException("El número de página (page) debe ser mayor que cero.");

        if (filter.PageSize <= 0 || filter.PageSize > 100)
            throw new BadRequestException("El tamaño de página (pageSize) debe estar entre 1 y 100.");

        if (filter.PropertyId.HasValue && filter.PropertyId.Value <= 0)
            throw new BadRequestException("El propertyId debe ser mayor que cero.");

        if (filter.Status.HasValue && !Enum.IsDefined(filter.Status.Value))
            throw new BadRequestException("El valor de estado (status) no es válido.");

        if (filter.Priority.HasValue && !Enum.IsDefined(filter.Priority.Value))
            throw new BadRequestException("El valor de prioridad (priority) no es válido.");

        if (filter.From.HasValue && filter.To.HasValue && filter.From.Value > filter.To.Value)
            throw new BadRequestException("La fecha 'from' no puede ser mayor que 'to'.");

        var query = dbContext.MaintenanceRequests
            .AsNoTracking()
            .AsQueryable();

        if (filter.Status.HasValue)
            query = query.Where(r => r.Status == filter.Status.Value);

        if (filter.Priority.HasValue)
            query = query.Where(r => r.Priority == filter.Priority.Value);

        if (filter.PropertyId.HasValue)
            query = query.Where(r => r.Unit.PropertyId == filter.PropertyId.Value);

        if (filter.From.HasValue)
            query = query.Where(r => r.CreatedAt >= filter.From.Value);

        if (filter.To.HasValue)
            query = query.Where(r => r.CreatedAt <= filter.To.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)filter.PageSize);

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(r => new MaintenanceRequestListItemDto(
                r.Id,
                r.Unit.PropertyId,
                r.Unit.Property.Name,
                r.UnitId,
                r.Unit.Number,
                r.TenantId,
                r.Tenant.FullName,
                r.TechnicianId,
                r.Technician != null ? r.Technician.Name : null,
                r.Category,
                r.Priority,
                r.Status,
                r.Description,
                r.CreatedAt,
                r.ClosedAt))
            .ToListAsync(cancellationToken);

        logger.LogInformation(
            "Se consultaron {Count} solicitudes (página {Page}/{TotalPages}, total {TotalCount})",
            items.Count,
            filter.Page,
            totalPages,
            totalCount);

        return new PagedResultDto<MaintenanceRequestListItemDto>(
            items,
            filter.Page,
            filter.PageSize,
            totalCount,
            totalPages);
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