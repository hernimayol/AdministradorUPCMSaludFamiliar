# feat/contrasenas_frontend

| | |
|---|---|
| **Rama** | `feat/contrasenas_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), contraseñas |
| **Fecha** | 15/12/2026 |

## Resumen

Agrega las pantallas para los dos endpoints de `feat/contrasenas_backend`: cada usuario puede cambiar su contraseña y el administrador puede restablecer la de otro. No cambia el backend ni la base de datos.

## Pantallas

### Mi contraseña (`/mi-contrasena`)

- Está en el menú para todos los roles.
- Pide la contraseña actual, la nueva y repetir la nueva.
- Antes de enviar, controla que la nueva cumpla los requisitos, que sea distinta de la actual y que las dos coincidan.
- Al cambiarla, el usuario sigue trabajando en esa pestaña. Sus otras sesiones se cierran.
- Tras 5 intentos con la contraseña actual equivocada, la API bloquea la cuenta 15 minutos.

### Restablecer desde Usuarios (`/usuarios`)

- Botón **Contraseña** en la fila de cada usuario, solo para `ADMINISTRADOR`. No aparece en la fila propia: para eso está "Mi contraseña".
- Cierra la sesión que ese usuario tenga abierta y desbloquea la cuenta. Si el usuario está desactivado, sigue desactivado.
- El administrador tiene que pasarle la contraseña nueva en privado.

## Archivos

En `frontend/src/app/`:

- `features/mi-contrasena/`: pantalla y pruebas (nuevo)
- `shared/clave-nueva.ts`: campo de contraseña nueva con sus requisitos. Antes era parte del alta de usuario; ahora lo usan las tres pantallas (nuevo)
- `features/usuarios/`: restablecer desde la lista, y el alta usa el campo compartido (modificado)
- `core/auth/auth.service.ts`: cambia la contraseña y guarda la sesión nueva que devuelve la API (modificado)
- `app.routes.ts` y `layout/layout.ts`: ruta y opción de menú (modificados)

También se actualizó la lista de avances de `README.md`.

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 40 pruebas automáticas, 10 de ellas nuevas.
- [x] Recorrido en Edge con la API real y una base temporal, ya borrada: alta, cambio de contraseña con dos sesiones abiertas, contraseña actual equivocada, la contraseña vieja deja de servir, restablecimiento con la sesión del usuario abierta e ingreso con la contraseña nueva.
- [x] Vista en celular (360 y 390 px) sin desbordes.

## Pendientes y avisos

- **El sistema no obliga a cambiar la contraseña inicial o restablecida.** El administrador la conoce hasta que el usuario la cambie. Obligarlo en el primer ingreso requiere una columna nueva en la base y cambios en la API.
- Si cambian las reglas de contraseña en `Program.cs`, hay que actualizar también `REQUISITOS`, que ahora está en `shared/clave-nueva.ts`.
