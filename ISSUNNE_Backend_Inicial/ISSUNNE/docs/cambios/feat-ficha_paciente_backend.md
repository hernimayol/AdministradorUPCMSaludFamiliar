# feat/ficha_paciente_backend

| | |
|---|---|
| **Rama** | `feat/ficha_paciente_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`) y base de datos, ficha del paciente |
| **Fecha** | 16/12/2026 |

## Resumen

La API devuelve la ficha completa de un paciente y permite cargarla a mano, con los mismos datos que tienen las planillas. El paciente aparece una sola vez, con la lista de sus atenciones: 1ª, 2ª, etc. Todavía no hay pantallas: van en la próxima rama de Frontend.

## Antes de usar esta versión

**Hay que ejecutar `database/scripts/006_ISSUNNE_Ficha.sql`**, después del 001 al 005. Sin él, la API no puede leer las atenciones. Se puede ejecutar más de una vez y no borra datos:

- Agrega la marca de turno cancelado y la completa en las visitas que ya se importaron.
- Unifica el sexo: lo importado quedaba como `F` o `M`, y lo cargado desde la pantalla como `Femenino` o `Masculino`.

Desde ahora, para iniciar la API alcanza con `dotnet run`. El puerto y el entorno están en `Properties/launchSettings.json`.

## Qué tiene la ficha

- **UPCM:** datos de ingreso, factores de riesgo y la lista de atenciones. Cada una tiene su circuito, derivaciones, estudios, mediciones y observaciones. El IMC lo calcula el sistema.
- **Salud Familiar:** datos del registro y gastos en estudios, en pesos, con el total. Cada gasto que se carga a mano lleva su fecha.

Cada administrador ve y modifica solo lo de su sede.

### Cómo se numeran las atenciones

Van por fecha, pero se respeta el N° de control de la planilla cuando es mayor. Si la primera visita cargada dice 3, se muestra como 3ª atención, porque las anteriores no están en el sistema (por ejemplo, las de abril). La respuesta trae por separado las veces que se atendió y las atenciones cargadas.

### Turnos cancelados

- Se listan con su motivo, pero **no cuentan como atención**.
- Quedan marcados en la base, para **contarlos en los gráficos**.
- En la planilla mensual se reconocen porque tienen 0 en el N° de control. Si la visita no tiene número, se toma como cancelada cuando hay un motivo y ninguna medición.
- Un motivo con N° de control 1 o mayor es una atención normal: el paciente vino, y el motivo explica otra ausencia.
- La planilla única tiene una columna nueva, **¿Turno cancelado?**, para indicarlo directamente.

### Carga a mano

- Se validan los mismos rangos que al importar, y los errores vienen separados por dato.
- A diferencia de la importación, **reemplaza** lo que había. Lo que no se envía queda igual, y lo que se envía vacío se borra.
- No se pueden cargar dos visitas en la misma fecha, salvo que tengan distinto N° de control.
- Una atención o un gasto cargado por error se puede borrar. La auditoría guarda qué tenía y quién lo borró.

## Cambios en la importación

- **ID o DNI repetido:** el mensaje ahora dice que son personas distintas y agrupa las filas de cada una. Por ejemplo: "El ID lo tienen 2 personas distintas (persona 1: JUNIO fila 16; persona 2: JUNIO fila 18, AGOSTO fila 10)". Que una persona se repita porque volvió sigue siendo normal y no se observa.
- **Gastos:** la planilla tiene un solo importe por estudio y a mano se pueden cargar varios, así que se compara con el total. Si no coincide, avisa y conserva lo cargado, para no contar un gasto dos veces.
- Si una visita tiene observaciones distintas en la planilla mensual y en la cardiometabólica, se muestran y se exportan las dos.

## Endpoints

Todos empiezan con `/api/pacientes/{pacienteId}/ficha`. El `vinculoId` es el del paciente en un programa y una sede, y viene en la ficha.

| Método y ruta | Descripción |
|---|---|
| `GET` | Ficha completa |
| `PUT /{vinculoId}/registro` | Datos de ingreso, o registro de Salud Familiar |
| `POST /{vinculoId}/atenciones` | Nueva atención o turno cancelado |
| `PUT` y `DELETE /{vinculoId}/atenciones/{atencionId}` | Modifica o borra |
| `POST /{vinculoId}/gastos` | Nuevo gasto |
| `PUT` y `DELETE /{vinculoId}/gastos/{gastoId}` | Modifica o borra |

Además, `GET /api/planillas/columnas` dice qué datos hay, de qué tipo son y qué opciones tienen, para armar los formularios.

## Archivos

- `database/scripts/006_ISSUNNE_Ficha.sql` (nuevo)

En `backend/ISSUNNE.Api/`:

- `Controllers/FichasController.cs`, `DTOs/FichaDtos.cs`, `Planillas/Ficha.cs` y `Planillas/Visita.cs` (nuevos)
- `Planillas/Conversor.cs` (nuevo): la validación de cada dato, que ahora comparten la importación y la carga a mano
- `Properties/launchSettings.json` (nuevo)
- `Planillas/Importador.cs`, `Exportador.cs`, `Catalogo.cs` y `Valores.cs`, `Models/Upcm.cs`, `Controllers/PacientesController.cs` y `Controllers/PlanillasController.cs`
- `README.md` e `ISSUNNE.Api.http`: documentación

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] El script 006 dos veces seguidas, con visitas y pacientes anteriores.
- [x] 54 casos contra la API y SQL Server, con datos inventados y una base temporal ya borrada: permisos por sede, validaciones, numeración, turnos cancelados, gastos, guardado simultáneo, y exportar y volver a importar sin que cambie nada.

## Pendientes

- Las pantallas de la ficha.
- Modificar los datos personales (nombre, DNI, teléfono).
- Gráficos de gastos y de turnos cancelados, y metas editables.
- Confirmar con el equipo médico si la columna HbA1c tiene glucemias.
