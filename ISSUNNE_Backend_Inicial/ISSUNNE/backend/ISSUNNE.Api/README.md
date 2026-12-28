# ISSUNNE.Api

Backend inicial ASP.NET Core Web API para .NET 9 (C# 13) y SQL Server.

## Requisitos
- .NET 9 SDK
- SQL Server iniciado y base `ISSUNNE` creada ejecutando `database/scripts/001_ISSUNNE_Initial.sql`
- Tablas de autenticación creadas ejecutando `database/scripts/002_ISSUNNE_Identity.sql` (después del 001)
- Columna para el cambio de contraseña obligatorio, ejecutando `database/scripts/003_ISSUNNE_CambioPassword.sql` (después del 002)
- Sedes Corrientes y Chaco, ejecutando `database/scripts/004_ISSUNNE_Sedes.sql` (después del 003)
- Importación de planillas, ejecutando `database/scripts/005_ISSUNNE_Importacion.sql` (después del 004)
- Ficha del paciente, ejecutando `database/scripts/006_ISSUNNE_Ficha.sql` (después del 005)
- Metas de UPCM, ejecutando `database/scripts/007_ISSUNNE_Metas.sql` (después del 006)
- Derivaciones, ejecutando `database/scripts/008_ISSUNNE_Derivaciones.sql` (después del 007)
- Consulta de la auditoría, ejecutando `database/scripts/009_ISSUNNE_Auditoria.sql` (después del 008)

## Configurar conexión
Editar `appsettings.json` y adaptar `Server=` a la instancia local. Ejemplos frecuentes:
- `localhost` (instancia predeterminada)
- `localhost\\SQLEXPRESS` (SQL Server Express)
- `NOMBREPC\\SQLEXPRESS`

Para autenticación SQL, reemplazar `Trusted_Connection=True` por `User Id=...;Password=...`. No guardar credenciales reales en archivos que se compartan.

## Configurar autenticación (una sola vez por PC)
La clave de firma de los tokens y el primer administrador **no van en `appsettings.json`**: se guardan con
user-secrets, que quedan en tu usuario de Windows y nunca se suben al repositorio. Desde esta carpeta:

```powershell
# Clave para firmar los tokens JWT (mínimo 32 caracteres, aleatoria)
dotnet user-secrets set "Jwt:Key" "<pegar una clave aleatoria de 64 caracteres>"

# Primer administrador: la API lo crea al iniciar si todavía no existe ninguno
dotnet user-secrets set "AdminInicial:Email" "admin@issunne.local"
dotnet user-secrets set "AdminInicial:Nombre" "Administrador"
dotnet user-secrets set "AdminInicial:Password" "<contraseña segura>"
```

Para generar una clave aleatoria en Git Bash: `openssl rand -base64 48`.

Una vez creado el administrador se puede borrar la contraseña inicial con
`dotnet user-secrets remove "AdminInicial:Password"`. En un servidor, usar variables de entorno
(`Jwt__Key`, `AdminInicial__Email`, etc.) en lugar de user-secrets.

Reglas de contraseña: mínimo 10 caracteres, con mayúscula, minúscula, número y símbolo.
Tras 5 intentos fallidos la cuenta se bloquea 10 minutos.

La contraseña inicial y la restablecida por un administrador son provisorias: hasta que el usuario la cambie con
`PUT /api/auth/password`, los demás endpoints responden 403 con `"codigo": "DEBE_CAMBIAR_PASSWORD"`.
Vale también para el administrador inicial.

## Ejecutar
Desde esta carpeta:

```powershell
dotnet restore
dotnet run
```

El puerto (5080) y el entorno Development están en `Properties/launchSettings.json`.

Abrir `http://localhost:5080/swagger` en entorno Development. Estado: `http://localhost:5080/api/health`.

En Swagger: ejecutar `POST /api/auth/login`, copiar el `token` de la respuesta, tocar **Authorize** y pegarlo.
La primera vez hay que cambiar la contraseña con `PUT /api/auth/password` y pegar el token nuevo que devuelve.

## Roles

| Rol | Acceso |
|---|---|
| `ADMINISTRADOR` | Administrador general: gestiona usuarios (`/api/usuarios`) y ve los pacientes de las dos sedes. |
| `CORRIENTES` | Administrador de la sede Corrientes: pacientes de esa sede. |
| `CHACO` | Administrador de la sede Chaco: pacientes de esa sede. |

Todos trabajan con los dos programas (Salud Familiar y UPCM). Para que alguien vea las dos sedes sin gestionar
usuarios, se le dan los roles `CORRIENTES` y `CHACO`.

Una persona puede atenderse en las dos sedes: es un solo paciente, con un vínculo por programa y sede. Cada sede ve
solo sus vínculos. Los datos personales (nombre, DNI, teléfono) son compartidos.

Los roles por programa (`SALUD_FAMILIAR` y `UPCM`) están comentados en `Auth/Roles.cs`: hoy no se usan.

## Endpoints

Todos requieren el encabezado `Authorization: Bearer <token>`, salvo login y health.

| Método y ruta | Rol | Descripción |
|---|---|---|
| `POST /api/auth/login` | — | Devuelve el token (válido 60 minutos) y los datos del usuario |
| `GET /api/auth/yo` | cualquiera | Datos del usuario que inició sesión |
| `PUT /api/auth/password` | cualquiera | Cambia la propia contraseña, indicando la actual. Devuelve un token nuevo |
| `GET /api/usuarios` | ADMINISTRADOR | Lista de usuarios |
| `POST /api/usuarios` | ADMINISTRADOR | Alta de usuario con sus roles |
| `PUT /api/usuarios/{id}/roles` | ADMINISTRADOR | Reemplaza los roles del usuario |
| `PUT /api/usuarios/{id}/estado` | ADMINISTRADOR | Activa o desactiva un usuario |
| `PUT /api/usuarios/{id}/password` | ADMINISTRADOR | Restablece la contraseña de otro usuario y desbloquea su cuenta |
| `GET /api/pacientes?dni=...` / `?nombre=...` | cualquiera | Búsqueda, en las sedes del usuario. Con `&programa=UPCM` o `SALUD_FAMILIAR`, solo los de ese programa |
| `GET /api/pacientes/{id}` | cualquiera | Detalle |
| `POST /api/pacientes` | cualquiera | Alta, solo en las sedes del usuario |
| `PUT /api/pacientes/{id}` | cualquiera | Corrige los datos personales, en las sedes del usuario |
| `GET /api/pacientes/{id}/unir/{otraId}` | cualquiera | Qué pasaría al unir dos fichas de la misma persona |
| `POST /api/pacientes/{id}/unir/{otraId}` | cualquiera | Las une: queda la primera y la otra se borra. No se puede deshacer |
| `POST /api/importaciones` | cualquiera | Sube y revisa un Excel. Todavía no carga pacientes |
| `GET /api/importaciones` / `/{id}` | cualquiera | Lista y detalle, en las sedes del usuario |
| `PUT /api/importaciones/{id}/filas/{filaId}` | cualquiera | Corrige o excluye una fila |
| `POST /api/importaciones/{id}/confirmar` / `/cancelar` | cualquiera | Carga las filas aceptadas, o descarta todo |
| `GET /api/planillas/vacia` | cualquiera | Planilla vacía para completar |
| `GET /api/planillas/exportar?sede=` | cualquiera | Datos de una sede en el mismo formato |
| `GET /api/planillas/columnas` | cualquiera | Qué datos tiene la ficha, para armar los formularios |
| `GET /api/pacientes/{id}/ficha` | cualquiera | Ficha completa, en las sedes del usuario |
| `PUT /api/pacientes/{id}/ficha/{vinculoId}/registro` | cualquiera | Datos de ingreso al programa |
| `POST`, `PUT`, `DELETE .../ficha/{vinculoId}/atenciones` | cualquiera | Atenciones y turnos cancelados, en los dos programas |
| `PUT .../ficha/{vinculoId}/familiares` | cualquiera | Familiares que también son afiliados de ISSUNNE, en Salud Familiar |
| `POST`, `PUT`, `DELETE .../ficha/{vinculoId}/gastos` | cualquiera | Gastos de estudios y atenciones, en los dos programas |
| `POST`, `PUT`, `DELETE .../ficha/{vinculoId}/derivaciones` | cualquiera | Derivaciones, en los dos programas |
| `PUT`, `DELETE .../ficha/{vinculoId}/baja` | cualquiera | Da de baja al paciente en un programa, o lo reactiva. No borra sus datos |
| `GET /api/indicadores` | cualquiera | Gastos, atenciones, turnos cancelados, ingresos, bajas y derivaciones por mes y programa, y pacientes que cumplen cada meta, en las sedes del usuario |
| `GET /api/reportes/indicadores` | cualquiera | Los mismos indicadores en PDF, de una sede o de las del usuario, un programa o los dos, y un período de hasta 36 meses (`desde` y `hasta` como `2026-01`) |
| `GET /api/metas` | cualquiera | Metas de UPCM, en las sedes del usuario |
| `PUT /api/metas/{sede}` | cualquiera | Cambia una o más metas de una sede del usuario |
| `GET /api/tipos-gasto` | cualquiera | Estudios y atenciones que se pueden elegir al cargar un gasto, en las sedes del usuario |
| `POST /api/tipos-gasto` | cualquiera | Agrega uno a una sede y un programa del usuario |
| `PUT /api/tipos-gasto/{sede}/{programa}/{codigo}` | cualquiera | Le cambia el nombre, o lo deja de usar y lo vuelve a usar |
| `GET /api/auditoria` | cualquiera | Quién cambió o vio qué, en las sedes del usuario. Filtros: `desde`, `hasta`, `usuarioId`, `accion`, `pacienteId`, `antesDe` |
| `GET /api/auditoria/usuarios` | cualquiera | Usuarios que figuran en esos registros |
| `GET /api/mensajes` | cualquiera | Conversaciones de las sedes del usuario con los administradores generales: el último mensaje y cuántos no leyó |
| `GET /api/mensajes/{sede}` | cualquiera | Los últimos 50 mensajes de una conversación, del más viejo al más nuevo; `antesDe` trae los anteriores. Sin `antesDe`, la da por leída |
| `POST /api/mensajes/{sede}` | cualquiera | Escribe un mensaje (`texto`, hasta 2000 caracteres) |
| `GET /api/health` | — | Estado de la API, de la conexión a la base y de las tareas diarias (ver Monitoreo) |

Al desactivar un usuario, cambiar sus roles o cambiar su contraseña, sus tokens vigentes dejan de funcionar en el acto y debe volver a iniciar sesión.

## Auditoría

Cada alta, modificación o baja queda registrada en la tabla `Auditoria`: qué usuario la hizo, cuándo (hora UTC) y
qué valores cambiaron. Se guarda sola, en la misma transacción que el cambio, para todas las tablas
(menos las filas de una importación, que son una copia para revisar).

- Para modificar datos usar siempre `SaveChangesAsync`. `ExecuteUpdate`, `ExecuteDelete` y el SQL directo no quedan registrados.
- De las contraseñas se registra que cambiaron, nunca el valor.
- También se registra quién **consulta** pacientes: `CONSULTA` al abrir una ficha y `BUSQUEDA` al buscar, con lo que
  se buscó y los pacientes que aparecieron. Los endpoints nuevos que muestren pacientes tienen que llamar a
  `RegistrarConsultaAsync`: a diferencia de los cambios, las consultas no se registran solas.
- Cada registro guarda la sede y el paciente. `GET /api/auditoria` muestra a cada sede solo lo suyo. Los cambios de
  usuarios los ve solo el administrador general.
- Los datos personales son compartidos: su registro lleva la sede de quien los vio o los cambió. Si lo hizo alguien
  que trabaja en las dos, lo ven las sedes en las que se atiende el paciente.

También se puede consultar la tabla. Por ejemplo, para ver lo último que pasó:

```sql
SELECT TOP 50 a.Fecha, u.Nombre AS Usuario, a.Accion, a.Entidad, a.EntidadId, a.Detalle
FROM dbo.Auditoria a LEFT JOIN dbo.Usuarios u ON u.UsuarioId = a.UsuarioId
ORDER BY a.AuditoriaId DESC;
```

Y para ver quién vio a un paciente, en su ficha o en una búsqueda:

```sql
DECLARE @PacienteId BIGINT = 1;
SELECT a.Fecha, u.Nombre AS Usuario, a.Accion
FROM dbo.Auditoria a LEFT JOIN dbo.Usuarios u ON u.UsuarioId = a.UsuarioId
WHERE a.Entidad = 'Pacientes'
  AND ((a.Accion = 'CONSULTA' AND a.EntidadId = CONVERT(NVARCHAR(80), @PacienteId))
    OR (a.Accion = 'BUSQUEDA' AND EXISTS (
        SELECT 1 FROM OPENJSON(a.Detalle, '$.pacientes') p WHERE p.value = CONVERT(NVARCHAR(80), @PacienteId))))
ORDER BY a.AuditoriaId DESC;
```

## Alta de pacientes

El endpoint de alta crea la persona y sus vínculos a programas dentro de la misma operación. Si el DNI se marca como validado, se controla su unicidad. Si no está validado, se permite conservarlo para revisión; no se debe interpretar como identidad confirmada.

Con más de una sede hay que indicar `sede` (`CORRIENTES` o `CHACO`). Si el DNI validado ya está registrado, la API
responde 409 con `"codigo": "DNI_YA_REGISTRADO"`. Para agregar a esa persona los programas que le faltan en la sede,
repetir el pedido con `"vincularExistente": true`: se conservan los datos que ya tenía, no los del pedido.

`PUT /api/pacientes/{id}` reemplaza los datos personales con las mismas validaciones: lo que se envía vacío se borra. Si la
persona se atiende en las dos sedes, el cambio lo ven las dos.

## Importar y exportar

Las columnas están definidas en un solo lugar, `Planillas/Catalogo.cs`: con esa lista se leen los archivos, se exporta y
se genera la planilla vacía. Para agregar una columna se suma ahí, y antes en la base y en el modelo si es un dato nuevo.

La revisión y la confirmación usan el mismo código (`Planillas/Importador.cs`): la primera descarta el resultado y la
segunda lo guarda. Las reglas están explicadas en `docs/cambios/feat-importar_exportar_backend.md`.

## Ficha del paciente

Usa las mismas columnas que las planillas. Los datos se envían como texto, igual que en la importación:
`{ "valores": { "peso": "82,5", "hta": "Sí" } }`. Lo que no se envía queda igual y lo vacío se borra. Si hay errores,
la API responde 400 con `errores`, uno por dato. Las reglas están en `docs/cambios/feat-ficha_paciente_backend.md`.

## Metas

Cada sede tiene las suyas, en la tabla `MetasUPCM`. Qué mide cada una está en `Planillas/Metas.cs`: para agregar una se suma ahí y
en un script. Se comparan con la última medición de cada paciente en el momento de consultar, así que un cambio de meta
se ve enseguida en todas las fichas. Las reglas están en `docs/cambios/feat-metas_backend.md`.

## Gastos

Cada programa mide sus propios gastos: estudios (laboratorio, electrocardiograma...) y atenciones con un profesional
(cardiología, nutrición...). Cada sede tiene su lista para cada programa, en la tabla `TiposGasto`, y la puede ampliar.
Un tipo no se borra: se deja de usar, y los gastos ya cargados lo conservan. Las reglas están en
`docs/cambios/feat-gastos_por_programa_backend.md`.

## Reportes en PDF

`GET /api/reportes/indicadores` arma el PDF con `Reportes/ReporteIndicadores.cs`: una sección por sede con el resumen del
período, las atenciones, los ingresos y las bajas de cada mes, los motivos de cancelación, las metas de UPCM, las
derivaciones y los gastos. Tiene solo cantidades, sin datos de pacientes. Cada descarga queda en la auditoría como una
exportación de "Indicadores".

- **Biblioteca:** PDFsharp-MigraDoc, fija en la versión 6.2.4, que es la última con licencia MIT. Desde la 6.5 es AGPL o
  comercial: no actualizarla sin revisar la licencia.
- **Fuentes:** se toman del sistema (`Reportes/FuentesPdf.cs`). En Windows usa Arial. En un servidor Linux hay que instalar
  `fonts-liberation` (o `fonts-dejavu`); si no hay ninguna, el reporte responde con un error que lo dice.

## Monitoreo y registros

La carpeta `Monitoreo/` tiene lo que permite saber si la API anda y qué pasó cuando algo falló.

- **Una línea por pedido** (`RegistroPedidos`): método, ruta, respuesta, cuánto tardó y el `UsuarioId`. No guarda el
  cuerpo, los parámetros de búsqueda ni los encabezados. Los pedidos de más de 3 segundos y las respuestas 5xx quedan
  como advertencia; `/api/health`, solo en el nivel Debug.
- **Errores con código** (`ManejadorErrores`): un error que ningún controlador manejó responde 500 con
  `{ mensaje, codigo }`. El código son 8 caracteres; en el registro aparece como `Error inesperado <código>` y en
  Application Insights es el principio del identificador de la operación.
- **Sin datos de pacientes en los errores** (`Errores.ParaRegistrar`): de los errores de SQL Server se guarda solo el
  número de error y la pila, porque el mensaje puede traer valores de la fila (por ejemplo, un DNI repetido). Por lo
  mismo, en `appsettings.json` están apagados los registros de errores de EF Core al guardar y al consultar, y el del
  middleware de errores de ASP.NET Core: esos errores los registra `ManejadorErrores`.
- **Inicio de sesión:** queda registrado cada inicio de sesión, contraseña incorrecta, cuenta bloqueada o desactivada,
  con el `UsuarioId`. De un email que no está registrado no se guarda el email.
- **Tareas diarias:** al terminar cada vuelta queda cuánto tardó y cuáles fallaron.
- **Comandos SQL:** EF Core ya no escribe cada consulta en el registro (`Microsoft.EntityFrameworkCore`: `Warning`).

### `/api/health`

No pide token. Responde 200 si llega a la base, y 503 si no llega en 5 segundos:

```json
{
  "estado": "OK",
  "aplicacion": "ISSUNNE API",
  "version": "1.0.0+<commit>",
  "comprobaciones": {
    "base": { "estado": "OK", "detalle": null },
    "tareasDiarias": { "estado": "OK", "detalle": "Última vez: 2026-12-28T03:00:00Z." }
  }
}
```

Si las tareas diarias fallaron o no corren hace más de 26 horas, `tareasDiarias` y `estado` pasan a `CON PROBLEMAS`,
pero la respuesta sigue siendo 200: la API funciona. Nunca muestra el detalle de un error.

### Dónde quedan los registros

- **En la PC:** en la consola de `dotnet run`.
- **En un servidor Windows (IIS o servicio):** las advertencias y los errores van además al Visor de eventos
  (Registro de Windows > Aplicación), sin configurar nada.
- **En Azure:** con Application Insights. La API lo usa solo si existe el valor `APPLICATIONINSIGHTS_CONNECTION_STRING`
  (en App Service se crea al vincular Application Insights, en Configuración). Ahí quedan los pedidos, los errores,
  los tiempos y los registros. Los parámetros de búsqueda de los pedidos se guardan con el valor reemplazado por
  `Redacted`: no activar `OTEL_DOTNET_EXPERIMENTAL_ASPNETCORE_DISABLE_URL_QUERY_REDACTION`. No guardar la cadena de
  conexión en `appsettings.json`.

### Dependencias

`System.Text.Json` y `System.Security.Cryptography.Pkcs` están fijas en versiones corregidas porque las que traen
Azure.Core y PDFsharp tienen avisos de seguridad. Para revisar de nuevo:

```powershell
dotnet list package --vulnerable --include-transitive
```

## Mensajes

Cada sede tiene una conversación con los administradores generales. El administrador de una sede solo ve la suya; el
general ve las de todas. Los mensajes no se pueden modificar ni borrar, y no van a la auditoría automática. Lo que cada
usuario leyó se guarda como el último mensaje visto de cada conversación (`MensajesLeidos`).

No exponer la API en redes ni cargar datos reales hasta tener HTTPS y copias de seguridad.
