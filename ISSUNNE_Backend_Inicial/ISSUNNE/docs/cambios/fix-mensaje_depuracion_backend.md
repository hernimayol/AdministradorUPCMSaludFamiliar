# fix/mensaje_depuracion_backend

| | |
|---|---|
| **Rama** | `fix/mensaje_depuracion_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Corrección (fix) |
| **Módulo** | API: borrado diario de la auditoría (`ISSUNNE.Api`) |
| **Fecha** | 23/12/2026 |

## Resumen

Corrige la concordancia de los textos que arma la API cuando borra los registros vencidos de la auditoría y solo hay uno. No cambia la base de datos ni el contrato de la API.

## Cómo funciona

| Dónde | Antes | Ahora |
|---|---|---|
| Notificación, con un solo registro | "Se borraron 1 registro que pasaron el plazo en que se guardan: ..." | "Se borró 1 registro que pasó el plazo en que se guarda: ..." |
| Detalle en la auditoría | "1 anteriores al 23/12/2016" | "1 anterior al 23/12/2016" |
| Notificación, con un plazo de 1 año | "de más de 1 años" | "de más de 1 año" |

Con más de un registro, o con plazos de varios años, los textos siguen iguales. El título de la notificación no cambia: "Se borraron registros vencidos de la auditoría".

## Archivos

- `backend/ISSUNNE.Api/Data/DepuradorAuditoria.cs`

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] Con la depuración real en una base aparte, la primera a los 15 segundos:
  - con un solo registro vencido, el mensaje y el detalle van en singular;
  - con varios registros y un plazo puesto en 1 año solo para la prueba, el mensaje va en plural y dice "de más de 1 año". Al terminar, el plazo vuelve a 2 años.
- [x] Regresión: borrado y notificaciones (20) y auditoría (35), sin fallas.

## Pendientes

- Ninguno.
