# feat/usuarios_frontend

| | |
|---|---|
| **Rama** | `feat/usuarios_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), usuarios |
| **Fecha** | 15/12/2026 |

## Resumen

Reemplaza la pantalla "en construcción" de Usuarios por la gestión completa que permite la API: lista, alta, cambio de roles, y activar o desactivar. Requiere el rol `ADMINISTRADOR`. No cambia el backend ni la base de datos.

## Pantallas

### Lista (`/usuarios`)

- Muestra nombre, email, roles y estado de cada usuario.
- **Roles:** se abre debajo de la fila. Exige al menos un rol, y no deja guardar si no hubo cambios.
- **Activar o desactivar:** pide confirmación y explica qué va a pasar.
- Las dos acciones cierran la sesión que el usuario tenga abierta. La pantalla lo avisa antes de guardar.
- **El propio administrador** no puede desactivarse ni quitarse el rol `ADMINISTRADOR`. Si cambia sus otros roles, tiene que iniciar sesión de nuevo.

### Alta (`/usuarios/nuevo`)

- Nombre, email, contraseña inicial y roles.
- Los requisitos de la contraseña se marcan a medida que se cumplen: 10 caracteres o más, mayúscula, minúscula, número y símbolo.
- El email no admite acentos ni ñ, porque la API lo usa como nombre de usuario.
- Si el email ya está registrado, lo avisa. La API devuelve ese detalle en inglés y la pantalla lo traduce.

## Archivos

En `frontend/src/app/`:

- `features/usuarios/`: las dos pantallas, el selector de roles, el servicio y las pruebas (nuevos)
- `app.routes.ts`: rutas de usuarios (modificado)
- `features/en-construccion/`: eliminado, ya no se usa

También se actualizó la lista de avances de `README.md`.

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 30 pruebas automáticas, 11 de ellas de usuarios.
- [x] Recorrido en Edge con la API real y una base temporal, ya borrada: alta, email repetido, cambio de roles y desactivación con la sesión del usuario abierta, reactivación, y cambio de los roles propios.
- [x] Vista en celular sin desbordes.

## Pendientes y avisos

Dependen de cambios en la API:

- **Cambiar o restablecer contraseñas.** Hoy el administrador conoce la contraseña inicial y el usuario no puede cambiarla. Conviene resolverlo antes de usar el sistema con datos reales.
- Editar el nombre o el email de un usuario.

Si cambian las reglas de contraseña en `Program.cs`, hay que actualizar también `REQUISITOS` en `nuevo-usuario.ts`.
