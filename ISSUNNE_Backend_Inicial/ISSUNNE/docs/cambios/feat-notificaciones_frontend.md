# feat/notificaciones_frontend

| | |
|---|---|
| **Rama** | `feat/notificaciones_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`): barra superior y auditoría |
| **Fecha** | 23/12/2026 |

## Resumen

Agrega el botón de notificaciones en la barra superior. Por ahora avisa cuando la API borró los registros vencidos de la auditoría. Queda listo para otros avisos: muestra cualquier notificación que mande la API. La pantalla de Auditoría ahora muestra esos borrados. Necesita la API de `feat/retencion_auditoria_backend` y el script `013_ISSUNNE_Notificaciones.sql`.

## Cómo funciona

- **Botón:** está en la barra superior, junto al nombre del usuario, con la cantidad sin leer. Pregunta al entrar, cada 5 minutos y al abrir la lista. No aparece con la contraseña provisoria, porque en ese caso la API no responde nada más.
- **Lista:** muestra las 30 más nuevas, con la fecha y la hora de Argentina. Las que no se leyeron tienen el título en negrita, el fondo celeste y la marca "Nueva". El administrador general ve también de qué sede es cada una.
  - "Ver" abre la pantalla del aviso, lo da por leído y cierra la lista.
  - "Marcar como leída" marca solo esa notificación, y "Marcar todas como leídas" marca todas.
  - Se cierra con Escape, que devuelve el foco al botón, o al tocar fuera de la lista.
  - En el celular, la lista ocupa todo el ancho.
- **Errores:** si falla la consulta en segundo plano, no se muestra nada. Con la lista abierta, aparece un aviso.
- **Auditoría:** la acción nueva se muestra como "Borró lo vencido", con cuántos registros de cada acción y hasta qué fecha. El administrador general tiene la opción "Borrados de registros vencidos" en "Qué ver", y esos registros también aparecen en "Todo". Las sedes no tienen esa opción porque no los ven.

## Archivos

En `frontend/src/app/`:

- `features/notificaciones/` (nuevo): el botón y la lista, su servicio, sus modelos y sus pruebas
- `layout/layout.ts` y `.html`: el botón en la barra superior
- `features/auditoria/auditoria.models.ts` y `auditoria.ts`: la acción de borrado de vencidos y su opción
- Las pruebas de la auditoría

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 146 pruebas unitarias, 11 de ellas nuevas:
  - el número sin leer, y sin número cuando no hay;
  - la lista, con las nuevas y la sede;
  - marcar una y todas, y que "Ver" abre la pantalla;
  - cerrar con Escape y al tocar afuera;
  - los errores, y que vuelve a preguntar cada 5 minutos;
  - los borrados de vencidos en la auditoría, solo para el administrador general.
- [x] 14 comprobaciones en Edge contra la API y SQL Server, con un borrado real de un registro inventado de 11 años en una base aparte:
  - el administrador general ve la notificación del borrado y una de Corrientes;
  - "Ver" lleva a la auditoría, que muestra el borrado;
  - marcar todas queda guardado al recargar;
  - Corrientes ve solo la suya y Chaco no la ve;
  - a 360 px la lista entra en la pantalla.

  Sin errores en la consola.

## Pendientes

- La API escribe "Se borraron 1 registro que pasaron el plazo..." cuando borra uno solo. Se corrige en una rama de backend aparte.
