# ISSUNNE - proyecto inicial

Primera etapa del sistema administrativo de ISSUNNE.

## Componentes
- `database/scripts/001_ISSUNNE_Initial.sql`: esquema inicial de SQL Server.
- `database/scripts/002_ISSUNNE_Identity.sql`: tablas de usuarios, roles y autenticación (ejecutar después del 001).
- `database/scripts/003_ISSUNNE_CambioPassword.sql`: cambio de contraseña obligatorio (ejecutar después del 002).
- `backend/ISSUNNE.Api/`: backend ASP.NET Core Web API con C# y Entity Framework Core.
- `frontend/`: aplicación web Angular.

## Estado de desarrollo
- [x] Esquema inicial SQL Server.
- [x] Backend inicial y conexión configurable a SQL Server.
- [x] Búsqueda de pacientes por DNI o nombre.
- [x] Alta de paciente y vinculación independiente a Salud Familiar y/o UPCM.
- [x] Autenticación (Identity + JWT) y autorización por roles y programa.
- [x] API: cambio obligatorio de la contraseña inicial o restablecida.
- [x] Auditoría automática de altas, modificaciones y bajas.
- [x] Registro de quién consulta cada paciente.
- [ ] Altas de atenciones y seguimientos por programa.
- [ ] Importador histórico Excel con previsualización.
- [x] Frontend Angular: inicio de sesión, menú por rol y acceso a pantallas.
- [x] Frontend Angular: búsqueda, detalle y alta de pacientes.
- [x] Frontend Angular: gestión de usuarios.
- [x] Frontend Angular: cambio y restablecimiento de contraseñas.
- [ ] Exportaciones e indicadores.

## Importante
No cargar datos clínicos reales ni publicar la API en una red hasta implementar autenticación, autorización, auditoría, copias de seguridad y revisar la configuración de seguridad.

Consultar `backend/ISSUNNE.Api/README.md` para ejecutar el backend y `frontend/README.md` para el frontend.
