EnrouteMaintenance API



API REST desarrollada en C# y .NET 10 para la gestión de propiedades, unidades, contratos de arrendamiento, técnicos, solicitudes de mantenimiento y visitas.



1\. Requisitos previos

&#x20;  - .NET SDK 10.0.

&#x20;  - SQL Server 2022 (instancia local o contenedor mcr.microsoft.com/mssql/server:2022-latest).



2\. Cómo correr el proyecto

&#x20;  - Cadena de conexión: Configura la conexión en appsettings.Development.json (o variables de entorno) apuntando a tu instancia de SQL Server.

&#x20;  - Migraciones y base de datos: Si la base aún no está creada, aplica las migraciones con dotnet ef database update --project src/EnrouteMaintenance.Api/EnrouteMaintenance.Api.csproj.

&#x20;  - Ejecución de la API: Levanta el proyecto con dotnet run --project src/EnrouteMaintenance.Api/EnrouteMaintenance.Api.csproj en http://localhost:5257; DbSeeder carga datos iniciales automáticamente.



3\. Cómo probar los endpoints

&#x20;  - POST /api/maintenance-requests: Envía una petición a http://localhost:5257/api/maintenance-requests con body JSON (unitId, tenantId, category, priority, description).

&#x20;  - Respuestas esperadas: Devuelve 201 Created con la solicitud creada, o 400, 404 o 409 en formato ProblemDetails en español ante datos inválidos, recursos inexistentes o falta de contrato vigente.

\- POST /api/maintenance-requests/{id}/visits: Envía una petición a http://localhost:5257/api/maintenance-requests/{id}/visits (usando el Id de la solicitud de mantenimiento en la ruta) con body JSON (technicianId, visitDate, notes, cost).

&#x20;  - Respuestas esperadas: Devuelve 201 Created con la visita registrada, 400 ProblemDetails si cost es negativo o datos inválidos, o 404 ProblemDetails si la solicitud o el técnico no existen.



4\. Supuestos realizados

&#x20;  - Vigencia de contrato: Un contrato (Lease) se considera vigente cuando la fecha actual está dentro de su periodo activo (o sin fecha de fin) y corresponde a la unidad e inquilino indicados.

&#x20;  - Categorías de solicitudes: El campo Category admite texto al crear para no bloquear reportes, y los registros existentes se normalizaron a Plomería, Electricidad y General.

&#x20;  - Manejo de errores: Los errores controlados responden en formato ProblemDetails en español con su código HTTP correspondiente.

