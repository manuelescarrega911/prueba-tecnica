using EnrouteMaintenance.Api.Domain.Enums;

namespace EnrouteMaintenance.Api.Domain.Entities;

public class MaintenanceRequest
{
    public int Id { get; set; }
    public int UnitId { get; set; }
    public int TenantId { get; set; }
    public int? TechnicianId { get; set; }
    public string Category { get; set; } = string.Empty;
    public RequestPriority Priority { get; set; }
    public RequestStatus Status { get; set; } = RequestStatus.Abierta;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAt { get; set; }

    public Unit Unit { get; set; } = null!;
    public Tenant Tenant { get; set; } = null!;
    public Technician? Technician { get; set; }
    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
}
