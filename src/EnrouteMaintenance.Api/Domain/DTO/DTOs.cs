using EnrouteMaintenance.Api.Domain.Enums;

namespace EnrouteMaintenance.Api.Application.DTOs;

public record CreateMaintenanceRequestDto(
    int UnitId,
    int TenantId,
    string Category,
    RequestPriority Priority,
    string Description
);

public record MaintenanceRequestResponseDto(
    int Id,
    int UnitId,
    int TenantId,
    int? TechnicianId,
    string Category,
    RequestPriority Priority,
    RequestStatus Status,
    string Description,
    DateTime CreatedAt,
    DateTime? ClosedAt
);


public record CreateVisitDto(
    int TechnicianId,
    DateTime? VisitDate,
    string Notes,
    decimal Cost
);

public record VisitResponseDto(
    int Id,
    int MaintenanceRequestId,
    int TechnicianId,
    DateTime VisitDate,
    string Notes,
    decimal Cost
);


public record UpdateMaintenanceRequestStatusDto(
    RequestStatus Status,
    int? TechnicianId
);


public record CurrentTenantDto(
    int Id,
    string FullName,
    string Email,
    string Phone,
    DateOnly StartDate,
    DateOnly? EndDate
);

public record PropertyUnitDto(
    int Id,
    int PropertyId,
    string Number,
    int Floor,
    UnitType Type,
    CurrentTenantDto? CurrentTenant
);



