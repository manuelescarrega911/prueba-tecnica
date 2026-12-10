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

public record MaintenanceRequestFilterDto(
    RequestStatus? Status,
    RequestPriority? Priority,
    int? PropertyId,
    DateTime? From,
    DateTime? To,
    int Page = 1,
    int PageSize = 10
);

public record MaintenanceRequestListItemDto(
    int Id,
    int PropertyId,
    string PropertyName,
    int UnitId,
    string UnitNumber,
    int TenantId,
    string TenantName,
    int? TechnicianId,
    string? TechnicianName,
    string Category,
    RequestPriority Priority,
    RequestStatus Status,
    string Description,
    DateTime CreatedAt,
    DateTime? ClosedAt
);

public record PagedResultDto<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages
);

public record TenantHistoryResponseDto(
    int TenantId,
    string FullName,
    string Email,
    string Phone,
    IReadOnlyList<TenantLeaseHistoryDto> Leases,
    IReadOnlyList<TenantMaintenanceRequestHistoryDto> MaintenanceRequests
);

public record TenantLeaseHistoryDto(
    int LeaseId,
    int PropertyId,
    string PropertyName,
    int UnitId,
    string UnitNumber,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal MonthlyRent,
    bool IsActive
);

public record TenantMaintenanceRequestHistoryDto(
    int Id,
    int PropertyId,
    string PropertyName,
    int UnitId,
    string UnitNumber,
    string Category,
    RequestPriority Priority,
    RequestStatus Status,
    string Description,
    DateTime CreatedAt,
    DateTime? ClosedAt,
    int VisitsCount,
    decimal TotalVisitsCost
);

public record PropertySummaryFilterDto(
    DateTime? From = null,
    DateTime? To = null
);

public record PropertySummaryItemDto(
    int PropertyId,
    string PropertyName,
    int OpenRequestsCount,
    int ClosedRequestsCount,
    double? AvgResolutionHours,
    decimal TotalVisitsCost
);

public record TechnicianWorkloadItemDto(
    int TechnicianId,
    string TechnicianName,
    TechnicianSpecialty Specialty,
    int ActiveRequestsCount,
    int LastMonthVisitsCount,
    decimal TotalVisitsCost
);
