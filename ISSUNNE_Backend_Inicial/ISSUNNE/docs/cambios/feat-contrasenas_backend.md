# feat/contrasenas_backend

| | |
|---|---|
| **Rama** | `feat/contrasenas_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`), usuarios y sesión |
| **Fecha** | 15/12/2026 |

## Resumen

Cada usuario puede cambiar su contraseña, y un administrador puede restablecer la de otro usuario que la olvidó. No cambia la base de datos ni los endpoints que ya existían. Las pantallas se hacen en una rama aparte del frontend.

## Endpoints nuevos

### `PUT /api/auth/password`: cambiar la propia

Para cualquier usuario con la sesión iniciada.

```json
{ "passwordActual": "...", "passwordNueva": "..." }
```

| Caso | Respuesta |
|---|---|
| Correcto | **200**, con el mismo formato que el login: token nuevo, vencimiento y usuario |
| La contraseña actual no es correcta | **400** |
| La nueva es igual a la actual, o no cumple los requisitos | **400** |
| Cuenta bloqueada por intentos fallidos | **400** |
| Sin sesión | **401** |

- **Cierra las demás sesiones del usuario.** El token con el que se hizo el pedido también deja de servir: el frontend tiene que reemplazarlo por el que devuelve la respuesta.
- **Cuenta los intentos fallidos igual que el login.** Con 5 errores, la cuenta se bloquea 15 minutos, para que nadie adivine la contraseña desde una sesión que quedó abierta.
- Una contraseña actual incorrecta da 400 y no 401, porque la sesión sigue siendo válida y el frontend cierra la sesión cuando recibe 401.

### `PUT /api/usuarios/{id}/password`: restablecer la de otro

Solo para `ADMINISTRADOR`.

```json
{ "passwordNueva": "..." }
```

| Caso | Respuesta |
|---|---|
| Correcto | **204**, sin contenido |
| No cumple los requisitos | **400** |
| Es el propio administrador | **400**: tiene que usar `/api/auth/password` e indicar la actual |
| El usuario no existe | **404** |

- Cierra las sesiones abiertas de ese usuario.
- Desbloquea la cuenta si estaba bloqueada por intentos fallidos.
- No reactiva a un usuario desactivado.

Los requisitos son los mismos del alta: 10 caracteres o más, con mayúscula, minúscula, número y símbolo.

## Archivos

En `backend/ISSUNNE.Api/`:

- `Controllers/AuthController.cs` y `Controllers/UsuariosController.cs`: los endpoints
- `DTOs/AuthDtos.cs`: los datos que reciben
- `Program.cs`: `AddDefaultTokenProviders()`, que Identity necesita para restablecer contraseñas
- `README.md` e `ISSUNNE.Api.http`: documentación y ejemplos

## Pruebas

- [x] `dotnet build` sin errores ni advertencias.
- [x] 28 casos contra la API y SQL Server, con una base temporal ya borrada: respuestas de cada tabla, cierre de sesiones, bloqueo y desbloqueo, permisos, y que un intento fallido no cambie la contraseña ni cierre la sesión.

## Pendientes y avisos

- Pantallas para cambiar y restablecer la contraseña en el frontend.
- **No se obliga a cambiar la contraseña inicial o restablecida.** Hasta que el usuario la cambie, el administrador la conoce. Obligarlo en el primer ingreso requiere una columna nueva en `Usuarios`.
- Los cambios de contraseña todavía no quedan registrados: falta la auditoría.
