# feat/ver_auditoria_backend

| | |
|---|---|
| **Rama** | `feat/ver_auditoria_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`) y base de datos, auditoría |
| **Fecha** | 21/12/2026 |

## Resumen

La API ya registraba quién cargó, modificó, borró o vio cada dato. Ahora también permite consultarlo. La pantalla va en la próxima rama de Frontend.

**Hay que ejecutar `database/scripts/009_ISSUNNE_Auditoria.sql`, después del 008, antes de iniciar la API.** Sin ese script no se puede guardar nada ni abrir una ficha, porque todo pasa por la auditoría.

## Quién ve qué

- Cada administrador de sede ve los registros de su sede. El administrador general ve todos.
- Los cambios de usuarios los ve solo el administrador general, que es el único que los gestiona.
- Los datos personales de un paciente son compartidos por las dos sedes. Una sede ve los cambios que hizo ella y los que hizo el administrador general, pero no los de la otra. Por eso puede ver un teléfono distinto sin que figure quién lo cambió: ese caso lo resuelve el administrador general.
- Mirar la auditoría también queda registrado, porque muestra datos de pacientes.

Para esto, cada registro guarda ahora la sede y el paciente. El script completa esos datos en los registros anteriores.

## Endpoints

- `GET /api/auditoria`: de lo más nuevo a lo más viejo, de a 50. Filtros, todos opcionales:
  - `desde` y `hasta`: fechas de Argentina, incluidas las dos.
  - `usuarioId` y `accion` (se puede repetir): `ALTA`, `MODIFICACION`, `BAJA`, `CONSULTA`, `BUSQUEDA` o `EXPORTACION`.
  - `pacienteId`: incluye las búsquedas y exportaciones en las que apareció. Sirve para saber quién lo vio.
  - `antesDe`: para pedir la página siguiente.
- `GET /api/auditoria/usuarios`: los usuarios que figuran en esos registros, para el filtro.

Los datos llegan listos para mostrar: "Fecha del turno" en lugar de `FechaTurno`, con el valor anterior y el nuevo. Las contraseñas nunca se muestran.

## Archivos

- `database/scripts/009_ISSUNNE_Auditoria.sql` (nuevo)

En `backend/ISSUNNE.Api/`:

- `Controllers/AuditoriaController.cs`, `DTOs/AuditoriaDtos.cs` y `Data/LectorAuditoria.cs` (nuevos)
- `Data/IssunneDbContext.cs`, `Data/Auditor.cs` y `Models/RegistroAuditoria.cs`: la sede y el paciente de cada registro
- `Controllers/ImportacionesController.cs` y `Controllers/PlanillasController.cs`: indican de qué sede son los datos que muestran
- `README.md` e `ISSUNNE.Api.http`: documentación

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] El script 009 se puede ejecutar más de una vez. Si falta el 008, avisa y no cambia nada.
- [x] 34 casos contra la API y SQL Server, con datos inventados en una base aparte: qué ve cada sede, un paciente en las dos, filtros, páginas y registros anteriores al script.
- [x] Una importación completa, y los 25 casos de derivaciones de nuevo.

## Pendientes

- La pantalla para consultarla.
- Definir cuánto tiempo se conservan los registros.
