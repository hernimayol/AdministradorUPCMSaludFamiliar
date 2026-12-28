# feat/notificaciones_ui_frontend

| | |
|---|---|
| **Rama** | `feat/notificaciones_ui_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`): barra superior, notificaciones, mensajes y menú de la cuenta. API (`backend/ISSUNNE.Api/`): mensajes. Base de datos: script `016_ISSUNNE_Mensajes.sql` |
| **Fecha** | 28/12/2026 |

## Resumen

Renueva la barra superior. A la derecha ahora tiene, en este orden:

1. la campana de notificaciones, con un diseño nuevo;
2. un sobre con el **centro de mensajes**, nuevo: cada sede tiene una conversación interna entre sus administradores y los administradores generales;
3. una línea que los separa;
4. el **menú de la cuenta**: el nombre y un círculo con las iniciales, que abre los datos del usuario, la configuración, su actividad y el cierre de sesión.

El nombre suelto y el botón "Cerrar sesión" que había antes pasaron a ese menú.

Los mensajes necesitan la API y el script nuevo: **hay que ejecutar `database/scripts/016_ISSUNNE_Mensajes.sql` en la base antes de usar esta versión**.

## Cómo funciona

### Notificaciones

- **Encabezado:** una franja azul con "NOTIFICACIONES" en mayúsculas y, a la derecha, cuántas hay sin leer.
- **Cada aviso:**
  - un círculo de color con el ícono de su tipo;
  - a la derecha, la fecha y la sede en gris, y debajo el título en negrita y el mensaje;
  - las nuevas tienen el fondo celeste y un punto azul;
  - el mensaje se corta en 3 líneas (el texto completo aparece al pasar el mouse, y el detalle está en "Ver").
- **Íconos y colores por tipo:**

  | Tipo | Ícono | Color |
  |---|---|---|
  | Turno de hoy o de mañana | calendario | azul |
  | Falta cargar el próximo control | calendario con una cruz | amarillo |
  | HbA1c vencidas | gota | rojo |
  | Importación con errores | archivo con alerta | amarillo |
  | Cuenta bloqueada | candado | rojo |
  | Registros de la auditoría borrados | caja de archivo | celeste |
  | Un solo administrador general | escudo | gris |

  Un tipo nuevo que todavía no tiene el suyo usa una campana azul.
- **Pie:** "Marcar todas como leídas", centrado, solo si hay alguna sin leer.
- **Animación:** la lista aparece con un desplazamiento y un fundido cortos. Si el sistema está configurado para reducir el movimiento, aparece sin animación.
- **Contador de la campana:** con un borde del color de la barra, para que se separe del ícono.

### Centro de mensajes (el sobre)

- Hay **una conversación por sede**, entre los administradores de esa sede y los administradores generales.
  - El administrador de una sede ve solo la suya, con el título "Administradores generales".
  - El administrador general ve una por sede, con el nombre de la sede.
- **El sobre** muestra cuántos mensajes no se leyeron y se actualiza cada minuto. Al abrirlo, la lista tiene el mismo diseño que las notificaciones. Cada conversación muestra:
  - las iniciales de quien escribió el último mensaje, con un punto verde si hay nuevos;
  - el último mensaje (con "Vos:" si es propio);
  - quién lo escribió, hace cuánto ("hace 5 min", "ayer"…) y cuántos nuevos hay.
- **"Ver todos los mensajes"** abre la pantalla **Mensajes** (`/mensajes`):
  - el general elige la sede en una lista de la izquierda, con los no leídos de cada una;
  - los mensajes propios van a la derecha en azul y los de los demás a la izquierda, con el nombre y la marca "Administrador general" cuando corresponde;
  - "Ver mensajes anteriores" trae los más viejos de a 50;
  - se escribe abajo y se envía con el botón o con Ctrl + Enter. Hasta 2000 caracteres, con un contador;
  - con la pantalla abierta, se buscan mensajes nuevos cada 30 segundos;
  - abrir una conversación la da por leída.
- La pantalla recuerda no escribir datos de pacientes que no hagan falta.
- Los mensajes no se pueden modificar ni borrar. No se guardan en la auditoría, igual que las notificaciones.

### Menú de la cuenta

- El botón muestra el nombre (en el celular, solo las iniciales) y un círculo con las iniciales. El color del círculo sale del nombre, así cada persona tiene siempre el mismo.
- Al abrirlo:
  - **arriba:** las iniciales, el nombre, el correo y el rol (Administrador general, Corrientes o Chaco);
  - **Configuración:** "Cambiar mi contraseña", la pantalla que ya existía;
  - **Mi actividad:** "Lo que cargué, cambié o vi". Abre la Auditoría ya filtrada por ese usuario, con todo lo que hizo. No aparece mientras la contraseña es provisoria;
  - **Cerrar sesión.**
- No se agregó ninguna pantalla nueva para esto: usa las que ya estaban.

Las tres listas se cierran con Escape o tocando afuera. Los íconos son SVG propios dentro de la página: no se agregó ninguna biblioteca.

