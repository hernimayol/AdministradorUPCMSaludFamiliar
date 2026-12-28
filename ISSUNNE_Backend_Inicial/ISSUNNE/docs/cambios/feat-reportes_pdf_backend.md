# feat/reportes_pdf_backend

| | |
|---|---|
| **Rama** | `feat/reportes_pdf_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`backend/ISSUNNE.Api`): reporte de indicadores en PDF |
| **Fecha** | 28/12/2026 |

## Resumen

Agrega un reporte en PDF con los indicadores de la sede: los mismos datos que los gráficos, en tablas, para un período.
Es para imprimir o mandar por correo. Tiene solo cantidades, sin datos de pacientes.

No necesita scripts nuevos.

## Cómo funciona

### El pedido

`GET /api/reportes/indicadores`. Lo pueden pedir el administrador general y los de cada sede. Todos los datos son optativos:

| Dato | Qué es | Si no se indica |
|---|---|---|
| `sede` | `CORRIENTES` o `CHACO` | Todas las sedes del usuario, una sección para cada una |
| `programa` | `UPCM` o `SALUD_FAMILIAR` | Los dos |
| `desde` | El primer mes, como `2026-01` | Enero del año en curso |
| `hasta` | El último mes, incluido | El mes en curso |

**Validaciones:**
- Si un dato está mal, responde 400 con el error de cada uno.
- El período puede abarcar hasta 36 meses, y el último mes no puede ser anterior al primero.
- Una sede que no es del usuario responde 403.

El archivo se llama, por ejemplo, `ISSUNNE indicadores Corrientes 2026-01 a 2026-12.pdf`.

### El PDF

Hoja A4. Hay una sección por sede, y cada una empieza en una página nueva.

- **Encabezado de cada página:** "ISSUNNE · Indicadores", y a la derecha la sede, los programas y el período.
- **Pie de cada página:** "Generado por {nombre} ({correo}) el dd/mm/aaaa a las hh:mm" y "Página X de Y".
- **Contenido**, en este orden:
  1. **Resumen del período:** pacientes que ingresaron, bajas, atenciones, turnos cancelados con su porcentaje, derivaciones y gastos en pesos. Tiene una columna por programa y el total.
  2. **Atenciones por mes:** atendidas y canceladas. Aparecen todos los meses del período, también los que no tienen datos.
  3. **Motivos de los turnos cancelados:** según la clasificación del sistema, de los más a los menos frecuentes.
  4. **Ingresos y bajas por mes.**
  5. **Metas de UPCM**, solo si se incluye UPCM: cumplen, no cumplen, sin medición y el porcentaje que cumple entre los que tienen medición. Son los pacientes activos hoy, porque las metas no dependen del período.
  6. **Derivaciones a otros profesionales:** asistieron, faltaron, sin dato, total y el porcentaje de asistencia, por profesión.
  7. **Gastos en estudios y atenciones:** cantidad, cuántos no tienen importe y el importe en pesos, con el subtotal de cada programa y el total.
- **Notas:** cada tabla tiene una nota que explica cómo se cuenta. Si hay datos sin fecha, que no entran en ningún período, una nota al final dice cuántos.
- **Armado de las tablas:**
  - las tablas cortas no se parten entre páginas;
  - en las largas se repite el encabezado y el total no queda solo en la página siguiente.

### Cálculo y auditoría

- El cálculo de los indicadores se pasó de `IndicadoresController` a `Data/Indicadores.cs`, sin cambios. Lo usan los gráficos y el PDF, así que los dos muestran siempre lo mismo.
- Cada descarga queda en la auditoría como **EXPORTACION** de "Indicadores", con las sedes, los programas y el período.

### Biblioteca y fuentes

- **PDFsharp-MigraDoc 6.2.4.** Es la última versión con licencia MIT: desde la 6.5 es AGPL o comercial, y la AGPL obligaría a publicar toda la app con esa licencia. La versión quedó fija en el `.csproj`, para que no se actualice sola.
- **Fuentes:** se toman del sistema (`Reportes/FuentesPdf.cs`).
  - En Windows usa Arial.
  - En Linux usa Liberation Sans o DejaVu Sans, que hay que instalar con `fonts-liberation` o `fonts-dejavu`.
  - Si no encuentra ninguna, el error dice qué instalar.

## Archivos

- `backend/ISSUNNE.Api/Reportes/ReporteIndicadores.cs` (nuevo): el armado del PDF
- `backend/ISSUNNE.Api/Reportes/FuentesPdf.cs` (nuevo): las fuentes del sistema
- `backend/ISSUNNE.Api/Controllers/ReportesController.cs` (nuevo): el endpoint, sus validaciones y la auditoría
- `backend/ISSUNNE.Api/Data/Indicadores.cs` (nuevo) y `Controllers/IndicadoresController.cs`: el cálculo, compartido
- `backend/ISSUNNE.Api/ISSUNNE.Api.csproj`: la biblioteca PDFsharp-MigraDoc
- `backend/ISSUNNE.Api/ISSUNNE.Api.http` y `backend/ISSUNNE.Api/README.md`: el ejemplo, el endpoint y la sección de reportes

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 13 comprobaciones con la API y una base de prueba con datos inventados:
  - el PDF por defecto y el nombre del archivo;
  - las dos sedes del administrador general;
  - una sede con un solo programa y un solo mes;
  - Chaco con UPCM;
  - otra sede (403);
  - datos inválidos y meses al revés (400);
  - 36 meses aceptados y 37 rechazados;
  - sin sesión (401);
  - el registro en la auditoría;
  - que `/api/indicadores` sigue respondiendo igual.
- [x] Se revisaron los PDF a mano: tablas, totales, porcentajes, notas, encabezado, pie y saltos de página.
- [x] Regresión de los gráficos, metas y HbA1c (gs 43, hb 23, hp 32, v 25, ba 23, sa 47): todas pasan.

## Pendientes

- Frontend: botón para descargar el reporte desde Gráficos, con la sede, el programa y el período.
