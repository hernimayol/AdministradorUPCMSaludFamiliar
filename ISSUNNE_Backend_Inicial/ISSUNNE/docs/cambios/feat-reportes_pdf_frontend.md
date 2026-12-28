# feat/reportes_pdf_frontend

| | |
|---|---|
| **Rama** | `feat/reportes_pdf_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`): Gráficos de UPCM y de Salud Familiar |
| **Fecha** | 28/12/2026 |

## Resumen

Agrega en Gráficos el botón **Descargar PDF**, que baja el reporte de indicadores hecho en `feat/reportes_pdf_backend` con los mismos filtros de la pantalla.

Necesita esa API. No tiene scripts nuevos.

## Cómo funciona

### El botón

Está junto a los filtros de Gráficos, en los dos programas. El PDF toma lo que está elegido en la pantalla:

- **Programa:** el de la pantalla, UPCM o Salud Familiar.
- **Sede:** la elegida; con "Las dos", una sección por sede. El administrador de una sede baja solo la suya.
- **Período:**
  - "Últimos 3, 6 o 12 meses", "Este año" y "Un mes": los mismos meses que muestran los gráficos.
  - "Todo": del primer mes con datos al actual, o al último con datos si hay turnos más adelante. La API acepta hasta 36 meses: si hay más, toma los últimos y lo avisa.

Debajo de los filtros, una línea dice qué va a tener el PDF. Por ejemplo: "El PDF tiene estos indicadores en tablas, de enero de 2026 a diciembre de 2026, de Chaco, sin datos de pacientes."

**Al descargar:**
- El botón dice "Preparando el PDF…" y no se puede volver a tocar hasta que termine.
- El archivo se guarda como `ISSUNNE indicadores UPCM Corrientes y Chaco 2026-01 a 2026-12.pdf`.
- Si la API responde con un error, se muestra su mensaje.

### Descarga de archivos compartida

La descarga pasó a `shared/descargas.ts` y la usan Gráficos y Planillas.

Cuando se pide un archivo, el error de la API también llega como archivo. Antes se mostraba un mensaje genérico; ahora se lee el JSON y aparece el mensaje de la API. Esto mejora también los errores al exportar una planilla.

## Archivos

- `frontend/src/app/shared/descargas.ts` (nuevo): descargar y guardar un archivo, con el mensaje de error de la API
- `frontend/src/app/features/graficos/graficos.ts` y `graficos.html`: el botón, el período del PDF y su texto
- `frontend/src/app/features/planillas/planillas.service.ts` y `planillas.ts`: usan la descarga compartida
- Pruebas: `features/graficos/graficos.spec.ts`

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 181 pruebas unitarias, todas pasan. Son 5 nuevas:
  - "Todo" con las dos sedes: los parámetros, el nombre del archivo y el botón mientras descarga;
  - la sede y el mes elegidos;
  - "Este año";
  - el límite de 36 meses;
  - el mensaje de error de la API.
- [x] 9 comprobaciones en Edge, con la API y una base de prueba con datos inventados:
  - el texto del PDF;
  - la descarga con "Todo" y con "Este año" de Chaco, con el archivo PDF y su nombre;
  - un mes de Salud Familiar como administrador de sede;
  - el registro en la auditoría;
  - sin desbordes a 360 px;
  - sin errores en la consola.

## Pendientes

- Tarea 7: monitoreo y registros de la API en el servidor.
