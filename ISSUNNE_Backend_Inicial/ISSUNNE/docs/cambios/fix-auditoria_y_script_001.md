# fix/auditoria_y_script_001

| | |
|---|---|
| **Rama** | `fix/auditoria_y_script_001` |
| **Rama destino** | `Backend` |
| **Tipo** | Corrección (fix) |
| **Módulo** | API (`ISSUNNE.Api`) y base de datos |
| **Fecha** | 21/12/2026 |

## Resumen

Corrige dos errores. **No hay que ejecutar ningún script** en una base que ya funciona.

## Qué se corrigió

### Fechas con "00:00" en la auditoría

Al dar de alta a un paciente, la fecha de ingreso se veía como "21/12/2026 00:00". Ahora se ve "21/12/2026", también en los registros anteriores.

### Volver a ejecutar el script 001

El script 001 creaba un índice que no deja repetir el mismo programa en un paciente. El 004 lo reemplaza por otro que tiene en cuenta la sede, pero al ejecutar de nuevo el 001 volvía el primero. Entonces:

- si ya había un paciente en el mismo programa en las dos sedes, el script daba error;
- si no había ninguno, el índice quedaba y después no se podía cargar ese caso.

Ahora el 001 lo crea solo si la base todavía no tiene sedes. Si alguien ya volvió a ejecutar el 001 anterior, se arregla ejecutando el 004.

## Archivos

- `backend/ISSUNNE.Api/Data/LectorAuditoria.cs`
- `database/scripts/001_ISSUNNE_Initial.sql`
- `README.md`: la pantalla de auditoría figura como hecha

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] Los scripts 001 a 009 se ejecutan de nuevo sin errores en una base con un paciente en las dos sedes, y el índice anterior no vuelve.
- [x] 35 casos de la auditoría contra la API y SQL Server, con datos inventados en una base aparte. Uno es nuevo: la fecha de ingreso sin hora.
