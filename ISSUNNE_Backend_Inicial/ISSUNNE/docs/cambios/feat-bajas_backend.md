# feat/bajas_backend

| | |
|---|---|
| **Rama** | `feat/bajas_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`), ficha del paciente |
| **Fecha** | 21/12/2026 |

## Resumen

La API permite indicar que un paciente dejó un programa, con la fecha y el motivo, y reactivarlo si vuelve. No se borra ningún dato. La pantalla va en la próxima rama de Frontend.

**No hay scripts para ejecutar:** usa las columnas `Estado`, `FechaEgreso` y `Observaciones` de `PacientePrograma`, que ya existían sin uso.

## Reglas

- La baja es por programa y sede. Un paciente puede dejar UPCM y seguir en Salud Familiar, o dejar una sede y seguir en la otra.
- Cada administrador da de baja y reactiva solo en su sede.
- La fecha y el motivo son obligatorios. La fecha no puede ser futura ni anterior al ingreso. Se pueden corregir después.
- Al reactivar se borran la fecha y el motivo. La auditoría conserva los anteriores.
- Un paciente de baja se sigue encontrando en la búsqueda, su ficha se puede ver y completar, y sale en la exportación.
- **Gráficos:** sus gastos y atenciones siguen contando, porque ocurrieron. El cumplimiento de metas cuenta solo a los activos.
- **Importación:** si una planilla trae a un paciente de baja, sus datos se cargan, pero sigue de baja y la revisión lo avisa.
- **Alta:** si se intenta registrar de nuevo a alguien que está de baja en ese programa, el mensaje indica que hay que reactivarlo.

## Endpoints

- `PUT /api/pacientes/{id}/ficha/{vinculoId}/baja`, con `fecha` y `motivo`
- `DELETE` a la misma ruta: reactiva
- `GET /api/pacientes/{id}/ficha` incluye `baja` en cada programa: la fecha y el motivo, o `null` si está activo

## Archivos

En `backend/ISSUNNE.Api/`:

- `Controllers/FichasController.cs`, `DTOs/FichaDtos.cs`, `Planillas/Ficha.cs` y `Models/PacientePrograma.cs`: la baja
- `Controllers/IndicadoresController.cs` y `DTOs/IndicadoresDtos.cs`: metas solo de pacientes activos
- `Controllers/PacientesController.cs` y `Planillas/Importador.cs`: los avisos
- `Data/LectorAuditoria.cs`: "Fecha de la baja" y "Motivo de la baja"
- `README.md` e `ISSUNNE.Api.http`: documentación

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 23 casos contra la API y SQL Server, con datos inventados en una base aparte: permisos por sede, validaciones, reactivación, metas, importación y auditoría.
- [x] Los casos de derivaciones y de auditoría de nuevo.

## Pendientes

- La pantalla para dar de baja y reactivar.
- Mostrar cuántas bajas hubo por mes en los gráficos.
