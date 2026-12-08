Decisiones Técnicas

1. Arquitectura y estructura del proyecto
-Estructura en src/: Se organizó la solución EnrouteMaintenance.slnx con el proyecto EnrouteMaintenance.Api bajo el .NET 10, separando inicialmente la capa          Domain (Entities y Enums para mantener el modelo de negocio desacoplado de la infraestructura y los endpoints.
-Modelado de entidades y relaciones: Se implementaron las 7 entidades principales (Property, Unit, Tenant, Lease, Technician, MaintenanceRequest, Visit) utilizando propiedades de navegación y colecciones ICollection<T> inicializadas (new List<T>()) para representar relaciones uno a muchos y evitar excepciones.
-Campos y reglas de dominio: Se emplearon tipos nullable (?) únicamente donde el dominio admite ausencia de valor (por ejemplo, EndDate en Lease para contratos vigentes, y TechnicianId / ClosedAt en MaintenanceRequest para solicitudes recién creadas o aún abiertas).
-Uso de Enums: Se definieron 4 enumeraciones (UnitType, TechnicianSpecialty, RequestPriority, RequestStatus) para restringir valores de dominio a catálogos cerrados y evitar cadenas con valores diferentes a los que debe de recibir.

2. Acceso a datos: ORM vs SQL (EF Core + Dapper)
-Entity Framework Core: Se seleccionó para el mapeo relacional, migraciones y operaciones transaccionales y/o CRUD, permitiendo definir restricciones directamente en AppDbContext el cual abarca los índices únicos, precisión decimal y restricciones de CHECK.

3. Compatibilidad y dependencias
Versión de AspNetCore: Se fijó Swashbuckle.AspNetCore en 7.2.0 para resolver incompatibilidades de compilación detectadas con los paquetes por defecto en .NET 10.

