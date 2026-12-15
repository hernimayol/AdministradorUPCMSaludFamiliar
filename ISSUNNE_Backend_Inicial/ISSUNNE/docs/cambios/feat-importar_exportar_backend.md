# feat/importar_exportar_backend

| | |
|---|---|
| **Rama** | `feat/importar_exportar_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`) y base de datos, importación y exportación |
| **Fecha** | 15/12/2026 |

## Resumen

La API importa las planillas Excel que se usan hoy, tal como están, y exporta los datos de una sede. También genera una planilla vacía con el mismo modelo, para que Chaco la complete o copie ahí lo que exporte de su sistema. Todavía no hay pantallas: van en la próxima rama de Frontend.

## Antes de usar esta versión

**Hay que ejecutar `database/scripts/005_ISSUNNE_Importacion.sql`**, después del 001 al 004. Se puede ejecutar más de una vez.

La API usa un paquete nuevo, ClosedXML (licencia MIT), para leer y escribir Excel. `dotnet restore` lo descarga solo.

## Cómo se importa

1. **Subir el archivo**, indicando la sede. El sistema lo revisa fila por fila y todavía no carga ningún paciente.
2. **Revisar.** Cada fila queda aceptada u observada, con el motivo. Se puede corregir un dato o excluir la fila.
3. **Confirmar.** Se cargan las filas aceptadas. Las observadas no se cargan. También se puede cancelar, y se borra la copia de los datos.

Se puede subir el mismo archivo más de una vez: no duplica nada. Si faltó una fila, se corrige en el Excel y se vuelve a subir.

### Qué archivos reconoce

Reconoce las hojas por sus encabezados, en cualquier orden y sin importar el nombre de la hoja:

| Hoja | Para qué se usa |
|---|---|
| Planilla mensual de UPCM (junio en adelante) | Pacientes y visitas |
| Registro de la planilla cardiometabólica | Datos iniciales de UPCM |
| Seguimiento de la planilla cardiometabólica | Controles |
| Registro de Salud Familiar | Pacientes y gastos en estudios |
| La planilla única que genera el sistema | Todo lo anterior |

Las demás hojas no se usan, y la respuesta dice cuáles fueron. **Abril queda afuera**, porque fue un mes de prueba y tiene otras columnas.

**Orden recomendado:** Salud Familiar, planilla mensual y cardiometabólica. Las dos primeras tienen DNI, y la última solo el ID.

### Cómo reconoce a cada persona

- Por el **DNI**. Si no está, por el **ID** de la planilla, que es propio de cada sede y programa.
- En los dos casos **el nombre tiene que coincidir**, sin importar el orden, los acentos ni un segundo nombre. Si no coincide, la fila queda observada: un número mal cargado no puede mezclar a dos personas.
- Un DNI de 7 u 8 números importado queda como validado.
- Si la persona ya está en la otra sede, se suma a esta con un aviso y conserva sus datos.
- **Nunca se pisa un dato ya cargado**: solo se completan los que faltan. Si el archivo trae otro valor, avisa.

### Qué se observa y qué se avisa

| Observa: no se carga hasta corregir | Avisa: se carga igual |
|---|---|
| DNI que no tiene 7 u 8 números | Persona sin DNI |
| DNI o ID repetido con otro nombre | Nombre completo separado en nombre y apellido |
| Fecha inválida o posterior a hoy | Estudio con texto en lugar de importe ("en proceso"): se guarda el texto y no suma gastos |
| Número fuera de rango o mal escrito | Factor de riesgo que no es Sí ni No: se guarda como detalle |
| Visita sin fecha o de un paciente que no existe | Actividad física escrita con palabras: va a las observaciones |

## A definir: la columna HbA1c

En la planilla cardiometabólica, la columna HbA1c tiene valores que parecen **glucemias en mg/dL** y no porcentajes de HbA1c. Cargados así, todos esos pacientes figurarían fuera de meta. Por eso esas filas quedan observadas hasta que alguien del equipo médico confirme qué dato es. Si son glucemias, se agrega una columna propia.

## Endpoints

| Método y ruta | Descripción |
|---|---|
| `POST /api/importaciones` | Sube y revisa un archivo (`archivo` y `sede`, como formulario). Hasta 10 MB |
| `GET /api/importaciones` | Últimas 50 importaciones de las sedes del usuario |
| `GET /api/importaciones/{id}` | Detalle, con todas las filas |
| `PUT /api/importaciones/{id}/filas/{filaId}` | Corrige o excluye una fila, y vuelve a revisar el archivo |
| `POST /api/importaciones/{id}/confirmar` | Carga las filas aceptadas |
| `POST /api/importaciones/{id}/cancelar` | Descarta la importación |
| `GET /api/planillas/vacia` | Planilla vacía, con instrucciones y listas desplegables |
| `GET /api/planillas/exportar?sede=` | Datos de una sede, en el mismo formato |

Cada administrador importa y exporta solo su sede. El administrador general, las dos, de a una por archivo.

La auditoría registra lo que se carga, quién ve una importación y quién exporta, con los pacientes incluidos.

## Archivos

- `database/scripts/005_ISSUNNE_Importacion.sql` (nuevo)

En `backend/ISSUNNE.Api/`:

- `Planillas/` (nuevo): `Catalogo.cs` y `Columnas.cs` (las columnas, en un solo lugar), `LectorPlanilla.cs`, `Valores.cs`, `Importador.cs` y `Exportador.cs`
- `Controllers/ImportacionesController.cs`, `Controllers/PlanillasController.cs` y `DTOs/ImportacionDtos.cs` (nuevos)
- `Models/Upcm.cs`, `Models/SaludFamiliar.cs` y `Models/Importacion.cs` (nuevos): registros, visitas, controles, gastos e importaciones
- `Data/IssunneDbContext.cs`, `Data/Auditor.cs`, `Models/PacientePrograma.cs`, `Program.cs` e `ISSUNNE.Api.csproj`
- `README.md` e `ISSUNNE.Api.http`: documentación

También se actualizaron el `README.md` general y `docs-planilla_unica.md`.

## Pruebas

- [x] `dotnet build` sin errores ni advertencias.
- [x] El script 005 dos veces seguidas.
- [x] 68 casos contra la API y SQL Server, con planillas inventadas y una base temporal ya borrada: permisos por sede, correcciones, dos confirmaciones a la vez, repetición del mismo archivo, y exportar y volver a importar.
- [x] Las planillas actuales pasadas por el importador en memoria, sin guardar nada: reconoce todas las columnas y no duplica al repetirlas.
- [x] La planilla vacía abre bien en Excel.

## Pendientes y avisos

- Las pantallas de importación y exportación.
- El IMC, las diferencias y el estado respecto de las metas todavía no están en la exportación: van con la rama de metas editables.
- Los gastos importados no tienen fecha, porque la planilla no la indica. Para los gráficos por mes hay que definir cuál usar.
- No cargar datos reales hasta tener el servidor definitivo, con HTTPS y copias de seguridad.
