# feat/graficos_backend

| | |
|---|---|
| **Rama** | `feat/graficos_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`), indicadores |
| **Fecha** | 18/12/2026 |

## Resumen

La API calcula los datos para los gráficos: gastos en estudios de Salud Familiar, y atenciones y turnos cancelados de UPCM. Los gráficos van en la próxima rama de Frontend. No hay scripts nuevos para ejecutar.

## Endpoint

`GET /api/indicadores` devuelve cantidades ya sumadas por sede y mes. Cada administrador recibe solo lo de su sede, y el general las dos. No incluye nombres, DNI ni ningún dato que identifique a un paciente.

| Lista | Qué tiene |
|---|---|
| `gastos` | Pesos y cantidad, por estudio |
| `atenciones` | Atenciones y turnos cancelados |
| `cancelaciones` | Turnos cancelados por tipo de motivo, con los textos originales |

## Criterios

- **Gastos sin fecha:** los importados no la tienen, porque la planilla no la indica. Se ubican en el mes de registro del paciente y van marcados, para poder aclararlo en el gráfico. Si tampoco hay fecha de registro, quedan sin mes.
- **Gastos sin importe** ("en proceso"): se cuentan aparte y no suman pesos.
- **Atenciones:** son las que están cargadas en el sistema. No incluye las anteriores que figuran solo en el número de control de la planilla.
- **Motivos de cancelación:** son texto libre, así que se agrupan por palabras: falta de tiempo, salud, trabajo o estudio, viaje o traslado, clima, familia o tema personal, olvido o sin aviso, y suspendido por el centro. Lo que no se reconoce queda en "Otro motivo". Las palabras están en `Planillas/MotivoCancelacion.cs`, y se pueden sumar más.

## Archivos

En `backend/ISSUNNE.Api/`:

- `Controllers/IndicadoresController.cs`, `DTOs/IndicadoresDtos.cs` y `Planillas/MotivoCancelacion.cs` (nuevos)
- `Planillas/Ficha.cs`: el nombre de cada estudio
- `README.md` e `ISSUNNE.Api.http`: documentación

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 18 casos contra la API y SQL Server, con datos inventados y una base temporal ya borrada: permisos por sede, sumas por mes, gastos sin fecha y sin importe, y clasificación de motivos.

## Pendientes

- La pantalla con los gráficos.
- Metas editables y cuántos pacientes las cumplen.
