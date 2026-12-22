# feat/submodulos_programa_backend

| | |
|---|---|
| **Rama** | `feat/submodulos_programa_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`), pacientes y gráficos |
| **Fecha** | 22/12/2026 |

## Resumen

Preparación para separar Pacientes y Gráficos en dos submódulos, UPCM y Salud Familiar. La pantalla va en la próxima rama de Frontend.

No hay scripts para ejecutar en la base.

## Cambios

- **Búsqueda de pacientes:** `GET /api/pacientes` acepta `programa=UPCM` o `programa=SALUD_FAMILIAR`, y devuelve solo los pacientes que están en ese programa en alguna sede del usuario. Hace falta en la API porque la búsqueda devuelve como máximo 100 pacientes: si se filtrara solo en la pantalla, algunos podrían quedar afuera. Sin `programa` funciona igual que antes. La auditoría de la búsqueda registra el programa.
- **Gráficos:** en `GET /api/indicadores`, cada fila de `derivaciones` indica el programa que derivó (`programa`).

## Archivos

En `backend/ISSUNNE.Api/`:

- `Controllers/PacientesController.cs`: el filtro por programa
- `Controllers/IndicadoresController.cs` y `DTOs/IndicadoresDtos.cs`: el programa de las derivaciones
- `README.md` e `ISSUNNE.Api.http`: documentación

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 19 casos contra la API y SQL Server, con datos inventados en una base aparte, 6 de ellos nuevos: búsqueda por programa, programa inválido, separación por sede, búsqueda sin programa y auditoría.
- [x] Los casos de derivaciones, auditoría, bajas, importación y unión de fichas de nuevo.

## Pendientes

- La pantalla con los submódulos.
