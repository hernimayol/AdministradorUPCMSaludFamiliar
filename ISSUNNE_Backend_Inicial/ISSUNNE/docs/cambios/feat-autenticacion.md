# feat/autenticacion

| | |
|---|---|
| **Rama** | `feat/autenticacion` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`) y base de datos |
| **Fecha** | 10/12/2026 |

## Resumen

Agrega inicio de sesión, gestión de usuarios y control de acceso por roles. Desde esta versión **todos los endpoints de pacientes requieren iniciar sesión**, y cada usuario ve y da de alta solo pacientes de los programas que tiene asignados.

Decisiones tomadas:

| Tema | Decisión | Motivo |
|---|---|---|
| Usuarios y contraseñas | ASP.NET Core Identity | Hash seguro de contraseñas, bloqueo por intentos fallidos y roles ya resueltos. |
| Sesión con el front | Token JWT (60 minutos) | Es lo habitual con una API separada del front (Angular). |
| Roles | `ADMINISTRADOR`, `SALUD_FAMILIAR`, `UPCM` | Los roles de programa usan el mismo código que `dbo.Programas`. |
| Tabla de usuarios | Se reutiliza `dbo.Usuarios` | `Auditoria` e `Importaciones` ya tienen claves foráneas hacia esa tabla. |

## Cambios

### 1. Base de datos: `002_ISSUNNE_Identity.sql` (nuevo)

Se ejecuta **después** de `001_ISSUNNE_Initial.sql` y puede ejecutarse más de una vez.

- **Amplía `dbo.Usuarios`** con las columnas de Identity: `UserName`, `PasswordHash`, `SecurityStamp`, `LockoutEnd`, `AccessFailedCount`, etc. Las columnas originales (`UsuarioId`, `Nombre`, `Email`, `Activo`, `FechaAlta`) no cambian.
- **Crea las tablas** `Roles`, `UsuarioRoles` y las auxiliares de Identity (`UsuarioClaims`, `UsuarioLogins`, `UsuarioTokens`, `RolClaims`). Las auxiliares hoy no se usan, pero Identity las requiere.
- **Carga los tres roles.**

El DDL se generó desde el modelo de Entity Framework para que tipos y nombres coincidan exactamente con lo que espera Identity.

### 2. Base de datos: corrección en `001_ISSUNNE_Initial.sql`

Al probar el script con `sqlcmd` apareció un error que en SSMS no se ve. Los índices filtrados (`UX_Pacientes_DNI_Validado`) requieren `QUOTED_IDENTIFIER ON`. SSMS lo activa por defecto, pero `sqlcmd` y otras herramientas no, y ahí el script fallaba. Se agregaron `SET ANSI_NULLS ON` y `SET QUOTED_IDENTIFIER ON` al comienzo de los dos scripts.

### 3. Inicio de sesión (`AuthController`)

- `POST /api/auth/login` recibe email y contraseña, y devuelve el token, su vencimiento y los datos del usuario.
- `GET /api/auth/yo` devuelve el usuario que inició sesión.
- Se usa el mismo mensaje si el email no existe o si la contraseña es incorrecta, para no revelar qué emails están registrados.
- **Bloqueo:** tras 5 intentos fallidos, la cuenta queda bloqueada 15 minutos.
- Un usuario desactivado no puede iniciar sesión.

### 4. Gestión de usuarios (`UsuariosController`, solo `ADMINISTRADOR`)

- `GET /api/usuarios`: lista de usuarios.
- `POST /api/usuarios`: alta con contraseña inicial y roles.
- `PUT /api/usuarios/{id}/roles`: reemplaza los roles del usuario.
- `PUT /api/usuarios/{id}/estado`: activa o desactiva al usuario. **No se borran usuarios**, porque deben quedar para la auditoría.
- Un administrador no puede desactivarse ni quitarse el rol `ADMINISTRADOR` a sí mismo, para que el sistema no quede sin administradores por error.
- **Contraseñas:** mínimo 10 caracteres, con mayúscula, minúscula, número y símbolo.

### 5. Revocación inmediata de tokens

Un JWT sigue siendo válido hasta que vence. Para que desactivar a un usuario o cambiarle los roles tenga efecto **en el momento**, el token incluye el sello de seguridad de Identity (`SecurityStamp`). En cada pedido se verifica que el usuario exista, esté activo y conserve el mismo sello. Desactivar a un usuario o cambiarle los roles renueva el sello, y los tokens anteriores dejan de funcionar.

Costo: una consulta a la base por cada pedido autenticado. Es aceptable con el volumen esperado.

### 6. Pacientes: acceso por programa (`PacientesController`)

- Se requiere el rol `SALUD_FAMILIAR` o `UPCM`. `ADMINISTRADOR` solo, sin rol de programa, recibe 403.
- **Búsqueda y detalle:** solo se devuelven pacientes que pertenecen a algún programa del usuario. De cada paciente se muestran solo los vínculos con esos programas: un usuario de UPCM no ve si el paciente también está en Salud Familiar.
- **Alta:** solo en los programas del usuario. Si no, se devuelve 403.

### 7. Primer administrador (`IdentitySeed`)

Al iniciar, la API crea los roles que falten. Si no existe ningún administrador, crea uno con `AdminInicial:Email`, `AdminInicial:Nombre` y `AdminInicial:Password`, tomados de user-secrets o de variables de entorno. No se crea desde el script SQL porque la contraseña debe guardarse con el hash de Identity.

Si la base no está disponible, la API registra el error y arranca igual, para que `/api/health` siga respondiendo.

### 8. Configuración

- Nueva sección `Jwt` en `appsettings.json` (`Issuer`, `Audience`, `ExpiracionMinutos`), **sin la clave**.
- La clave (`Jwt:Key`, mínimo 32 caracteres) va en **user-secrets** o en la variable de entorno `Jwt__Key`. Si falta, la API no arranca y muestra un mensaje que lo explica.
- Se agregó `UserSecretsId` al `.csproj`.
- Swagger tiene el botón **Authorize** para pegar el token.

### 9. Paquetes agregados

- `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 9.0.11
- `Microsoft.AspNetCore.Authentication.JwtBearer` 9.0.11

