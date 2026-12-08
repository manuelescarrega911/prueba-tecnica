EnrouteMaintenance API

API REST desarrollada en C# y .NET 10 para la gestión de propiedades, unidades, contratos de arrendamiento, técnicos y solicitudes de mantenimiento.

Requisitos previos

* .NET SDK 10.0
* SQL Server 2022 (local o Docker)



Cómo correr el proyecto

1. Variables de entorno y base de datos
* El repositorio incluye .env.example y compose.yaml para levantar SQL Server 2022.
* agregar comando exacto de docker compose up -d para levantar el entorno.


Avance actual

- Base de datos y migración: Modelo de 7 entidades (Properties, Units, Tenants, Leases, Technicians, MaintenanceRequests y Visits), se registro en Program.cs, migración y esquema aplicado en SQL Server.
