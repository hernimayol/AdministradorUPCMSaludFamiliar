# ISSUNNE.Api

Backend inicial ASP.NET Core Web API para .NET 9 (C# 13) y SQL Server.

## Requisitos
- .NET 9 SDK
- SQL Server iniciado y base `ISSUNNE` creada ejecutando `database/scripts/001_ISSUNNE_Initial.sql`

## Configurar conexión
Editar `appsettings.json` y adaptar `Server=` a la instancia local. Ejemplos frecuentes:
- `localhost` (instancia predeterminada)
- `localhost\\SQLEXPRESS` (SQL Server Express)
- `NOMBREPC\\SQLEXPRESS`

Para autenticación SQL, reemplazar `Trusted_Connection=True` por `User Id=...;Password=...`. No guardar credenciales reales en archivos que se compartan.

## Ejecutar
Desde esta carpeta:

```powershell
dotnet restore
dotnet run --urls http://localhost:5080
```

Abrir `http://localhost:5080/swagger` en entorno Development. Estado: `http://localhost:5080/api/health`.

## Endpoints iniciales
- `GET /api/pacientes?dni=...`
- `GET /api/pacientes?nombre=...`
- `GET /api/pacientes/{id}`
- `POST /api/pacientes`

El endpoint de alta crea la persona y sus vínculos a programas dentro de la misma operación. Si el DNI se marca como validado, se controla su unicidad. Si no está validado, se permite conservarlo para revisión; no se debe interpretar como identidad confirmada.

Esta versión todavía no implementa autenticación, autorización, auditoría automática ni alta de atenciones/seguimientos. No exponer la API en redes ni cargar datos reales hasta completar esas protecciones y validar el entorno.
