# feat/unir_pacientes_backend

| | |
|---|---|
| **Rama** | `feat/unir_pacientes_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`), pacientes |
| **Fecha** | 21/12/2026 |

## Resumen

Cuando una persona quedó cargada dos veces, sus dos fichas se pueden juntar en una. Queda la que se elige como principal y la otra se borra. **No se puede deshacer**, por eso primero se puede consultar qué va a pasar sin cambiar nada.

No hay scripts nuevos para ejecutar en la base.

## Endpoints

| Método y ruta | Qué hace |
|---|---|
| `GET /api/pacientes/{id}/unir/{otraId}` | Muestra qué pasaría: datos que no coinciden, programas y cantidades. No cambia nada |
| `POST /api/pacientes/{id}/unir/{otraId}` | Las une. Queda `id` y se borra `otraId` |

## Reglas

- **Datos distintos:** vale el de la ficha principal. Lo que le falte se completa con la otra.
- **DNI:** si uno de los dos está validado, queda ese. Si los dos están validados no se pueden unir, porque serían dos personas.
- **Programas:** si las dos están en el mismo programa y sede, se juntan. Si no, el programa pasa entero.
- **Atenciones y gastos:** pasan todos. Los que son iguales en todos sus datos quedan una sola vez.
- **Derivaciones:** la misma profesión el mismo día queda una sola vez.
- **Fecha de ingreso:** la más antigua.
- **Bajas:** si en una de las dos el paciente sigue activo, queda activo. Si las dos están de baja, vale la última.
- **Permisos:** un administrador de sede une fichas que sean solo de su sede. Si alguna también se atiende en la otra, lo hace el administrador general, y el mensaje no dice por qué.
- **Auditoría:** queda registrado quién las unió y todo lo que se borró. El historial de la ficha borrada pasa a verse en la principal.
- **De a una por vez:** las uniones y las importaciones esperan su turno. Sin eso, dos personas que unieran las mismas fichas a la vez podían borrar las dos.

## Archivos

| Archivo | Cambio |
|---|---|
| `Controllers/UnionesController.cs` | Nuevo: los dos endpoints |
| `Data/UnionPacientes.cs` | Nuevo: arma y aplica la unión |
| `DTOs/UnionDtos.cs` | Nuevo: respuesta de la consulta previa |
| `Data/IssunneDbContext.cs` | `EsperarTurnoAsync`, que antes estaba dentro de la importación |
| `Controllers/ImportacionesController.cs` | Usa `EsperarTurnoAsync` |
| `Data/LectorAuditoria.cs` | Permite reutilizar los nombres y formatos de los datos |
| `README.md`, `backend/ISSUNNE.Api/README.md`, `ISSUNNE.Api.http` | Documentación |

## Pruebas

31 casos contra una base de prueba con datos inventados: consulta previa, unión, DNI, bajas, permisos por sede, auditoría, uniones cruzadas al mismo tiempo y atenciones cargadas durante la unión. También se volvieron a correr las pruebas de derivaciones, auditoría, bajas e importación.

## Pendientes

- La pantalla para unir fichas.
- Si más adelante se importa una planilla con una fila sin DNI que usa el ID de la ficha borrada, podría crearse otra vez. Conviene cargar el DNI antes de importar.
