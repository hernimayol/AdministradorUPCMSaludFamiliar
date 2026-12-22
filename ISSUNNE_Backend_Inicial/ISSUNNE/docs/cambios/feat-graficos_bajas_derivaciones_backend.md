# feat/graficos_bajas_derivaciones_backend

| | |
|---|---|
| **Rama** | `feat/graficos_bajas_derivaciones_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`), gráficos y exportación |
| **Fecha** | 22/12/2026 |

## Resumen

Los indicadores de los gráficos suman los ingresos, las bajas y las derivaciones de cada mes. La exportación agrega dos hojas para consultar las bajas y las derivaciones. La pantalla va en la próxima rama de Frontend.

No hay scripts para ejecutar en la base.

## Indicadores (`GET /api/indicadores`)

Dos listas nuevas. Las que ya existían no cambian.

- **`movimientos`**: por sede, programa y mes, cuántos pacientes ingresaron y cuántos se dieron de baja.
  - Los ingresos van por la fecha de ingreso al programa. Cuentan también los que después se dieron de baja.
  - Las bajas van por la fecha de la baja. Solo cuentan los que siguen de baja: si alguien fue reactivado, su baja no suma.
- **`derivaciones`**: por sede, mes del turno y profesión, cuántos asistieron, cuántos faltaron y de cuántos todavía no se sabe.
  - La profesión se escribe a mano: "nutricion" y "Nutrición" se cuentan juntas, con la forma más usada.

Como el resto de los indicadores, son solo cantidades, sin datos de los pacientes. Cada administrador ve solo su sede, y el general ve las dos.

## Exportación

El Excel exportado tiene dos hojas nuevas al final:

- **Bajas**: DNI, apellido, nombre, programa, fecha de ingreso, fecha de la baja y motivo.
- **Derivaciones**: DNI, apellido, nombre, programa, profesión, fecha del turno y si asistió.

Son solo para consultar. Si se vuelve a importar ese archivo, esas hojas se saltean y la revisión lo avisa: las bajas y las derivaciones se cargan desde la ficha. La planilla vacía no cambia.

## Archivos

En `backend/ISSUNNE.Api/`:

- `Controllers/IndicadoresController.cs` y `DTOs/IndicadoresDtos.cs`: los indicadores nuevos
- `Planillas/Exportador.cs` y `Controllers/PlanillasController.cs`: las hojas nuevas
- `Planillas/LectorPlanilla.cs`: saltea esas hojas al importar
- `README.md`: documentación

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 13 casos contra la API y SQL Server, con datos inventados en una base aparte: ingresos, bajas, reactivación, profesiones escritas distinto, separación por sede, hojas del Excel y reimportación del archivo exportado.
- [x] Los casos de derivaciones, auditoría, bajas, importación y unión de fichas de nuevo.

## Pendientes

- Los gráficos en la pantalla.
