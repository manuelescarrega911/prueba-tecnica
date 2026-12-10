EnrouteMaintenance API



API REST desarrollada en C# y .NET 10 para la gestión de propiedades, unidades, contratos de arrendamiento, técnicos, solicitudes de mantenimiento y visitas.



1\. Requisitos previos

&#x20; - .NET SDK 10.0.

&#x20; - SQL Server 2022 (instancia local o contenedor mcr.microsoft.com/mssql/server:2022-latest).



2\. Cómo correr el proyecto

\- Cadena de conexión: Configura la conexión en appsettings.Development.json (o variables de entorno) apuntando a tu instancia de SQL Server.

&#x20; - Migraciones y base de datos: Si la base aún no está creada, aplica las migraciones con dotnet ef database update --project src/EnrouteMaintenance.Api/EnrouteMaintenance.Api.csproj.

&#x20; - Ejecución de la API: Levanta el proyecto con dotnet run --project src/EnrouteMaintenance.Api/EnrouteMaintenance.Api.csproj en http://localhost:8080; DbSeeder carga datos iniciales automáticamente.



3\. Cómo probar los endpoints

\- POST /api/maintenance-requests: Envía una petición a http://localhost:8080/api/maintenance-requests con body JSON (unitId, tenantId, category, priority, description).

&#x20; - Respuestas esperadas: Devuelve 201 Created con la solicitud creada, o 400, 404 o 409 en formato ProblemDetails en español ante datos inválidos, recursos inexistentes o falta de contrato vigente.

\- POST /api/maintenance-requests/{id}/visits: Envía una petición a http://localhost:8080/api/maintenance-requests/{id}/visits (usando el Id de la solicitud de mantenimiento en la ruta) con body JSON (technicianId, visitDate, notes, cost).

&#x20; - Respuestas esperadas: Devuelve 201 Created con la visita registrada, 400 ProblemDetails si cost es negativo o datos inválidos, o 404 ProblemDetails si la solicitud o el técnico no existen.

\- PATCH /api/maintenance-requests/{id}/status: Envía una petición a http://localhost:8080/api/maintenance-requests/{id}/status con body JSON (status, technicianId).

&#x20; - Respuestas esperadas: Devuelve 200 OK con la solicitud actualizada (y closedAt asignado al cerrar), 400 si el id o status es inválido o falta technicianId al asignar, 404 si no existe la solicitud o el técnico, o 409 en ProblemDetails por transición inválida, técnico inactivo o cierre sin visitas.

\- GET /api/properties/{id}/units: Envía una petición GET a http://localhost:8080/api/properties/{id}/units usando el Id de la propiedad en la ruta.

&#x20; - Respuestas esperadas: Devuelve 200 OK con el listado de unidades de la propiedad y su currentTenant vigente (o null si está desocupada), 400 si el id es inválido o 404 si la propiedad no existe.

\- GET /api/maintenance-requests: Envía una petición GET a http://localhost:8080/api/maintenance-requests con query params opcionales (status, priority, propertyId, from, to, page, pageSize).

&#x20; - Respuestas esperadas: Devuelve 200 OK con el listado paginado (items, page, pageSize, totalCount, totalPages) incluyendo edificio, número de unidad, inquilino y técnico asignado (o null si aún no tiene técnico), o 400 ProblemDetails si algún parámetro o rango es inválido.

\- GET /api/tenants/{id}/history: Envía una petición GET a http://localhost:8080/api/tenants/{id}/history usando el Id del inquilino en la ruta.

&#x20; - Respuestas esperadas: Devuelve 200 OK con los datos del inquilino, sus contratos (incluyendo edificio, unidad y vigencia isActive) y sus solicitudes de mantenimiento con visitsCount y totalVisitsCost, o 400 / 404 en ProblemDetails si el id es inválido o el inquilino no existe.

\- GET /api/reports/properties-summary: Envía una petición GET a http://localhost:8080/api/reports/properties-summary (opcionalmente con query params from y to en formato ISO 8601).

&#x20; - Respuestas esperadas: Devuelve 200 OK con el resumen por edificio (openRequestsCount, closedRequestsCount, avgResolutionHours y totalVisitsCost), o 400 ProblemDetails si from es mayor que to.

\- GET /api/reports/technicians-workload: Envía una petición GET a http://localhost:8080/api/reports/technicians-workload.

&#x20; - Respuestas esperadas: Devuelve 200 OK con los técnicos activos, sus solicitudes asignadas o en progreso, visitas del último mes y costo acumulado, ordenados por carga.



4\. Supuestos realizados

\- Vigencia de contrato: Un contrato (Lease) se considera vigente cuando la fecha actual está dentro de su periodo activo (o sin fecha de fin) y corresponde a la unidad e inquilino indicados.

&#x20; - Categorías de solicitudes: El campo Category admite texto al crear para no bloquear reportes, y los registros existentes se normalizaron a Plomería, Electricidad y General.

&#x20; - Transiciones y cierre de solicitudes: Solo se permiten las transiciones definidas en el flujo de estados; asignar requiere un técnico activo (IsActive = true) y cerrar requiere al menos una visita previa registrando la fecha de cierre en UTC (ClosedAt).

&#x20; - Ocupación de unidades: Una unidad tiene inquilino vigente (currentTenant) si posee un contrato con StartDate en o antes de la fecha actual y sin EndDate o con EndDate en o después de la fecha actual; en caso contrario, currentTenant es null.

&#x20; - Filtros y paginación de solicitudes: Los filtros status, priority, propertyId y el rango de fechas (from / to sobre CreatedAt) son opcionales; pageSize se limita al rango de 1 a 100 y los resultados se ordenan por fecha de creación e id descendentes.

&#x20; - Manejo de errores: Los errores controlados responden en formato ProblemDetails en español con su código HTTP correspondiente.

\- Historial de inquilino y costos de visitas: El costo total de visitas por solicitud (totalVisitsCost) suma Visit.Cost de las visitas asociadas (0 cuando no existen visitas) y la vigencia del contrato (isActive) se evalúa respecto a la fecha actual.

\- Resumen por edificio y tiempo de resolución: El rango de fechas (from / to) es opcional; el tiempo promedio de resolución (avgResolutionHours) se calcula en horas entre CreatedAt y ClosedAt para solicitudes cerradas (null si no existen cerradas), y totalVisitsCost suma Visit.Cost en el rango indicado.

\- Carga de trabajo de técnicos: El reporte considera técnicos activos, contabiliza solicitudes en estado Asignada o EnProgreso, toma las visitas de los últimos 30 días (UTC) y ordena de mayor a menor carga.

