# feat/avisos_notificaciones_backend

| | |
|---|---|
| **Rama** | `feat/avisos_notificaciones_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Notificaciones, turnos y ficha de Salud Familiar: base de datos y API (`ISSUNNE.Api`) |
| **Fecha** | 28/12/2026 |

## Resumen

La campana de notificaciones ahora avisa de cinco cosas más:

1. **Turnos de mañana:** el próximo control de UPCM, el próximo turno de Salud Familiar y las derivaciones (Nutrición, Psicología...). Por ejemplo: "Se acerca el turno de Pérez, Ana con Nutrición para el 29/12/2026 (mañana)".
2. **Próximo control sin cargar:** pacientes de UPCM con 2 atenciones o más que en la última no tienen cargado el próximo control.
3. **HbA1c vencidas** de UPCM.
4. **Importaciones con errores:** una importación sin confirmar con filas observadas.
5. **Cuentas bloqueadas** por contraseñas incorrectas.

También:
- agrega el **próximo turno** en las atenciones de Salud Familiar;
- agrega `GET /api/turnos`, con los próximos turnos y los pacientes sin próximo control, para la pantalla que va en la rama de frontend.

Necesita el script `015_ISSUNNE_Avisos.sql`.

## Cómo funciona

### Turnos

- **Cuándo avisa:** el día anterior al turno, con un aviso por turno y un enlace a la ficha del paciente en ese programa. Si ese día la tarea no pudo correr, avisa el mismo día del turno, con el título "Hay un turno hoy".
- **Una sola vez por turno:** cada aviso tiene una clave con el turno y su fecha, así que no se repite. Si se cambia la fecha del turno, se avisa de nuevo. Los avisos de turnos se borran a los 30 días.
- **Qué turnos cuentan:**
  - **Próximo control de UPCM:** el que se cargó en un control, mientras el paciente no haya vuelto después. Si volvió, vale el de esa visita.
  - **Próximo turno de Salud Familiar:** el campo nuevo de cada atención, con la misma regla.
  - **Derivaciones:** las que todavía no tienen indicado si asistió.
- **No avisa de pacientes de baja.**
- **Quién ve cada aviso:** la sede del paciente y el administrador general.

### Próximo control sin cargar (UPCM)

- **A quién incluye:** a los pacientes activos cuya última atención es la 2ª o una posterior y no tiene el próximo control.
- **La 1ª no cuenta:** después de la 1ª el paciente vuelve cuando tiene los estudios hechos, sin fecha.
- **Un aviso por sede**, con hasta 10 nombres ("y N más") y un enlace a `/turnos`. Se reemplaza por uno nuevo, sin leer, solo si cambia la lista, y se borra cuando queda vacía.

### HbA1c vencidas

- **Un aviso por sede**, con los pacientes en estado "vencida" de la pantalla "HbA1c para repetir" y un enlace a `/hba1c`.
- **Se reemplaza y se borra** igual que el del próximo control.

### Importación con errores

- **Cuándo aparece:** al subir un archivo con filas observadas, un aviso para su sede con el enlace a revisarlo: "El archivo X tiene N filas con errores...".
- **Cuándo cambia o se borra:** se actualiza al corregir filas. Se borra al confirmar, al cancelar o cuando ya no quedan observadas.
- **Si el aviso falla:** la importación queda guardada igual, y el error solo se registra en el log.

### Cuenta bloqueada

- **Cuándo avisa:** cuando el 5º intento seguido con una contraseña incorrecta bloquea la cuenta 10 minutos, al iniciar sesión o al cambiar la contraseña.
- **Quién lo ve:** solo el administrador general, que es quien maneja los usuarios.
- **Una vez por bloqueo:** los intentos con la cuenta ya bloqueada no vuelven a avisar.

### Cuándo corren

- **Turnos, próximo control y HbA1c:** los revisa la tarea diaria (`TareasDiarias`) al minuto de arrancar la API y después una vez por día, junto con el borrado de la auditoría vencida y el aviso de un solo administrador.
- **Importaciones y bloqueos:** avisan en el momento.

### Próximo turno de Salud Familiar

- Es un campo de fecha nuevo y opcional en cada atención, con la clave `proximo`.
- No está en la planilla, así que el importador no lo toca. Sí sale en la hoja informativa de atenciones al exportar.
- Tiene que ser posterior a la fecha de la atención.
- La pantalla lo muestra sola, porque la ficha arma el formulario con las columnas que manda la API.

### `GET /api/turnos?dias=30`

- **Qué devuelve:**
  - `proximos`: los turnos de hoy a dentro de `dias` (de 0 a 90; 30 si no se indica);
  - `sinProximoControl`: la lista del aviso de UPCM.
- **Quién ve qué:** cada usuario ve solo sus sedes.
- **Auditoría:** queda como búsqueda ("Turnos"), con los pacientes que se vieron.

### Otros cambios

- **Lista de HbA1c pendientes:** pasó a `Data/PendientesHbA1c.cs` para que la usen la pantalla y el aviso. La respuesta de `GET /api/hba1c/pendientes` no cambia.
- **Clave de las notificaciones:** con la misma clave y el mismo tipo hay una sola. La base lo controla con un índice único.

## Archivos

- `database/scripts/015_ISSUNNE_Avisos.sql` (nuevo): `Clave` en `Notificaciones` y su índice único, y `ProximoTurno` en `AtencionesSF`
- `backend/ISSUNNE.Api/Data/Avisos.cs` (nuevo): los cinco avisos
- `backend/ISSUNNE.Api/Data/Turnos.cs` (nuevo): los próximos turnos y los pacientes sin próximo control
- `backend/ISSUNNE.Api/Data/PendientesHbA1c.cs` (nuevo): la lista de HbA1c pendientes, antes en el controlador
- `backend/ISSUNNE.Api/Controllers/TurnosController.cs` y `DTOs/TurnosDtos.cs` (nuevos): `GET /api/turnos`
- `backend/ISSUNNE.Api/Controllers/HbA1cController.cs`: usa la lista compartida
- `backend/ISSUNNE.Api/Controllers/ImportacionesController.cs`: el aviso al subir, corregir, confirmar y cancelar
- `backend/ISSUNNE.Api/Controllers/AuthController.cs`: el aviso de cuenta bloqueada
- `backend/ISSUNNE.Api/Data/TareasDiarias.cs` y `Program.cs`: la revisión diaria y el servicio
- `backend/ISSUNNE.Api/Models/Notificacion.cs`, `Models/SaludFamiliar.cs` y `Data/IssunneDbContext.cs`: los campos y los tipos nuevos
- `backend/ISSUNNE.Api/Planillas/Catalogo.cs` y `Planillas/Ficha.cs`: el próximo turno de Salud Familiar y su validación
- `backend/ISSUNNE.Api/Data/LectorAuditoria.cs`: el nombre del campo en la auditoría
- `backend/ISSUNNE.Api/ISSUNNE.Api.http`: el ejemplo nuevo

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 29 comprobaciones de la API contra SQL Server, con datos inventados en una base aparte:
  - **turnos en la API:**
    - orden y tipos de cada turno;
    - la derivación con su profesión;
    - el próximo control que ya no vale porque el paciente volvió;
    - un paciente de baja no aparece;
    - solo hoy, días inválidos, y cada sede ve los suyos;
    - queda en la auditoría;
  - **próximo turno de Salud Familiar:** se guarda, y se rechaza si es anterior a la atención;
  - **sin próximo control:** incluye la 2ª atención sin próximo control y deja afuera la 1ª, la que tiene próximo y la del paciente que volvió;
  - **cuenta bloqueada:** 4 intentos no avisan, el 5º bloquea y avisa, uno más ya no; el mensaje, y que la sede no lo ve;
  - **importación con errores:** al subir, al meter un error con una corrección, que Corrientes no lo ve y el general sí, que hay uno solo, y que se borra al cancelar;
  - **tarea diaria:**
    - los avisos de turnos con su texto, título y enlace, cada sede los suyos;
    - el de próximo control sin cargar y el de HbA1c vencidas, uno por sede, con hasta 10 nombres.
- [x] Segunda corrida de la tarea diaria, con la API arrancada de nuevo: no repite ningún aviso de turno, y los de cada sede quedan iguales (mismo número) porque la lista no cambió.
- [x] El script se ejecutó varias veces sobre la misma base sin errores.
- [x] Regresión de la API, sin fallas: HbA1c por paciente (32), meta de HbA1c (23), validaciones (25), auditoría (35), bajas (23), unión de fichas (31), gastos (43), Salud Familiar (47), importación (4), notificaciones (20) y aviso de un solo administrador (13).
  - En Salud Familiar se actualizó la lista de columnas, que ahora incluye el próximo turno.
  - En notificaciones, la prueba busca el aviso de la auditoría por su tipo, porque ahora hay otros avisos al mismo tiempo.

## Pendientes

- La rama de frontend:
  - la pantalla `/turnos`, a la que lleva el aviso del próximo control sin cargar;
  - en la ficha de UPCM, marcar la última atención si le falta el próximo control.
- Un turno que se carga para mañana después de la revisión del día se avisa recién en la revisión siguiente, el mismo día del turno.
- Antes de usarlo, hay que ejecutar `015_ISSUNNE_Avisos.sql` en la base.
