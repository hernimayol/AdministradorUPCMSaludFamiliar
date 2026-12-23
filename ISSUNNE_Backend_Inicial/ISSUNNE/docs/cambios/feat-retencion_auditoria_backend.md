# feat/retencion_auditoria_backend

| | |
|---|---|
| **Rama** | `feat/retencion_auditoria_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Auditoría y notificaciones: base de datos y API (`ISSUNNE.Api`) |
| **Fecha** | 23/12/2026 |

## Resumen

Hasta ahora la auditoría se guardaba para siempre. Con esta rama, la API borra una vez por día los registros que pasaron su plazo y avisa con una notificación. También agrega las notificaciones, que se van a usar para otros avisos más adelante. Necesita el script `013_ISSUNNE_Notificaciones.sql`. El botón de notificaciones va en la rama de frontend.

## Cómo funciona

### Plazos

Están en la tabla `RetencionAuditoria`, en años por acción:

| Acción | Años |
|---|---|
| Cargas, cambios y borrados (`ALTA`, `MODIFICACION`, `BAJA`) | 10 |
| Fichas vistas, búsquedas y exportaciones (`CONSULTA`, `BUSQUEDA`, `EXPORTACION`) | 2 |

Los cambios en la ficha acompañan a la historia clínica, que se conserva al menos 10 años (Ley 26.529, art. 18). Una acción que no está en la tabla no vence nunca. Es el caso del registro de cada borrado (`DEPURACION`). Para cambiar un plazo, se cambia el valor en la tabla. No hay pantalla para hacerlo.

### Borrado diario

- La API lo hace al minuto de arrancar y después una vez por día, mientras sigue corriendo. Se puede cambiar la espera inicial con `Auditoria:EsperaInicialSegundos`.
- Borra los registros de cada acción más viejos que su plazo. Todo va en una transacción: si algo falla, no borra nada, queda en el log y se vuelve a intentar al día siguiente.
- Si borró algo, lo deja asentado en la auditoría como "DEPURACION", sin usuario ni sede, con cuántos borró de cada acción y hasta qué fecha. Solo lo ve el administrador general, y se puede filtrar con `accion=DEPURACION`.
- Si borró algo, también crea una notificación para el administrador general. Por ejemplo: "Se borraron 2 registros que pasaron el plazo en que se guardan: cargas, 1 de más de 10 años; fichas vistas, 1 de más de 2 años." Su enlace lleva a la auditoría.
- Si no hay nada vencido, no hace nada ni avisa. Con los datos actuales, los primeros registros vencen en diciembre de 2028: son los accesos de este mes.

### Notificaciones

- Tablas `Notificaciones` y `NotificacionesLeidas`. Una notificación tiene tipo, título, mensaje, enlace a una pantalla y sede.
- Una notificación con sede la ven esa sede y el administrador general. Una sin sede, solo el administrador general.
- `GET /api/notificaciones` devuelve las 30 más nuevas, si cada una está leída y cuántas quedan sin leer.
- `POST /api/notificaciones/leidas` con `{ "ids": [...] }` marca esas notificaciones como leídas. Sin `ids`, marca todas. Cada usuario marca las suyas, y una que no ve se ignora.
- Ni las notificaciones ni las lecturas se auditan: las crea la API, y marcar una como leída no cambia datos de nadie.

## Archivos

- `database/scripts/013_ISSUNNE_Notificaciones.sql` (nuevo): las tablas, los plazos y un índice para encontrar lo vencido
- `backend/ISSUNNE.Api/Data/DepuradorAuditoria.cs` (nuevo): el borrado y la tarea diaria
- `backend/ISSUNNE.Api/Controllers/NotificacionesController.cs` y `DTOs/NotificacionDtos.cs` (nuevos)
- `backend/ISSUNNE.Api/Models/Notificacion.cs` y `Models/RetencionAuditoria.cs` (nuevos)
- `backend/ISSUNNE.Api/Data/IssunneDbContext.cs`, `Data/Auditor.cs`, `Program.cs`: las tablas, que no se auditen y la tarea diaria
- `backend/ISSUNNE.Api/Controllers/AuditoriaController.cs`, `Data/LectorAuditoria.cs`, `Models/RegistroAuditoria.cs`: la acción DEPURACION y cómo se muestra
- `backend/ISSUNNE.Api/ISSUNNE.Api.http`: ejemplos

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 22 comprobaciones contra SQL Server, con registros inventados en una base aparte y la primera depuración a los 15 segundos:
  - borra una carga de 11 años y una ficha vista de 3;
  - deja una carga de 9 años, un cambio al que le falta un día para los 10, una búsqueda de 1 año, una depuración de 20 años y una acción sin plazo;
  - lo deja asentado con su detalle, que no ve la sede;
  - crea una notificación con el texto esperado, que no ve la sede;
  - una notificación de Corrientes la ven Corrientes y el administrador general, pero no Chaco;
  - marcar una, todas, una que ya estaba leída o una ajena; cada usuario tiene sus lecturas;
  - no se auditan.
- [x] Al arrancar de nuevo sin nada vencido, no crea ninguna notificación.
- [x] Regresión de la API: validaciones (25), auditoría (35), bajas (23), importación (4), unión de fichas (31), exportar (19), gastos (43), Salud Familiar (47) y meta de HbA1c (23), sin fallas.

## Pendientes

- Rama de frontend: el botón de notificaciones, con la cantidad sin leer y la lista. La pantalla de auditoría también tiene que mostrar la acción "Borrado de vencidos". Hasta que esa rama esté, el administrador general podría ver un registro con una acción que la pantalla no conoce. Eso recién puede pasar dentro de 2 años.
- Las notificaciones viejas no se borran. Ocupan muy poco, y si hace falta se puede agregar un plazo.