### API

| Método | Qué hace |
|---|---|
| `GET /api/mensajes` | Las conversaciones del usuario, de la que tiene el mensaje más nuevo a la más vieja, con el último mensaje y cuántos no leyó |
| `GET /api/mensajes/{sede}` | Los últimos 50 mensajes, del más viejo al más nuevo. Con `antesDe`, los anteriores a ese mensaje. Sin `antesDe`, la da por leída |
| `POST /api/mensajes/{sede}` | Escribe un mensaje: `{ "texto": "..." }`. Se le sacan los espacios de los extremos. Vacío o de más de 2000 caracteres, responde 400 |

Una sede ajena o que no existe responde 404 "No se encontró la conversación.".

### Base de datos (`016_ISSUNNE_Mensajes.sql`)

- `Mensajes`: sede, quién lo escribió, fecha (UTC) y texto (hasta 2000 caracteres, no vacío).
- `MensajesLeidos`: el último mensaje que leyó cada usuario en cada conversación.

Se puede ejecutar más de una vez.

## Archivos

**Base de datos**

- `database/scripts/016_ISSUNNE_Mensajes.sql`: nuevo

**API**

- `backend/ISSUNNE.Api/Models/Mensaje.cs`, `DTOs/MensajesDtos.cs` y `Controllers/MensajesController.cs`: nuevos
- `backend/ISSUNNE.Api/Data/IssunneDbContext.cs`: las tablas nuevas
- `backend/ISSUNNE.Api/Data/Auditor.cs`: los mensajes no van a la auditoría automática
- `backend/ISSUNNE.Api/README.md` y `ISSUNNE.Api.http`: los endpoints nuevos

**Frontend**

- `frontend/src/app/layout/layout.html` y `layout.ts`: la barra superior nueva
- `frontend/src/app/layout/perfil.*`: el menú de la cuenta (nuevo)
- `frontend/src/app/shared/avatar.ts`: el círculo con las iniciales (nuevo)
- `frontend/src/app/shared/panel-barra.scss`: el diseño que comparten las listas de la barra (nuevo)
- `frontend/src/app/features/mensajes/`: el centro de mensajes, la pantalla Mensajes y el servicio (nuevos)
- `frontend/src/app/features/notificaciones/`: el nuevo diseño, y el ícono y el color de cada tipo (`estiloDe`)
- `frontend/src/app/features/auditoria/auditoria.ts`: se puede abrir filtrada por un usuario (`/auditoria?usuario=7`)
- `frontend/src/app/app.routes.ts`: la ruta `/mensajes`
- `frontend/src/styles.scss`: la línea que separa la barra
- Pruebas: `notificaciones.spec.ts`, `centro-mensajes.spec.ts`, `mensajes.spec.ts`, `perfil.spec.ts`, `avatar.spec.ts` y `auditoria.spec.ts`. En `pacientes.spec.ts` se le dio más tiempo a una espera que a veces fallaba con la PC cargada.

También se actualizó el `README.md` general.

## Pruebas

- [x] La API y el frontend compilan sin errores ni advertencias.
- [x] 205 pruebas unitarias del frontend, todas pasan. Son 23 nuevas:
  - los íconos de las notificaciones;
  - el sobre: contador, lista del general y de una sede, enlaces, cierre y la consulta cada minuto;
  - la pantalla Mensajes: los mensajes de cada lado, enviar con el botón y con Ctrl + Enter, un error de la API, la lista de sedes del general y los mensajes anteriores;
  - el menú de la cuenta: datos, opciones, "Mi actividad", contraseña provisoria y cerrar sesión;
  - las iniciales y el color del círculo;
  - la Auditoría filtrada por un usuario.
- [x] 20 comprobaciones de la API, con una base de prueba con datos inventados: cada sede ve solo su conversación y el general todas, sede ajena o inexistente, texto vacío o largo, espacios de los extremos, no leídos y leídos, mensajes anteriores y que no quedan en la auditoría.
- [x] 3 comprobaciones en Edge de las notificaciones: los íconos de 7 tipos, sin desbordes a 360 px y sin errores en la consola.
- [x] 12 comprobaciones en Edge de los mensajes y el menú, con la API y la base de prueba:
  - el orden de la barra;
  - una sede escribe con el botón y el general lo ve sin leer, abre la conversación desde el sobre y contesta con Ctrl + Enter;
  - la sede ve la respuesta con la marca "Administrador general";
  - el menú muestra el correo y la sede; "Mi actividad" abre la Auditoría filtrada; Configuración abre el cambio de contraseña; Cerrar sesión vuelve al inicio de sesión;
  - sin desbordes a 360 px y sin errores en la consola.
- [x] Se revisó a mano cómo se ve en PC y en el celular.

## Pendientes

- Ejecutar `database/scripts/016_ISSUNNE_Mensajes.sql` en la base.
- Tarea 7: monitoreo y registros de la API en el servidor.
