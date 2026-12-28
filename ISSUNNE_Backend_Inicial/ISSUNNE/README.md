# ISSUNNE - proyecto inicial

Primera etapa del sistema administrativo de ISSUNNE.

## Componentes
- `database/scripts/001_ISSUNNE_Initial.sql`: esquema inicial de SQL Server.
- `database/scripts/002_ISSUNNE_Identity.sql`: tablas de usuarios, roles y autenticación (ejecutar después del 001).
- `database/scripts/003_ISSUNNE_CambioPassword.sql`: cambio de contraseña obligatorio (ejecutar después del 002).
- `database/scripts/004_ISSUNNE_Sedes.sql`: sedes Corrientes y Chaco (ejecutar después del 003).
- `database/scripts/005_ISSUNNE_Importacion.sql`: importación de planillas (ejecutar después del 004).
- `database/scripts/006_ISSUNNE_Ficha.sql`: ficha del paciente y turnos cancelados (ejecutar después del 005).
- `database/scripts/007_ISSUNNE_Metas.sql`: metas de UPCM (ejecutar después del 006).
- `database/scripts/008_ISSUNNE_Derivaciones.sql`: derivaciones (ejecutar después del 007).
- `database/scripts/009_ISSUNNE_Auditoria.sql`: sede y paciente de cada registro de auditoría (ejecutar después del 008).
- `database/scripts/010_ISSUNNE_Gastos.sql`: gastos de estudios y atenciones en los dos programas, con tipos por sede (ejecutar después del 009).
- `database/scripts/011_ISSUNNE_SaludFamiliar.sql`: atenciones y familiares afiliados en Salud Familiar (ejecutar después del 010).
- `database/scripts/012_ISSUNNE_MetaHbA1c.sql`: meta de HbA1c de UPCM, menor a 7 % (ejecutar después del 011).
- `database/scripts/013_ISSUNNE_Notificaciones.sql`: notificaciones, y cuántos años se guarda la auditoría (ejecutar después del 012).
- `database/scripts/014_ISSUNNE_HbA1cPorPaciente.sql`: meta de HbA1c propia de cada paciente de UPCM (ejecutar después del 013).
- `database/scripts/015_ISSUNNE_Avisos.sql`: avisos de turnos y otros en la campana, y próximo turno de Salud Familiar (ejecutar después del 014).
- `database/scripts/016_ISSUNNE_Mensajes.sql`: mensajes entre los administradores de cada sede y los generales (ejecutar después del 015).
- `backend/ISSUNNE.Api/`: backend ASP.NET Core Web API con C# y Entity Framework Core.
- `frontend/`: aplicación web Angular.

## Estado de desarrollo
- [x] Esquema inicial SQL Server.
- [x] Backend inicial y conexión configurable a SQL Server.
- [x] Búsqueda de pacientes por DNI o nombre.
- [x] Alta de paciente y vinculación independiente a Salud Familiar y/o UPCM.
- [x] Autenticación (Identity + JWT) y autorización por roles.
- [x] API: sedes Corrientes y Chaco. Cada administrador ve solo la suya, y el general ve las dos.
- [x] API: cambio obligatorio de la contraseña inicial o restablecida.
- [x] Auditoría automática de altas, modificaciones y bajas.
- [x] Registro de quién consulta cada paciente.
- [x] API: consulta de la auditoría, cada sede la suya.
- [x] Frontend Angular: pantalla de auditoría.
- [x] API: importación de planillas Excel con revisión previa, exportación y planilla vacía.
- [x] Frontend Angular: pantallas de importación y exportación.
- [x] API: ficha del paciente, con sus atenciones, mediciones y gastos, y carga a mano.
- [x] Frontend Angular: ficha del paciente, con sus atenciones, evolución y gastos.
- [x] Frontend Angular: inicio de sesión, menú por rol y acceso a pantallas.
- [x] Frontend Angular: búsqueda, detalle y alta de pacientes.
- [x] Frontend Angular: gestión de usuarios.
- [x] Frontend Angular: cambio y restablecimiento de contraseñas.
- [x] Frontend Angular: sedes Corrientes y Chaco.
- [x] API: indicadores de gastos, atenciones y turnos cancelados por mes.
- [x] Frontend Angular: gráficos de gastos, atenciones y turnos cancelados.
- [x] API: derivaciones, con la fecha del turno y si el paciente asistió.
- [x] Frontend Angular: derivaciones en la ficha.
- [x] API: metas editables por sede y cuántos pacientes las cumplen.
- [x] Frontend Angular: metas editables por sede, en la ficha y en los gráficos.
- [x] API: modificación de los datos personales del paciente.
- [x] Frontend Angular: modificación de los datos personales del paciente.
- [x] API: baja y reactivación de un paciente en un programa.
- [x] Frontend Angular: baja y reactivación desde la ficha.
- [x] API: unión de dos fichas de la misma persona.
- [x] Frontend Angular: unión de fichas.
- [x] API: ingresos, bajas y derivaciones por mes en los indicadores y en la exportación.
- [x] Frontend Angular: ingresos, bajas y derivaciones en los gráficos.
- [x] Frontend Angular: gráficos de un solo mes, a elección.
- [x] API: búsqueda de pacientes y derivaciones de los gráficos separadas por programa.
- [x] Frontend Angular: Pacientes y Gráficos separados en UPCM y Salud Familiar.
- [x] API: gastos de estudios y atenciones en los dos programas, con tipos por sede.
- [x] Frontend Angular: gastos en la ficha de los dos programas, tipos de gasto por sede y gastos en los gráficos.
- [x] API: atenciones, turnos cancelados y familiares afiliados en Salud Familiar.
- [x] Frontend Angular: atenciones y familiares afiliados en la ficha de Salud Familiar, y sus atenciones en los gráficos.
- [x] API: los gráficos ya no esperan cuando SQL Server tiene poca memoria.
- [x] API: meta de HbA1c de UPCM, menor a 7 %, editable por sede.
- [x] API: notificaciones, y borrado diario de la auditoría vencida (10 años los cambios, 2 los accesos).
- [x] Frontend Angular: botón de notificaciones, y los borrados de registros vencidos en la auditoría.
- [x] API: el aviso de registros vencidos borrados dice bien cuando es uno solo.
- [x] API: aviso cuando hay un solo administrador general activo.
- [x] API: meta de HbA1c propia de cada paciente, y cuándo toca repetir la HbA1c.
- [x] Frontend Angular: HbA1c en la ficha de UPCM, con la meta propia, y pantalla de HbA1c para repetir.
- [x] API: avisos de turnos del día siguiente, próximos controles sin cargar, HbA1c vencidas, importaciones con errores y cuentas bloqueadas.
- [x] Frontend Angular: pantalla de turnos, próximo turno en las atenciones y aviso cuando falta el próximo control.
- [x] API: reporte de indicadores de la sede en PDF.
- [x] Frontend Angular: botón para descargar el reporte en PDF desde Gráficos.
- [x] Frontend Angular: nuevo diseño de la lista de notificaciones, con un ícono por tipo de aviso.
- [x] API y frontend: mensajes entre los administradores de cada sede y los generales, y menú de la cuenta en la barra superior.
- [x] API: registros de cada pedido y de los errores (con un código para el usuario y sin datos de pacientes), estado de la base y de las tareas diarias en `/api/health`, y Application Insights para Azure.

## Importante
No cargar datos clínicos reales ni publicar la API en una red hasta implementar autenticación, autorización, auditoría, copias de seguridad y revisar la configuración de seguridad.

Consultar `backend/ISSUNNE.Api/README.md` para ejecutar el backend y `frontend/README.md` para el frontend.
