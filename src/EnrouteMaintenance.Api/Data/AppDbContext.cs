using EnrouteMaintenance.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnrouteMaintenance.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Property> Properties => Set<Property>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Lease> Leases => Set<Lease>();
    public DbSet<Technician> Technicians => Set<Technician>();
    public DbSet<MaintenanceRequest> MaintenanceRequests => Set<MaintenanceRequest>();
    public DbSet<Visit> Visits => Set<Visit>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.Property(t => t.Email)
                .IsRequired()
                .HasMaxLength(200);

            entity.HasIndex(t => t.Email)
                .IsUnique();
        });

        modelBuilder.Entity<Lease>(entity =>
        {
            entity.Property(l => l.MonthlyRent)
                .HasPrecision(18, 2);

            entity.HasOne(l => l.Unit)
                .WithMany(u => u.Leases)
                .HasForeignKey(l => l.UnitId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.Tenant)
                .WithMany(t => t.Leases)
                .HasForeignKey(l => l.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Visit>(entity =>
        {
            entity.Property(v => v.Cost)
                .HasPrecision(18, 2);

            entity.ToTable(t => t.HasCheckConstraint("No_Negative", "[Cost] >= 0"));

            entity.HasOne(v => v.MaintenanceRequest)
                .WithMany(m => m.Visits)
                .HasForeignKey(v => v.MaintenanceRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(v => v.Technician)
                .WithMany(t => t.Visits)
                .HasForeignKey(v => v.TechnicianId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Unit>(entity =>
        {
            entity.HasOne(u => u.Property)
                .WithMany(p => p.Units)
                .HasForeignKey(u => u.PropertyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MaintenanceRequest>(entity =>
        {
            entity.HasOne(m => m.Unit)
                .WithMany(u => u.MaintenanceRequests)
                .HasForeignKey(m => m.UnitId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(m => m.Tenant)
                .WithMany(t => t.MaintenanceRequests)
                .HasForeignKey(m => m.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(m => m.Technician)
                .WithMany(t => t.AssignedRequests)
                .HasForeignKey(m => m.TechnicianId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
