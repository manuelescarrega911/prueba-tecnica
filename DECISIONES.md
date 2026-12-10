Decisiones Técnicas

1. Arquitectura y estructura del proyecto
  - Estructura en src/: Se organizó la solución EnrouteMaintenance.slnx con el proyecto EnrouteMaintenance.Api bajo el .NET 10, separando inicialmente la capa Domain (Entities y Enums) para mantener el modelo de negocio desacoplado de la infraestructura y los endpoints.
  - Modelado de entidades y relaciones: Se implementaron las 7 entidades principales (Property, Unit, Tenant, Lease, Technician, MaintenanceRequest, Visit) utilizando propiedades de navegación y colecciones inicializadas para representar relaciones uno a muchos y evitar excepciones.
  - Campos y reglas de dominio: Se emplearon tipos nullable (?) únicamente donde el dominio admite ausencia de valor.
  - Uso de Enums: Se definieron 4 enumeraciones (UnitType, TechnicianSpecialty, RequestPriority, RequestStatus) para restringir valores de dominio a catálogos cerrados y evitar cadenas con valores diferentes a los que debe de recibir.

2. Acceso a datos: ORM vs SQL (EF Core + Dapper)
- Entity Framework Core: Se seleccionó para el mapeo relacional, migraciones y operaciones transaccionales y/o CRUD, permitiendo definir restricciones directamente en AppDbContext, el cual abarca los índices únicos, precisión decimal y restricciones de CHECK.

3. Compatibilidad y dependencias
- Versión de AspNetCore: Se fijó Swashbuckle.AspNetCore en 7.2.0 para resolver incompatibilidades de compilación detectadas con los paquetes por defecto en .NET 10.

4. Diseño de Base de Datos y Capa de Persistencia (EF Core + SQL Server)
- Contexto centralizado: Se implementó EnrouteMaintenance.Api.Data.AppDbContext heredando de DbContext con las 7 entidades (Properties, Units, Tenants, Leases, Technicians, MaintenanceRequests y Visits), registrado en Program.cs mediante AddDbContext con UseSqlServer y la cadena de conexión default.
  - Restricciones e integridad en esquema: El campo Tenant.Email configurado como obligatorio, longitud máxima de 200 caracteres e índice único para prevenir correos duplicados.
  - Precisión decimal: Lease.MonthlyRent y Visit.Cost configurados para evitar errores de redondeo monetario.
  - Restricción CHECK: En Visits se aplicó una restricción CHECK para evitar costos negativos a nivel de base de datos.
  - Políticas de borrado: DeleteBehavior.Restrict en Lease (UnitId, TenantId), Unit (PropertyId), MaintenanceRequest (UnitId, TenantId) y Visit (TechnicianId) para proteger el historial y evitar ciclos o múltiples rutas de cascada.
  - DeleteBehavior.Cascade en Visit hacia MaintenanceRequest para eliminar visitas dependientes al borrar una solicitud.
  - DeleteBehavior.SetNull en MaintenanceRequest.TechnicianId para conservar las solicitudes si se elimina un técnico asignado.
  - Migración inicial: Se instaló la herramienta global dotnet-ef, se generó la migración y se aplicó sobre la instancia MSSQLSERVER.

5. Manejo centralizado de errores (GlobalExceptionHandler)
- Se implementó un manejador global de excepciones que traduce errores de dominio y validación a respuestas ProblemDetails en español (400, 404, 409, etc.) y registra eventos con ILogger, evitando exponer trazas o errores internos sin formato estándar.

6. Primer endpoint (POST /api/maintenance-requests) y reglas de negocio
- Se implementó MaintenanceRequestService y MaintenanceRequestsController validando existencia de Unit y Tenant (404 si no existen) y exigiendo un contrato (Lease) vigente en esa unidad para el inquilino (409 si no cumple), inicializando la solicitud en estado abierto sin técnico asignado (201 Created).

7. Segundo endpoint (POST /api/maintenance-requests/{id}/visits) y reglas de negocio
- Se implementó VisitService y se integró en MaintenanceRequestsController validando la existencia de la solicitud y del técnico (404 si no existen) y exigiendo que Visit.Cost sea no negativo (400 si es menor a 0), asignando DateTime.UtcNow por defecto si VisitDate no se envía y devolviendo el recurso creado (201 Created).

