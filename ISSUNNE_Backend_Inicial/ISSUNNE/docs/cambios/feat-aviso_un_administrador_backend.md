# feat/aviso_un_administrador_backend

| | |
|---|---|
| **Rama** | `feat/aviso_un_administrador_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API: usuarios y notificaciones (`ISSUNNE.Api`) |
| **Fecha** | 23/12/2026 |

## Resumen

Si hay un solo administrador general activo, la API avisa con una notificación: si se olvida la contraseña o se bloquea su cuenta, nadie más la puede restablecer. No cambia la base de datos ni el contrato de la API. Tampoco hace falta una rama de frontend: el botón de notificaciones muestra el aviso.

## Cómo funciona

- **Cuándo revisa:** al poco de arrancar la API, después una vez por día y cada vez que se crea un usuario o se cambian sus perfiles o su estado.
- **Si hay un solo administrador general activo:** crea la notificación "Hay un solo administrador general", que solo ven los administradores generales. El mensaje explica el riesgo y el enlace lleva a Usuarios.
  - No la repite mientras tenga menos de 30 días.
  - Si la situación sigue, a los 30 días la reemplaza por una nueva, otra vez sin leer.
- **Si hay dos o más:** borra el aviso, porque ya no es cierto, junto con sus lecturas. Si después vuelve a quedar uno solo, por ejemplo porque se desactivó al otro o se le quitó el perfil, el aviso aparece de nuevo enseguida.
- **Usuarios desactivados:** no cuentan como administradores.
- **Si falla la revisión:** el cambio del usuario ya quedó guardado. El error se anota en el log y la revisión se hace de nuevo al día siguiente.
- **Tareas diarias:** el borrado de la auditoría vencida y esta revisión ahora corren juntos en `TareasDiarias`. Si falla uno, el otro se hace igual. La espera inicial se configura con `TareasDiarias:EsperaInicialSegundos`, que reemplaza a `Auditoria:EsperaInicialSegundos`.

## Archivos

- `backend/ISSUNNE.Api/Data/AvisoAdministradores.cs` (nuevo): la revisión y el aviso
- `backend/ISSUNNE.Api/Data/TareasDiarias.cs` (nuevo): las tareas de cada día, que antes estaban en `DepuradorAuditoria.cs`
- `backend/ISSUNNE.Api/Data/DepuradorAuditoria.cs`: sin la tarea diaria
- `backend/ISSUNNE.Api/Controllers/UsuariosController.cs`: revisa después de cada cambio
- `backend/ISSUNNE.Api/Models/Notificacion.cs`, `Models/RetencionAuditoria.cs`, `Program.cs`

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 13 comprobaciones contra SQL Server, en una base aparte con un solo administrador y la primera revisión a los 15 segundos:
  - avisa al arrancar, con el texto y el enlace esperados, y una sede no lo ve;
  - al crear un segundo administrador se borra el aviso, con sus lecturas;
  - desactivar al segundo lo vuelve a crear, reactivarlo lo borra y quitarle el perfil lo vuelve a crear;
  - otros cambios no lo repiten ni lo marcan sin leer;
  - con 31 días se repite sin leer, y con 29 días no;
  - no se audita.
- [x] Regresión: borrado de la auditoría vencida (20 y 3), validaciones (25), auditoría (35), bajas (23), unión de fichas (31), gastos (43), Salud Familiar (47) y meta de HbA1c (23), sin fallas.

## Pendientes

- Ninguno.
