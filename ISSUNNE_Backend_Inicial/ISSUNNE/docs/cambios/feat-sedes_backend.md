# feat/sedes_backend

| | |
|---|---|
| **Rama** | `feat/sedes_backend` |
| **Rama destino** | `Backend`, después de `feat/auditoria_backend` y `feat/auditoria_consultas_backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`) y base de datos, permisos y pacientes |
| **Fecha** | 15/12/2026 |

## Resumen

El sistema lo usan los administradores de dos sedes, Corrientes y Chaco. Cada uno ve solo los pacientes de su sede, y un administrador general ve todo. Antes los permisos eran por programa.

## Antes de usar esta versión

**Hay que ejecutar `database/scripts/004_ISSUNNE_Sedes.sql`**, después del 001, 002 y 003. Si ya había pacientes cargados, quedan en Corrientes. Se puede ejecutar más de una vez.

## Perfiles

| Rol | Para quién | Qué puede hacer |
|---|---|---|
| `ADMINISTRADOR` | Administrador general | Ve las dos sedes y gestiona usuarios |
| `CORRIENTES` | Administrador de Corrientes | Ve y carga pacientes de Corrientes |
| `CHACO` | Administrador de Chaco | Ve y carga pacientes de Chaco |
| `CORRIENTES` + `CHACO` | Por ejemplo, el médico de cabecera o el Delegado Rectoral | Ve y carga pacientes de las dos sedes, sin gestionar usuarios |

Todos trabajan con los dos programas, Salud Familiar y UPCM.

Los roles por programa no se borraron: están comentados en `Auth/Roles.cs` y `PacientesController.cs`. Un usuario que solo tenga esos roles deja de ver pacientes hasta que se le asigne una sede.

## Pacientes en las dos sedes

Una persona es un solo paciente, con un vínculo por cada programa y sede donde se atiende.

- Cada sede ve solo sus vínculos. El administrador general ve todos.
- Los datos personales (nombre, DNI, teléfono) son compartidos.
- Al cargar un DNI validado que ya existe, la API responde **409** con `"codigo": "DNI_YA_REGISTRADO"`, sin mostrar datos de la persona. Si el usuario confirma, se repite el pedido con `"vincularExistente": true`: se agregan los programas que faltan en esa sede y se conservan los datos que ya tenía.
- Sirve también para sumar a un paciente de la misma sede al otro programa.

## Cambios en la API

- `POST /api/pacientes` recibe `sede` (`CORRIENTES` o `CHACO`) y `vincularExistente`. La sede se puede omitir si el usuario tiene una sola.
- En las respuestas, cada programa del paciente incluye `sede`.
- `ADMINISTRADOR` ahora puede usar los endpoints de pacientes.

## Archivos

- `database/scripts/004_ISSUNNE_Sedes.sql`: tabla `Sedes`, roles y sede en `PacientePrograma` (nuevo)

En `backend/ISSUNNE.Api/`:

- `Auth/Roles.cs`: roles por sede
- `Controllers/PacientesController.cs`: control por sede y vínculo de pacientes existentes
- `Models/Sede.cs` (nuevo), `Models/PacientePrograma.cs`, `DTOs/` y `Data/IssunneDbContext.cs`
- `README.md` e `ISSUNNE.Api.http`: documentación

También se actualizó el `README.md` general.

## Pruebas

- [x] `dotnet build` sin errores ni advertencias.
- [x] El script 004 dos veces seguidas, sobre una base que ya tenía un paciente.
- [x] 21 casos contra la API y SQL Server, con una base temporal ya borrada: qué ve y qué puede cargar cada perfil, un mismo paciente en las dos sedes, confirmaciones simultáneas y auditoría.

## Pendientes y avisos

- **El frontend todavía usa los roles anteriores.** Hasta adaptarlo, el menú Pacientes no aparece y no se pueden asignar sedes desde la pantalla de usuarios.
- Solo el administrador general gestiona usuarios.
- Quien conozca el DNI de una persona puede agregarla a su sede y ver sus datos personales. Es necesario para atenderla en las dos, y queda registrado en la auditoría.