## Cómo ponerlo en marcha

1. En SSMS, ejecutar `database/scripts/002_ISSUNNE_Identity.sql`, y antes el `001` si la base no existe.
2. Desde `backend/ISSUNNE.Api`, configurar los secretos:
   ```powershell
   dotnet user-secrets set "Jwt:Key" "<clave aleatoria de 64 caracteres>"
   dotnet user-secrets set "AdminInicial:Email" "admin@issunne.local"
   dotnet user-secrets set "AdminInicial:Password" "<contraseña segura>"
   ```
3. Ejecutar `dotnet run --urls http://localhost:5080`. El log muestra "Se creó el administrador inicial".
4. En Swagger, hacer login, tocar **Authorize**, pegar el token y crear los usuarios de cada programa.

Detalle completo en `backend/ISSUNNE.Api/README.md`.

## Cambios en la API (compatibilidad)

**Cambio que rompe compatibilidad:** los endpoints de `/api/pacientes` devuelven **401** sin token y **403** sin rol de programa. El front tiene que hacer login y enviar `Authorization: Bearer <token>` en cada pedido.

## Archivos

**Nuevos:**
- `backend/ISSUNNE.Api/Auth/Roles.cs`, `Auth/JwtOptions.cs`, `Auth/TokenService.cs`
- `backend/ISSUNNE.Api/Controllers/AuthController.cs`, `Controllers/UsuariosController.cs`
- `backend/ISSUNNE.Api/DTOs/AuthDtos.cs`
- `backend/ISSUNNE.Api/Models/Usuario.cs`
- `backend/ISSUNNE.Api/Data/IdentitySeed.cs`
- `database/scripts/002_ISSUNNE_Identity.sql`

**Modificados:**
- `backend/ISSUNNE.Api/Program.cs`: Identity, JWT, autorización, Swagger y arranque inicial
- `backend/ISSUNNE.Api/Data/IssunneDbContext.cs`: hereda de `IdentityDbContext` y mapea a `Usuarios`, `Roles`, etc.
- `backend/ISSUNNE.Api/Controllers/PacientesController.cs`: `[Authorize]` y filtro por programa
- `backend/ISSUNNE.Api/ISSUNNE.Api.csproj`: paquetes y `UserSecretsId`
- `backend/ISSUNNE.Api/appsettings.json`: sección `Jwt`
- `backend/ISSUNNE.Api/ISSUNNE.Api.http`: ejemplos con login y token
- `backend/ISSUNNE.Api/README.md`, `README.md`
- `database/scripts/001_ISSUNNE_Initial.sql`: `SET QUOTED_IDENTIFIER ON`

## Pruebas

Se ejecutaron sobre una base de prueba temporal (`ISSUNNE_PRUEBA_CLAUDE`, ya eliminada), con SQL Server local:

- [x] `001` y `002` se ejecutan sin errores, también dos veces seguidas. Roles y acentos correctos.
- [x] `dotnet build` sin errores ni advertencias.
- [x] Se crea el administrador inicial al arrancar.
- [x] Sin token → 401. Token inventado → 401.
- [x] Login con contraseña incorrecta → 401 con mensaje genérico. Login correcto → token.
- [x] `GET /api/auth/yo` devuelve el usuario y sus roles.
- [x] `ADMINISTRADOR` sin rol de programa en `/api/pacientes` → 403.
- [x] Alta de usuario con contraseña débil → 400 con el detalle de las reglas. Con rol inexistente → 400.
- [x] Usuario `SALUD_FAMILIAR` en `/api/usuarios` → 403.
- [x] Usuario `SALUD_FAMILIAR` da de alta un paciente en UPCM → 403; en Salud Familiar → 201.
- [x] Usuario `UPCM` no encuentra a ese paciente, ni por búsqueda ni por id (404).
- [x] Desactivar a un usuario invalida su token al instante (401), y ya no puede iniciar sesión.
- [x] Cambiar los roles invalida el token anterior (401).
- [x] El administrador no puede desactivarse ni quitarse el rol `ADMINISTRADOR`.
- [x] 5 intentos fallidos → cuenta bloqueada, incluso con la contraseña correcta.
- [x] Swagger carga con el botón **Authorize**.

## Pendientes y avisos

- **Conflicto esperado al unir con `fix/validaciones_pacientes`:** el único archivo en conflicto es `PacientesController.cs` (comprobado simulando el merge con `git merge-tree`). El README del backend también cambia en las dos ramas, pero Git lo une solo. Quien mergee la segunda debe conservar las validaciones del fix y también `[Authorize]`, `PacientesVisibles()` y el control 403 por programa.
- Un paciente que está solo en un programa no se puede sumar a otro desde el otro programa: el usuario no lo ve, y el alta da 409 por DNI duplicado. Hace falta un endpoint para vincular un paciente existente a otro programa (pendiente).
- No hay renovación de token (refresh token): al vencer los 60 minutos hay que iniciar sesión de nuevo.
- Falta que un usuario pueda cambiar su propia contraseña y que un administrador pueda restablecerla.
- Usar HTTPS antes de exponer la API fuera de la PC de desarrollo: hoy el token viaja sin cifrar por HTTP.