8. Tercer endpoint (PATCH /api/maintenance-requests/{id}/status) y reglas de negocio
- Se agregó UpdateMaintenanceRequestStatusDto en DTOs.cs y se extendió MaintenanceRequestService y MaintenanceRequestsController para actualizar el estado de una solicitud (Abierta = 1, Asignada = 2, EnProgreso = 3, Cerrada = 4, Cancelada = 5).
  - Se validaron las transiciones permitidas (Abierta a Asignada o Cancelada; Asignada a EnProgreso o Cancelada; EnProgreso a Cerrada), devolviendo 409 Conflict en ProblemDetails ante transiciones no permitidas o estados terminales.
  - Al pasar a Asignada, se exige un TechnicianId válido, existente (404 si no existe) y activo con IsActive en true (409 si el técnico está inactivo).
  - Al pasar a Cerrada, se exige que la solicitud tenga al menos una visita registrada (409 si no tiene visitas) y se asigna ClosedAt con DateTime.UtcNow.

9. Cuarto endpoint de consulta (GET /api/properties/{id}/units) y reglas de vigencia
- Se agregaron los DTOs PropertyUnitDto y CurrentTenantDto en DTOs.cs, se implementó PropertyService con GetUnitsByPropertyAsync, se registró en Program.cs y se expuso en PropertiesController.
  - Se valida que id sea mayor que cero (400 si no lo es) y que la propiedad exista (404 si no existe); luego se devuelven las unidades de la propiedad ordenadas por piso y número.
  - Una unidad se considera ocupada cuando cuenta con un contrato (Lease) vigente en la fecha actual (StartDate menor o igual a hoy y EndDate nulo o mayor o igual a hoy), proyectando los datos del inquilino en currentTenant; si no hay contrato vigente, currentTenant se devuelve como null (200 OK).

10. Quinto endpoint de consulta (GET /api/maintenance-requests) con filtros y paginación
- Se agregaron MaintenanceRequestFilterDto, MaintenanceRequestListItemDto y PagedResultDto<T> en DTOs.cs, se implementó GetPagedAsync en MaintenanceRequestService y se expuso GET /api/maintenance-requests en MaintenanceRequestsController.
  - Se validan parámetros de paginación (page >= 1, pageSize entre 1 y 100), propertyId mayor que cero cuando se envía, valores válidos de enum para status y priority, y coherencia de rango de fechas (from <= to), devolviendo 400 Bad Request en ProblemDetails si algún parámetro no es válido.
  - Se aplican filtros opcionales por status, priority, propertyId y rango de fechas sobre CreatedAt utilizando AsNoTracking(), ordenando de forma descendente por fecha de creación e id y paginando con Skip/Take.
  - Cada elemento proyecta datos de edificio (PropertyId y PropertyName), unidad (UnitId y UnitNumber), inquilino (TenantId y TenantName) y técnico asignado (TechnicianId y TechnicianName cuando aplica, o null si no tiene técnico asignado) con respuesta 200 OK.

11. Sexto endpoint de consulta (GET /api/tenants/{id}/history) con contratos y costos de visitas
- Se agregaron TenantHistoryResponseDto, TenantLeaseHistoryDto y TenantMaintenanceRequestHistoryDto en DTOs.cs, se implementó TenantService con GetHistoryAsync, se registró en Program.cs y se expuso GET /api/tenants/{id}/history en TenantsController.
- Se valida que id sea mayor que cero (400 Bad Request en ProblemDetails si no lo es) y que el inquilino exista (404 Not Found en ProblemDetails si no existe).
- Se consultan con AsNoTracking() los contratos del inquilino proyectando edificio (PropertyId y PropertyName), unidad (UnitId y UnitNumber), vigencia calculada (isActive) y renta mensual, junto con sus solicitudes de mantenimiento proyectando edificio, unidad, cantidad de visitas (visitsCount) y costo total acumulado de visitas (totalVisitsCost, con 0 si no tiene visitas), respondiendo 200 OK.

12. Séptimo endpoint de reporte (GET /api/reports/properties-summary) con resumen por edificio
- Se agregaron PropertySummaryFilterDto y PropertySummaryItemDto en DTOs.cs, se implementó ReportService con GetPropertiesSummaryAsync, se registró en Program.cs y se expuso GET /api/reports/properties-summary en ReportsController.
- Se valida que si se envían 'from' y 'to', 'from' no sea mayor que 'to' (400 Bad Request en ProblemDetails si no cumple).
- Se consultan con AsNoTracking() las propiedades, solicitudes y visitas aplicando filtros opcionales de rango de fechas, devolviendo por edificio las solicitudes abiertas (openRequestsCount), cerradas (closedRequestsCount), promedio de horas de resolución de solicitudes cerradas (avgResolutionHours, o null si no hay cerradas) y costo total de visitas (totalVisitsCost) con respuesta 200 OK.