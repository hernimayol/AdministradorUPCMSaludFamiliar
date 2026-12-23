# fix/consulta_graficos_backend

| | |
|---|---|
| **Rama** | `fix/consulta_graficos_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Corrección (fix) |
| **Módulo** | API de gráficos (`ISSUNNE.Api`, `GET /api/indicadores`) |
| **Fecha** | 23/12/2026 |

## Resumen

Los gráficos podían tardar entre 25 y 50 segundos en cargar cuando la PC donde corre SQL Server tenía poca memoria libre. La causa estaba en cómo la API leía las atenciones y los controles de UPCM. Ahora lee solo lo que usa y la respuesta es la misma. No cambia la base de datos ni el contrato de la API.

## Cómo funciona

**Problema:** para contar las visitas y evaluar las metas de UPCM, la API traía las filas completas de atenciones y controles, con todos sus textos largos, y SQL Server las ordenaba. Para ordenar, SQL Server reserva memoria según el ancho de las filas: pedía unos 11 MB por consulta aunque usaba 200 KB. Con poca memoria libre en la PC, la consulta esperaba hasta que se liberara. En las pruebas se vio la espera `RESOURCE_SEMAPHORE`, de unos 25 segundos por consulta.

**Corrección:** en `IndicadoresController` se traen tres listas planas y sin ordenar:

- los registros de UPCM, con los valores iniciales de las metas;
- las atenciones, con la fecha, el número, si se canceló y el motivo de la cancelación;
- los controles, con las mediciones de las metas.

La API las junta en memoria, ordenadas por id, como antes. Las visitas y las metas se calculan con el mismo código.

Las otras partes que leen las filas completas (la ficha, exportar, importar y unir fichas) las necesitan enteras y no cambian.

## Archivos

- `backend/ISSUNNE.Api/Controllers/IndicadoresController.cs`

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] Misma respuesta: con la misma base de pruebas, `GET /api/indicadores` de la versión de `main` y de esta rama da exactamente el mismo resultado. Se probó con el administrador general y con un administrador de cada sede.
- [x] Memoria: según el plan de SQL Server, la consulta de atenciones pasó de pedir 11.288 KB a 2.144 KB, la de controles de 11.688 KB a 2.144 KB y la de registros de 6.728 KB a 2.176 KB. Ya ninguna ordena filas de UPCM, y ahora piden lo mismo que el resto de las consultas de los gráficos.
- [x] Regresión de la API: bajas (23), gastos (43), Salud Familiar (47) y validaciones (25), sin fallas.
- [x] Recorrida en Edge de la ficha y los gráficos de Salud Familiar (14), sin fallas.

## Pendientes

- Ninguno. No hace falta una rama de frontend: la pantalla no cambia.
