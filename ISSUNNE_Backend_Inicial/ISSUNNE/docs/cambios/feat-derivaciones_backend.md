# feat/derivaciones_backend

| | |
|---|---|
| **Rama** | `feat/derivaciones_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`) y base de datos, ficha del paciente |
| **Fecha** | 21/12/2026 |

## Resumen

La API guarda a quién se derivó a un paciente, para qué día es el turno y si asistió. La pantalla va en la próxima rama de Frontend.

**Hay que ejecutar `database/scripts/008_ISSUNNE_Derivaciones.sql` antes de iniciar la API.** Sin ese script, la ficha da error.

## Qué se guarda

| Dato | Detalle |
|---|---|
| Profesión | Nutrición, Psicología, Oftalmología, UPCM, etc. Es texto libre |
| Fecha del turno | Obligatoria. Puede ser futura |
| ¿Asistió? | Sí, No, o vacío mientras no se sepa |

## Reglas

- Se cargan en los dos programas y pertenecen al programa y la sede que derivan. Cada administrador ve y modifica solo las de su sede.
- No se puede indicar si asistió antes del día del turno.
- No se puede repetir la misma profesión el mismo día para el mismo programa.
- Si el turno cambia de día, se modifica la fecha.
- Derivar a la otra sede o al otro programa no registra ahí al paciente ni les avisa: hay que darlo de alta, como hasta ahora.
- Cada alta, cambio o baja queda en la auditoría.

Las derivaciones de las planillas no cambian: el texto importado y las preguntas "¿Asistió a Nutrición?" y "¿Asistió a Psicología?" siguen en cada atención. No se convierten solas, porque el texto no indica la fecha del turno.

## Endpoints

- `POST /api/pacientes/{id}/ficha/{vinculoId}/derivaciones`
- `PUT` y `DELETE .../derivaciones/{derivacionId}`
- `GET /api/pacientes/{id}/ficha` incluye `derivaciones` en cada programa, ordenadas por fecha.

## Archivos

- `database/scripts/008_ISSUNNE_Derivaciones.sql` (nuevo)

En `backend/ISSUNNE.Api/`:

- `Models/Derivacion.cs` (nuevo) y `Models/PacientePrograma.cs`
- `Controllers/FichasController.cs`, `DTOs/FichaDtos.cs` y `Planillas/Ficha.cs`
- `Data/IssunneDbContext.cs`: la tabla nueva
- `README.md` e `ISSUNNE.Api.http`: documentación

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] El script 008 se puede ejecutar más de una vez.
- [x] 25 casos contra la API y SQL Server, con datos inventados en una base aparte: permisos por sede, los dos programas, validaciones y auditoría.

## Pendientes

- La pantalla para cargarlas y marcar si asistió.
- Incluirlas en la exportación y en los gráficos.
