# feat/login_frontend

| | |
|---|---|
| **Rama** | `feat/login_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`) |
| **Fecha** | 15/12/2026 |

## Resumen

Crea la aplicación Angular con el inicio de sesión, el menú según el rol y el control de acceso a las pantallas. Las pantallas de Pacientes y Usuarios figuran en el menú, pero todavía muestran "en construcción". No cambia el backend ni la base de datos.

## Decisiones

| Tema | Decisión | Motivo |
|---|---|---|
| Versión | Angular 21 | Funciona con Node 20. Angular 22 pide Node 22 o superior. |
| Diseño | SB Admin 7 (Start Bootstrap) | Gratuita (MIT), con Bootstrap 5 y sin jQuery. SB Admin 2 usa Bootstrap 4 y jQuery. |
| Sesión | `sessionStorage` | Se mantiene al recargar y se borra al cerrar la pestaña, conveniente en PC compartidas. |
| Conexión con la API | Rutas relativas `/api`, con proxy en desarrollo | No hay direcciones fijas en el código ni problemas de CORS. |

De SB Admin se usan solo los estilos; el menú se abre y se cierra con Angular.

## Qué incluye

- **Inicio de sesión:** valida los campos, muestra los mensajes de la API (datos incorrectos, cuenta bloqueada, usuario desactivado) y vuelve a la página que se había pedido. Solo acepta volver a rutas de esta aplicación.
- **Token:** se agrega automáticamente a los pedidos a la API, y a ningún otro sitio.
- **Sesión vencida o revocada:** si la API responde 401, se vuelve al login con un aviso. Se comprueba al abrir la aplicación y en cada pedido.
- **Acceso por rol:**

| Pantalla | Roles |
|---|---|
| Inicio | Todos |
| Pacientes | `SALUD_FAMILIAR`, `UPCM` |
| Usuarios | `ADMINISTRADOR` |

El control de acceso del frontend solo evita mostrar pantallas que no corresponden. Los permisos reales los controla la API.

## Cómo probarlo

1. Tener creada la base (scripts `001` y `002`) y configurado el administrador inicial. Ver `backend/ISSUNNE.Api/README.md`.
2. En `backend/ISSUNNE.Api`: `dotnet run --urls http://localhost:5080`
3. En `frontend`: `npm install` y `npm start`
4. Abrir `http://localhost:4200`

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 11 pruebas automáticas: login, sesión vencida, token, acceso por rol y menú.
- [x] Recorrido completo en Edge con la API real y una base temporal, ya borrada: login correcto e incorrecto, recarga, acceso por rol, usuario desactivado con la sesión abierta, cierre de sesión y menú en escritorio y celular.
- [x] `npm audit --omit=dev`: sin vulnerabilidades en lo que se publica.

## Pendientes y avisos

- Pantallas de Pacientes y de Usuarios.
- El token dura 60 minutos y no se renueva: al vencer hay que iniciar sesión de nuevo y se pierde lo que no se haya guardado.
- `npm audit` informa vulnerabilidades en herramientas de desarrollo de Angular CLI. No llegan al navegador; se corrigen al actualizar Angular.
- Para publicar, el servidor debe servir el frontend y la API bajo el mismo dominio, con HTTPS.
