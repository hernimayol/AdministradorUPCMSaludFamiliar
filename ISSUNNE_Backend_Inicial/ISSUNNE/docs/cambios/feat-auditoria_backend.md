# feat/auditoria_backend

| | |
|---|---|
| **Rama** | `feat/auditoria_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`), auditoría |
| **Fecha** | 15/12/2026 |

## Resumen

Cada alta, modificación o baja queda registrada en la tabla `Auditoria`: quién la hizo, cuándo y qué cambió. Es automático para todas las tablas, también las que se agreguen más adelante.

La tabla ya existía desde el script 001. **No hay que ejecutar ningún script nuevo**, y los endpoints no cambian.

## Qué se registra

| Columna | Contenido |
|---|---|
| `UsuarioId` | Quien hizo el cambio. Vacío si lo hizo la API sin una sesión iniciada, por ejemplo al crear el primer administrador o al bloquear una cuenta |
| `Entidad` y `EntidadId` | Tabla y fila |
| `Accion` | `ALTA`, `MODIFICACION` o `BAJA` |
| `Fecha` | Hora UTC: en Argentina son 3 horas menos |
| `Detalle` | JSON con los valores. En una modificación, solo los campos que cambiaron, con el valor anterior y el nuevo |

Por ejemplo, al desactivar un usuario:

```json
{ "Activo": { "antes": true, "despues": false } }
```

- **Contraseñas:** se registra que cambiaron, nunca el valor.
- **Todo o nada:** el cambio y su registro se guardan en la misma transacción. Si falla la auditoría, el cambio tampoco se guarda.
- No se registra lo que no cambió nada, ni los datos internos de Identity.

En el `README.md` del backend hay una consulta SQL para ver los últimos registros.

## Para programar

Los datos se modifican siempre con `SaveChangesAsync`. `ExecuteUpdate`, `ExecuteDelete` y el SQL directo no pasan por la auditoría. `SaveChanges` (sin Async) da error, para que nadie la saltee sin querer.

## Archivos

En `backend/ISSUNNE.Api/`:

- `Data/Auditor.cs`: detecta los cambios y arma los registros (nuevo)
- `Models/RegistroAuditoria.cs`: la tabla `Auditoria` (nuevo)
- `Data/IssunneDbContext.cs`: guarda la auditoría junto con cada cambio (modificado)
- `Program.cs`: acceso al usuario de la sesión, y silencia un aviso de EF que no aplica (modificado)
- `README.md` (modificado)

También se actualizó el `README.md` general.

## Pruebas

- [x] `dotnet build` sin errores ni advertencias.
- [x] 14 casos contra la API y SQL Server, con una base temporal ya borrada: usuarios, roles, contraseñas, bloqueo por intentos fallidos, pacientes y sus programas, altas rechazadas, altas simultáneas, y que un error en la auditoría no deje el paciente guardado.

## Pendientes y avisos

- **No se registra quién consulta un paciente**, solo quién lo modifica.
- No hay pantalla para ver la auditoría. Al hacerla hay que decidir quién la ve: `Detalle` contiene datos de pacientes, y hoy el rol `ADMINISTRADOR` no puede verlos.
- Quien tenga acceso directo a SQL Server puede modificar datos sin que quede registro, y también la tabla `Auditoria`. Conviene limitar esos permisos en el servidor definitivo.
