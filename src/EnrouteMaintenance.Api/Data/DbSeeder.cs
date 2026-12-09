using EnrouteMaintenance.Api.Domain.Entities;
using EnrouteMaintenance.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EnrouteMaintenance.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext context, CancellationToken cancellationToken = default)
    {
        await context.Database.MigrateAsync(cancellationToken);

        // 1. 3 Edificios (idempotente por Name)
        var propertySpecs = new[]
        {
            new { Name = "Torre Reforma Norte", Address = "Av. Reforma 450", City = "Ciudad de México" },
            new { Name = "Residencial San Ángel", Address = "Calz. de los Leones 120", City = "Ciudad de México" },
            new { Name = "Plaza Comercial del Valle", Address = "Av. Insurgentes Sur 890", City = "Monterrey" }
        };

        var properties = new List<Property>();
        foreach (var spec in propertySpecs)
        {
            var existing = await context.Properties
                .FirstOrDefaultAsync(p => p.Name == spec.Name, cancellationToken);

            if (existing is null)
            {
                existing = new Property
                {
                    Name = spec.Name,
                    Address = spec.Address,
                    City = spec.City
                };
                context.Properties.Add(existing);
            }

            properties.Add(existing);
        }

        await context.SaveChangesAsync(cancellationToken);

        // 2. 30 Unidades repartidas entre los 3 edificios (10 por edificio, idempotente por PropertyId + Number)
        var units = new List<Unit>();
        foreach (var property in properties)
        {
            for (int i = 1; i <= 10; i++)
            {
                string number = $"{property.Id * 100 + i}";
                var existingUnit = await context.Units
                    .FirstOrDefaultAsync(u => u.PropertyId == property.Id && u.Number == number, cancellationToken);

                if (existingUnit is null)
                {
                    int floor = ((i - 1) / 2) + 1;
                    var type = (property.Id == properties.Last().Id && i > 7)
                        ? UnitType.Local
                        : UnitType.Departamento;

                    existingUnit = new Unit
                    {
                        PropertyId = property.Id,
                        Number = number,
                        Floor = floor,
                        Type = type
                    };
                    context.Units.Add(existingUnit);
                }

                units.Add(existingUnit);
            }
        }

        await context.SaveChangesAsync(cancellationToken);

        // 3. 20 Inquilinos (idempotente por Email único)
        var tenants = new List<Tenant>();
        for (int i = 1; i <= 20; i++)
        {
            string email = $"inquilino{i:D2}@enroute-demo.com";
            var existingTenant = await context.Tenants
                .FirstOrDefaultAsync(t => t.Email == email, cancellationToken);

            if (existingTenant is null)
            {
                existingTenant = new Tenant
                {
                    FullName = $"Inquilino Demo {i:D2}",
                    Email = email,
                    Phone = $"5500-00{i:D2}"
                };
                context.Tenants.Add(existingTenant);
            }

            tenants.Add(existingTenant);
        }

        await context.SaveChangesAsync(cancellationToken);

        // 4. Contratos (Lease): algunos terminados y vigentes, con máximo 1 contrato vigente por unidad
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var existingLeases = await context.Leases.ToListAsync(cancellationToken);

        // Contratos terminados históricos en primeras 6 unidades
        for (int i = 0; i < 6; i++)
        {
            var unit = units[i];
            var formerTenant = tenants[(i + 10) % tenants.Count];
            var pastStart = today.AddMonths(-14);
            var pastEnd = today.AddMonths(-2);

            bool hasPastLease = existingLeases.Any(l =>
                l.UnitId == unit.Id &&
                l.TenantId == formerTenant.Id &&
                l.StartDate == pastStart);

            if (!hasPastLease)
            {
                var pastLease = new Lease
                {
                    UnitId = unit.Id,
                    TenantId = formerTenant.Id,
                    StartDate = pastStart,
                    EndDate = pastEnd,
                    MonthlyRent = 11500m + (i * 500m)
                };
                context.Leases.Add(pastLease);
                existingLeases.Add(pastLease);
            }
        }

        // 18 unidades con contrato vigente (una por unidad; varias quedan libres para probar vacantes)
        for (int i = 0; i < 18; i++)
        {
            var unit = units[i];
            var tenant = tenants[i % tenants.Count];

            bool unitAlreadyHasActiveLease = existingLeases.Any(l =>
                l.UnitId == unit.Id &&
                l.StartDate <= today &&
                (l.EndDate == null || l.EndDate >= today));

            if (!unitAlreadyHasActiveLease)
            {
                var activeLease = new Lease
                {
                    UnitId = unit.Id,
                    TenantId = tenant.Id,
                    StartDate = today.AddMonths(-3),
                    EndDate = i % 4 == 0 ? null : today.AddMonths(9),
                    MonthlyRent = 12500m + (i * 450m)
                };
                context.Leases.Add(activeLease);
                existingLeases.Add(activeLease);
            }
        }

        await context.SaveChangesAsync(cancellationToken);

        // 5. 5 Técnicos (incluyendo al menos 1 inactivo, idempotente por Name)
        var technicianSpecs = new[]
        {
            new { Name = "Carlos Mendoza", Specialty = TechnicianSpecialty.Plomeria, IsActive = true },
            new { Name = "Lucía Herrera", Specialty = TechnicianSpecialty.Electricidad, IsActive = true },
            new { Name = "Javier Ortiz", Specialty = TechnicianSpecialty.General, IsActive = true },
            new { Name = "Sofía Ramírez", Specialty = TechnicianSpecialty.Plomeria, IsActive = true },
            new { Name = "Ricardo Silva", Specialty = TechnicianSpecialty.Electricidad, IsActive = false }
        };

        var technicians = new List<Technician>();
        foreach (var spec in technicianSpecs)
        {
            var existingTech = await context.Technicians
                .FirstOrDefaultAsync(t => t.Name == spec.Name, cancellationToken);

            if (existingTech is null)
            {
                existingTech = new Technician
                {
                    Name = spec.Name,
                    Specialty = spec.Specialty,
                    IsActive = spec.IsActive
                };
                context.Technicians.Add(existingTech);
            }

            technicians.Add(existingTech);
        }

        await context.SaveChangesAsync(cancellationToken);

        // 6. 100 Solicitudes en los últimos 6 meses con visitas coherentes
        var activeLeases = existingLeases
            .Where(l => l.StartDate <= today && (l.EndDate == null || l.EndDate >= today))
            .ToList();

        var activeTechnicians = technicians.Where(t => t.IsActive).ToList();
        var categories = new[] { "Plomería", "Eléctrico", "Cerrajería", "Humedad", "General" };
        var priorities = new[]
        {
            RequestPriority.Baja,
            RequestPriority.Media,
            RequestPriority.Alta,
            RequestPriority.Urgente
        };

        var existingRequests = await context.MaintenanceRequests
            .Include(r => r.Visits)
            .ToListAsync(cancellationToken);

        var existingSeedKeys = existingRequests
            .Where(r => r.Description.StartsWith("[SEED-"))
            .Select(r => r.Description.Split(']')[0] + "]")
            .ToHashSet();

        var nowUtc = DateTime.UtcNow;

        for (int i = 1; i <= 100; i++)
        {
            string seedTag = $"[SEED-{i:D3}]";
            if (existingSeedKeys.Contains(seedTag))
            {
                continue;
            }

            // Solo inquilinos con contrato vigente en la unidad
            var lease = activeLeases[(i - 1) % activeLeases.Count];
            int daysAgo = (i * 180) / 100; // Distribuidas en los últimos ~6 meses
            var createdAt = nowUtc.AddDays(-daysAgo).AddHours(-(i % 12));

            var status = (i % 5) switch
            {
                1 => RequestStatus.Abierta,
                2 => RequestStatus.Asignada,
                3 => RequestStatus.EnProgreso,
                4 => RequestStatus.Cerrada,
                _ => RequestStatus.Cancelada
            };

            Technician? assignedTech = status == RequestStatus.Abierta
                ? null
                : activeTechnicians[i % activeTechnicians.Count];

            DateTime? closedAt = status == RequestStatus.Cerrada
                ? createdAt.AddDays(2)
                : null;

            var request = new MaintenanceRequest
            {
                UnitId = lease.UnitId,
                TenantId = lease.TenantId,
                TechnicianId = assignedTech?.Id,
                Category = categories[i % categories.Length],
                Priority = priorities[i % priorities.Length],
                Status = status,
                Description = $"{seedTag} Reporte de mantenimiento #{i} en unidad {lease.UnitId}.",
                CreatedAt = createdAt,
                ClosedAt = closedAt
            };

            // Regla: Cerrada debe tener >= 1 visita; EnProgreso puede tener visitas; costos >= 0
            if (status == RequestStatus.Cerrada || status == RequestStatus.EnProgreso)
            {
                int visitCount = status == RequestStatus.Cerrada ? (i % 2) + 1 : 1;
                var visitTech = assignedTech ?? activeTechnicians.First();

                for (int v = 1; v <= visitCount; v++)
                {
                    request.Visits.Add(new Visit
                    {
                        TechnicianId = visitTech.Id,
                        VisitDate = createdAt.AddDays(v),
                        Notes = $"Visita #{v} para {seedTag}",
                        Cost = 350.00m * v
                    });
                }
            }

            context.MaintenanceRequests.Add(request);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}