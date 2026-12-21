# feat/metas_backend

| | |
|---|---|
| **Rama** | `feat/metas_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`) y base de datos, metas de UPCM |
| **Fecha** | 21/12/2026 |

## Resumen

Cada sede tiene sus metas de UPCM y las puede cambiar. La API dice si cada paciente las cumple y cuántos lo hacen por sede. Las pantallas van en la próxima rama de Frontend.

**Hay que ejecutar `database/scripts/007_ISSUNNE_Metas.sql` antes de iniciar la API.** Sin ese script, la ficha y los gráficos dan error.

## Metas

Las dos sedes arrancan con los valores de la planilla:

| Meta | Valor inicial |
|---|---|
| Presión arterial | menor a 130/80 mmHg |
| LDL | menor a 70 mg/dL |
| Triglicéridos | menor a 150 mg/dL |
| Actividad física | al menos 150 min por semana |
| Adherencia | al menos 80 % |

- Los administradores de cada sede ven y cambian solo las de la suya. El administrador general, las de las dos.
- A cada paciente se lo compara con las metas de la sede donde se atiende. Si se atiende en las dos, cada una usa las suyas.
- Si las sedes ponen valores distintos, sus porcentajes de cumplimiento no se pueden comparar directamente.
- Cada cambio queda en la auditoría, con el valor anterior y el nuevo.
- **HbA1c no está incluida**, hasta que el equipo médico confirme si esa columna tiene glucemias.

## Cómo se decide si un paciente cumple

- Se usa su **última medición** de cada dato, aunque sea de una visita anterior a la última. Si nunca se midió en un control, se usa el dato con el que ingresó, y la respuesta lo aclara.
- **Menor a** no incluye el valor: con una meta de LDL menor a 70, un 70 no cumple. **Al menos** sí lo incluye.
- La presión se cumple solo si están en meta los dos valores. Si en un control falta uno, se usa el anterior que tenga los dos.
- Si nunca se midió, figura sin medición, no como que no cumple.
- Se calcula al consultar: si cambia una meta, se actualizan todos los pacientes, sin guardar con qué meta se los comparaba antes.

## Endpoints

| Método y ruta | Qué hace |
|---|---|
| `GET /api/metas` | Las metas de las sedes del usuario, con los valores permitidos |
| `PUT /api/metas/{sede}` | Cambia una o más. Con una sede ajena responde 404. Si alguna tiene un error, no se guarda ninguna |
| `GET /api/pacientes/{id}/ficha` | Suma `metas` en UPCM: objetivo, última medición, fecha y si cumple |
| `GET /api/indicadores` | Suma `metas`: cuántos pacientes cumplen, cuántos no y cuántos no tienen medición, por sede |

## Archivos

- `database/scripts/007_ISSUNNE_Metas.sql` (nuevo)

En `backend/ISSUNNE.Api/`:

- `Planillas/Metas.cs`, `Controllers/MetasController.cs`, `DTOs/MetasDtos.cs` y `Models/MetaUpcm.cs` (nuevos)
- `Controllers/FichasController.cs`, `Controllers/IndicadoresController.cs`, `Planillas/Ficha.cs`, `DTOs/FichaDtos.cs` y `DTOs/IndicadoresDtos.cs`: incluyen las metas
- `Data/IssunneDbContext.cs`: la tabla nueva
- `Planillas/Valores.cs`: el formato de los números se usa también en las metas
- `README.md` e `ISSUNNE.Api.http`: documentación

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] Los scripts 001 a 007 se ejecutan en orden sobre una base nueva, y el 007 se puede repetir.
- [x] 41 casos contra la API y SQL Server, con datos inventados en una base aparte: permisos y metas por sede, última medición, valores justo en el límite, cantidades por sede, validaciones y auditoría.

## Pendientes

- Pantalla para cambiar las metas, y mostrarlas en la ficha y en los gráficos.
- Meta de HbA1c.
- El IMC, las diferencias y el estado de las metas en la exportación.
