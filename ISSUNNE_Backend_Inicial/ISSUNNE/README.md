# ISSUNNE - proyecto inicial

Primera etapa del sistema administrativo de ISSUNNE.

## Componentes
- `database/scripts/001_ISSUNNE_Initial.sql`: esquema inicial de SQL Server.
- `backend/ISSUNNE.Api/`: backend ASP.NET Core Web API con C# y Entity Framework Core.

## Estado de desarrollo
- [x] Esquema inicial SQL Server.
- [x] Backend inicial y conexión configurable a SQL Server.
- [x] Búsqueda de pacientes por DNI o nombre.
- [x] Alta de paciente y vinculación independiente a Salud Familiar y/o UPCM.
- [ ] Autenticación y autorización.
- [ ] Auditoría automática.
- [ ] Altas de atenciones y seguimientos por programa.
- [ ] Importador histórico Excel con previsualización.
- [ ] Frontend Angular.
- [ ] Exportaciones e indicadores.

## Importante
No cargar datos clínicos reales ni publicar la API en una red hasta implementar autenticación, autorización, auditoría, copias de seguridad y revisar la configuración de seguridad.

Consultar `backend/ISSUNNE.Api/README.md` para ejecutar el backend.
