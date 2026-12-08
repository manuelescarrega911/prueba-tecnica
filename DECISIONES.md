Decisiones Técnicas

1. Arquitectura y estructura del proyecto
-Estructura en src/: Se organizó la solución EnrouteMaintenance.slnx con el proyecto EnrouteMaintenance.Api bajo el .NET 10, separando inicialmente la capa          Domain (Entities y Enums para mantener el modelo de negocio desacoplado de la infraestructura y los endpoints.
-Modelado de entidades y relaciones: Se implementaron las 7 entidades principales (Property, Unit, Tenant, Lease, Technician, MaintenanceRequest, Visit) utilizando propiedades de navegación y colecciones inicializadas para representar relaciones uno a muchos y evitar excepciones.
-Campos y reglas de dominio: Se emplearon tipos nullable (?) únicamente donde el dominio admite ausencia de valor.
-Uso de Enums: Se definieron 4 enumeraciones (UnitType, TechnicianSpecialty, RequestPriority, RequestStatus) para restringir valores de dominio a catálogos cerrados y evitar cadenas con valores diferentes a los que debe de recibir.

2. Acceso a datos: ORM vs SQL (EF Core + Dapper)
-Entity Framework Core: Se seleccionó para el mapeo relacional, migraciones y operaciones transaccionales y/o CRUD, permitiendo definir restricciones directamente en AppDbContext el cual abarca los índices únicos, precisión decimal y restricciones de CHECK.

3. Compatibilidad y dependencias
Versión de AspNetCore: Se fijó Swashbuckle.AspNetCore en 7.2.0 para resolver incompatibilidades de compilación detectadas con los paquetes por defecto en .NET 10.

4. Diseño de Base de Datos y Capa de Persistencia (EF Core + SQL Server)
-Contexto centralizado: Se implementó EnrouteMaintenance.Api.Data.AppDbContext heredando de DbContext con las 7 entidades (Properties, Units, Tenants, Leases, Technicians, MaintenanceRequests y Visits), registrado en Program.cs mediante AddDbContext con UseSqlServer y la cadena de conexion default.
-Restricciones e integridad en esquema: El campo Tenant.Email configurado como obligatorio, longitud máxima de 200 caracteres e índice único para prevenir correos duplicados.
- Precisión decimal: Lease.MonthlyRent y Visit.Cost configurados para evitar errores de redondeo monetario.
- Restricción CHECK: en Visits se aplicó una restricción CHECK para evitar costos negativos a nivel de base de datos.
- Políticas de borrado: DeleteBehavior.Restrict en Lease (UnitId, TenantId), Unit (PropertyId), MaintenanceRequest (UnitId, TenantId) y Visit TechnicianId)    para proteger el historial y evitar ciclos o múltiples rutas de cascada.
- DeleteBehavior.Cascade en Visit hacia MaintenanceRequest para eliminar visitas dependientes al borrar una solicitud.
- DeleteBehavior.SetNull en MaintenanceRequest.TechnicianId para conservar las solicitudes si se elimina un técnico asignado.
- Migración inicial: Se instaló la herramienta global dotnet-ef, se generó la migración y se aplicó mediante sobre la instancia MSSQLSERVER.