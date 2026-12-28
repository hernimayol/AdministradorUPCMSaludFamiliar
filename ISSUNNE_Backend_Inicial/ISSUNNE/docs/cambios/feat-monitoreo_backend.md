# feat/monitoreo_backend

| | |
|---|---|
| **Rama** | `feat/monitoreo_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`backend/ISSUNNE.Api/`): monitoreo y registros |
| **Fecha** | 28/12/2026 |

## Resumen

Prepara la API para que se pueda vigilar en un servidor: si anda, si llega a la base, si las tareas diarias corren y qué pasó cuando algo falló. Funciona igual en la PC, en un servidor de la institución o en Azure; en Azure, además, envía todo a Application Insights.

También corrige un problema que ya existía: cuando se repetía un DNI, EF Core escribía en el registro el mensaje de SQL Server, que trae el DNI. Ya no pasa.

No cambia la base de datos ni el frontend.

## Cómo funciona

- **Una línea por pedido:** método, ruta, respuesta, cuánto tardó y qué usuario lo hizo (su número, no su nombre).
  - No guarda el cuerpo, los parámetros de búsqueda (pueden tener nombres o DNIs) ni los encabezados (tienen el token).
  - Los pedidos que tardan más de 3 segundos y los que terminan en error quedan como advertencia.
  - Los pedidos a `/api/health` no se ven, salvo que fallen: Azure lo consulta cada minuto.
- **Errores con código:** si algo falla sin que la API lo esperara, responde:

  ```json
  { "mensaje": "Ocurrió un error inesperado en el servidor. Si se repite, avisale a un administrador general con este código: 3F9A1C07.", "codigo": "3F9A1C07" }
  ```

  Con ese código se encuentra el error completo en el registro. Si quien pidió se fue antes de la respuesta (cerró la pestaña), no se cuenta como error.
- **Sin datos de pacientes en los errores:** los mensajes de SQL Server pueden traer valores de la fila (un DNI repetido, un texto que no entra). De esos errores se guarda solo el número de error de SQL Server y dónde pasó.
- **Inicio de sesión:** queda registrado cada inicio, cada contraseña incorrecta y cada intento con una cuenta bloqueada o desactivada, con el número de usuario. Cuando se bloquea una cuenta queda como advertencia. Si el email no está registrado, no se guarda el email (puede ser el de alguien que se equivocó al escribirlo).
- **Tareas diarias:** al terminar cada vuelta queda cuánto tardaron y cuáles fallaron.
- **Menos ruido:** EF Core ya no escribe cada consulta SQL en el registro.
- **`/api/health`:** además de decir que la API anda, comprueba:
  - **la base:** si no contesta en 5 segundos, responde 503 y `"estado": "ERROR"`. Así Azure sabe que tiene que reiniciarla o avisar;
  - **las tareas diarias:** si alguna falló o no corren hace más de 26 horas, queda `"CON PROBLEMAS"`, pero sigue respondiendo 200 porque la API funciona;
  - **la versión:** incluye el commit, para saber qué versión está corriendo.

  Nunca muestra el detalle de un error, porque no pide token.
- **Dónde quedan los registros:**
  - en la PC: en la consola, como hasta ahora;
  - en un servidor Windows: las advertencias y los errores van también al Visor de eventos, sin configurar nada;
  - en Azure: en Application Insights, solo si está configurada su cadena de conexión (`APPLICATIONINSIGHTS_CONNECTION_STRING`, que App Service crea al vincularlo). Guarda pedidos, errores, tiempos y registros; los valores de los parámetros de búsqueda los reemplaza por `Redacted`.

## Archivos

- `backend/ISSUNNE.Api/Monitoreo/`: nuevos
  - `RegistroPedidos.cs`: la línea por pedido;
  - `ManejadorErrores.cs`: los errores con código;
  - `Errores.cs`: los errores de SQL Server sin el mensaje;
  - `EstadoTareas.cs`: cómo terminaron las tareas diarias, y su comprobación;
  - `Salud.cs`: la respuesta de `/api/health`.
- `backend/ISSUNNE.Api/Program.cs`: suma todo lo anterior, y Application Insights si está configurado
- `backend/ISSUNNE.Api/Data/TareasDiarias.cs`: guarda cómo terminó cada vuelta
- `backend/ISSUNNE.Api/Controllers/AuthController.cs`: registra los inicios de sesión
- `backend/ISSUNNE.Api/Controllers/ImportacionesController.cs` y `UsuariosController.cs`: sus errores, sin datos de SQL Server
- `backend/ISSUNNE.Api/appsettings.json`: qué registra cada parte
- `backend/ISSUNNE.Api/ISSUNNE.Api.csproj`: paquetes nuevos
  - `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` (Microsoft, MIT): la comprobación de la base;
  - `Azure.Monitor.OpenTelemetry.AspNetCore` (Microsoft, MIT): el envío a Application Insights;
  - `System.Text.Json` y `System.Security.Cryptography.Pkcs` fijos en versiones corregidas. Las que traían Azure.Core y PDFsharp tenían avisos de seguridad; la de PDFsharp ya estaba antes de esta rama. Ahora `dotnet list package --vulnerable --include-transitive` no encuentra ninguno.
- `backend/ISSUNNE.Api/README.md`: sección "Monitoreo y registros"

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 16 comprobaciones con la API andando y una base de prueba con datos inventados:
  - `/api/health` con la base y las tareas diarias en OK, y la versión;
  - el registro de las tareas diarias;
  - los inicios de sesión, sin el email que no está registrado;
  - la línea de cada pedido con el usuario;
  - en el registro no aparecen los parámetros de búsqueda, el DNI repetido ni el token;
  - `/api/health` no aparece cuando anda;
  - no aparecen las consultas SQL.
- [x] 8 comprobaciones con la API apuntando a una base que no existe:
  - `/api/health` responde 503 sin mostrar el error;
  - las tareas diarias quedan "con problemas" y el registro dice cuáles fallaron;
  - un error responde 500 con el código, y el registro tiene el mismo código y el error de SQL Server sin su mensaje;
  - el pedido que falló queda como advertencia.
- [x] Las pruebas anteriores de la API siguen pasando: mensajes (20), sedes y administradores (47) y HbA1c por paciente (32).

## Pendientes

- Frontend: mostrar el mensaje con el código cuando la API responde 500. Hoy dice "No se pudo conectar con el servidor".
- Azure: crear App Service, Azure SQL y Application Insights, y configurar las alertas (API caída, errores, cuentas bloqueadas). Antes, la respuesta de la institución sobre los datos de salud en la nube.
- Tarea 1: HTTPS y copias de seguridad.
