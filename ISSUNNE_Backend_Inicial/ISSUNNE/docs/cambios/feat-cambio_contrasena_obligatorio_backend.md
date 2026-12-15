# feat/cambio_contrasena_obligatorio_backend

| | |
|---|---|
| **Rama** | `feat/cambio_contrasena_obligatorio_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`) y base de datos, usuarios y sesión |
| **Fecha** | 15/12/2026 |

## Resumen

La contraseña que pone un administrador es provisoria: el usuario tiene que cambiarla antes de usar el sistema. Así, el administrador deja de conocerla. La pantalla se hace en una rama aparte del frontend.

## Antes de usar esta versión

**Hay que ejecutar `database/scripts/003_ISSUNNE_CambioPassword.sql` en la base `ISSUNNE`**, después del 001 y el 002. Sin ese script falla todo lo que usa usuarios, incluido el inicio de sesión.

El script agrega la columna `DebeCambiarPassword` a `Usuarios`. Se puede ejecutar más de una vez.

**Cuidado con la instancia de SQL Server.** Los scripts usan la base llamada `ISSUNNE`. Si en esa instancia ya hay otra base con ese nombre, de otro sistema, la modifican. Antes de ejecutarlos, comprobar que sea la de este proyecto.

## Cómo funciona

| Situación | ¿Tiene que cambiarla? |
|---|---|
| Usuario nuevo | Sí |
| Un administrador le restableció la contraseña | Sí |
| Administrador inicial, creado desde la configuración | Sí |
| El usuario ya cambió su contraseña | No |
| Usuario que ya existía al ejecutar el script | No. Para obligarlo, restablecerle la contraseña |

Mientras no la cambie, puede iniciar sesión, pero de los endpoints que piden sesión solo funcionan:

- `GET /api/auth/yo`
- `PUT /api/auth/password`

Los demás responden **403**:

```json
{ "mensaje": "Antes de seguir tenés que cambiar tu contraseña.", "codigo": "DEBE_CAMBIAR_PASSWORD" }
```

- El control está en la API, no solo en la pantalla: no se puede saltear.
- Los endpoints con `[Authorize]` que se agreguen más adelante quedan protegidos sin hacer nada. Para exceptuar uno se usa `[PermitirPasswordPendiente]`.
- Los datos del usuario (login, `yo` y usuarios) incluyen un campo nuevo, `debeCambiarPassword`.

## Archivos

- `database/scripts/003_ISSUNNE_CambioPassword.sql`: la columna nueva (nuevo)

En `backend/ISSUNNE.Api/`:

- `Auth/PasswordPendiente.cs`: el control que responde 403 (nuevo)
- `Program.cs`: activa el control (modificado)
- `Controllers/AuthController.cs`, `Controllers/UsuariosController.cs` y `Data/IdentitySeed.cs`: ponen y quitan la marca (modificados)
- `Models/Usuario.cs`, `DTOs/AuthDtos.cs` y `Data/IssunneDbContext.cs` (modificados)
- `README.md` e `ISSUNNE.Api.http`: documentación (modificados)

También se actualizó el `README.md` general.

## Pruebas

- [x] `dotnet build` sin errores ni advertencias.
- [x] Los scripts 001, 002 y 003 en orden, y el 003 dos veces seguidas.
- [x] 24 casos contra la API y SQL Server, con una base temporal ya borrada: bloqueo y habilitación para administrador y para UPCM, que un cambio fallido no quite la marca, que un restablecimiento fallido no la ponga, y que los endpoints públicos sigan funcionando.

## Pendientes y avisos

- **Frontend:** llevar a "Mi contraseña" a quien tenga la marca. Hasta entonces, esos usuarios ven el mensaje de la API y tienen que entrar a "Mi contraseña" desde el menú. Conviene pasar a `main` primero `feat/contrasenas_frontend`, que agrega esa pantalla.
