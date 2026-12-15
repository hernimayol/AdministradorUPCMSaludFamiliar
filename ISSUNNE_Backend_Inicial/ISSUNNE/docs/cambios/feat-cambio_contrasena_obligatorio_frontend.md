# feat/cambio_contrasena_obligatorio_frontend

| | |
|---|---|
| **Rama** | `feat/cambio_contrasena_obligatorio_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), contraseñas |
| **Fecha** | 15/12/2026 |

## Resumen

Quien entra con una contraseña inicial o restablecida va directo a "Mi contraseña" y tiene que cambiarla para usar el sistema. Es la pantalla de lo que ya controla la API desde `feat/cambio_contrasena_obligatorio_backend`.

**Necesita esa rama de la API.** Con una API anterior no falla, pero no obliga a cambiar la contraseña.

## Cómo funciona

- Cualquier pantalla que se abra, también escribiendo la dirección o recargando, lleva a "Mi contraseña".
- El menú muestra solo esa opción, y un aviso explica que la contraseña es provisoria.
- Al cambiarla se habilita el resto del menú, sin volver a iniciar sesión. El mensaje de confirmación tiene un enlace al inicio.
- En el alta de usuario y al restablecer una contraseña, se le avisa al administrador que el usuario va a tener que elegir otra.

## Archivos

En `frontend/src/app/`:

- `core/auth/auth.guards.ts`: `conClavePropia`, que lleva a "Mi contraseña"
- `core/auth/auth.models.ts`: campo `debeCambiarPassword` del usuario
- `app.routes.ts`: aplica el control a todas las pantallas con sesión, también a las que se agreguen
- `layout/layout.ts`: menú reducido
- `features/mi-contrasena/` y `features/usuarios/`: avisos
- Pruebas de sesión, pacientes, usuarios y contraseña

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 45 pruebas automáticas, 5 de ellas nuevas.
- [x] Recorrido en Edge con la API de `feat/cambio_contrasena_obligatorio_backend` y una base temporal, ya borrada: administrador inicial, usuario nuevo y contraseña restablecida.
- [x] Vista en celular (360 px) sin desbordes.
