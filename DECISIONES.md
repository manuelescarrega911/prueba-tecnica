Decisiones Técnicas



1\. Arquitectura y estructura del proyecto

&#x20; - Estructura en src/: Se organizó la solución EnrouteMaintenance.slnx con el proyecto EnrouteMaintenance.Api bajo el .NET 10, separando inicialmente la capa Domain (Entities y Enums) para mantener el modelo de negocio desacoplado de la infraestructura y los endpoints.

&#x20; - Modelado de entidades y relaciones: Se implementaron las 7 entidades principales (Property, Unit, Tenant, Lease, Technician, MaintenanceRequest, Visit) utilizando propiedades de navegación y colecciones inicializadas para representar relaciones uno a muchos y evitar excepciones.

&#x20; - Campos y reglas de dominio: Se emplearon tipos nullable (?) únicamente donde el dominio admite ausencia de valor.

&#x20; - Uso de Enums: Se definieron 4 enumeraciones (UnitType, TechnicianSpecialty, RequestPriority, RequestStatus) para restringir valores de dominio a catálogos cerrados y evitar cadenas con valores diferentes a los que debe de recibir.



2\. Acceso a datos: ORM vs SQL (EF Core + Dapper)

\- Entity Framework Core: Se seleccionó para el mapeo relacional, migraciones y operaciones transaccionales y/o CRUD, permitiendo definir restricciones directamente en AppDbContext, el cual abarca los índices únicos, precisión decimal y restricciones de CHECK.



3\. Compatibilidad y dependencias

\- Versión de AspNetCore: Se fijó Swashbuckle.AspNetCore en 7.2.0 para resolver incompatibilidades de compilación detectadas con los paquetes por defecto en .NET 10.



4\. Diseño de Base de Datos y Capa de Persistencia (EF Core + SQL Server)

\- Contexto centralizado: Se implementó EnrouteMaintenance.Api.Data.AppDbContext heredando de DbContext con las 7 entidades (Properties, Units, Tenants, Leases, Technicians, MaintenanceRequests y Visits), registrado en Program.cs mediante AddDbContext con UseSqlServer y la cadena de conexión default.

&#x20; - Restricciones e integridad en esquema: El campo Tenant.Email configurado como obligatorio, longitud máxima de 200 caracteres e índice único para prevenir correos duplicados.

&#x20; - Precisión decimal: Lease.MonthlyRent y Visit.Cost configurados para evitar errores de redondeo monetario.

&#x20; - Restricción CHECK: En Visits se aplicó una restricción CHECK para evitar costos negativos a nivel de base de datos.

&#x20; - Políticas de borrado: DeleteBehavior.Restrict en Lease (UnitId, TenantId), Unit (PropertyId), MaintenanceRequest (UnitId, TenantId) y Visit (TechnicianId) para proteger el historial y evitar ciclos o múltiples rutas de cascada.

&#x20; - DeleteBehavior.Cascade en Visit hacia MaintenanceRequest para eliminar visitas dependientes al borrar una solicitud.

&#x20; - DeleteBehavior.SetNull en MaintenanceRequest.TechnicianId para conservar las solicitudes si se elimina un técnico asignado.

&#x20; - Migración inicial: Se instaló la herramienta global dotnet-ef, se generó la migración y se aplicó sobre la instancia MSSQLSERVER.



5\. Manejo centralizado de errores (GlobalExceptionHandler)

\- Se implementó un manejador global de excepciones que traduce errores de dominio y validación a respuestas ProblemDetails en español (400, 404, 409, etc.) y registra eventos con ILogger, evitando exponer trazas o errores internos sin formato estándar.



6\. Primer endpoint (POST /api/maintenance-requests) y reglas de negocio

\- Se implementó MaintenanceRequestService y MaintenanceRequestsController validando existencia de Unit y Tenant (404 si no existen) y exigiendo un contrato (Lease) vigente en esa unidad para el inquilino (409 si no cumple), inicializando la solicitud en estado abierto sin técnico asignado (201 Created).



7\. Segundo endpoint (POST /api/maintenance-requests/{id}/visits) y reglas de negocio

\- Se implementó VisitService y se integró en MaintenanceRequestsController validando la existencia de la solicitud y del técnico (404 si no existen) y exigiendo que Visit.Cost sea no negativo (400 si es menor a 0), asignando DateTime.UtcNow por defecto si VisitDate no se envía y devolviendo el recurso creado (201 Created).



8\. Tercer endpoint (PATCH /api/maintenance-requests/{id}/status) y reglas de negocio

\- Se agregó UpdateMaintenanceRequestStatusDto en DTOs.cs y se extendió MaintenanceRequestService y MaintenanceRequestsController para actualizar el estado de una solicitud (Abierta = 1, Asignada = 2, EnProgreso = 3, Cerrada = 4, Cancelada = 5).

&#x20; - Se validaron las transiciones permitidas (Abierta a Asignada o Cancelada; Asignada a EnProgreso o Cancelada; EnProgreso a Cerrada), devolviendo 409 Conflict en ProblemDetails ante transiciones no permitidas o estados terminales.

&#x20; - Al pasar a Asignada, se exige un TechnicianId válido, existente (404 si no existe) y activo con IsActive en true (409 si el técnico está inactivo).

&#x20; - Al pasar a Cerrada, se exige que la solicitud tenga al menos una visita registrada (409 si no tiene visitas) y se asigna ClosedAt con DateTime.UtcNow.



9\. Cuarto endpoint de consulta (GET /api/properties/{id}/units) y reglas de vigencia

\- Se agregaron los DTOs PropertyUnitDto y CurrentTenantDto en DTOs.cs, se implementó PropertyService con GetUnitsByPropertyAsync, se registró en Program.cs y se expuso en PropertiesController.

&#x20; - Se valida que id sea mayor que cero (400 si no lo es) y que la propiedad exista (404 si no existe); luego se devuelven las unidades de la propiedad ordenadas por piso y número.

&#x20; - Una unidad se considera ocupada cuando cuenta con un contrato (Lease) vigente en la fecha actual (StartDate menor o igual a hoy y EndDate nulo o mayor o igual a hoy), proyectando los datos del inquilino en currentTenant; si no hay contrato vigente, currentTenant se devuelve como null (200 OK).



10\. Quinto endpoint de consulta (GET /api/maintenance-requests) con filtros y paginación

\- Se agregaron MaintenanceRequestFilterDto, MaintenanceRequestListItemDto y PagedResultDto<T> en DTOs.cs, se implementó GetPagedAsync en MaintenanceRequestService y se expuso GET /api/maintenance-requests en MaintenanceRequestsController.

&#x20; - Se validan parámetros de paginación (page >= 1, pageSize entre 1 y 100), propertyId mayor que cero cuando se envía, valores válidos de enum para status y priority, y coherencia de rango de fechas (from <= to), devolviendo 400 Bad Request en ProblemDetails si algún parámetro no es válido.

&#x20; - Se aplican filtros opcionales por status, priority, propertyId y rango de fechas sobre CreatedAt utilizando AsNoTracking(), ordenando de forma descendente por fecha de creación e id y paginando con Skip/Take.

&#x20; - Cada elemento proyecta datos de edificio (PropertyId y PropertyName), unidad (UnitId y UnitNumber), inquilino (TenantId y TenantName) y técnico asignado (TechnicianId y TechnicianName cuando aplica, o null si no tiene técnico asignado) con respuesta 200 OK.

