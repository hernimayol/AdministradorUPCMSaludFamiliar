# feat/graficos_bajas_derivaciones_frontend

| | |
|---|---|
| **Rama** | `feat/graficos_bajas_derivaciones_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), gráficos |
| **Fecha** | 22/12/2026 |

## Resumen

La pantalla de gráficos tiene dos secciones nuevas, entre los turnos y las metas. Necesita la API de `feat/graficos_bajas_derivaciones_backend`. No hay scripts para ejecutar.

## Cómo funciona

- **Ingresos y bajas:** el total del período, cuántos de cada programa, y un gráfico por mes de cada uno, separado por sede. Un paciente que está en los dos programas cuenta en cada uno. Si alguien fue reactivado, su baja no cuenta.
- **Derivaciones:** cuántos turnos hubo, el porcentaje de asistencia entre los que tienen el dato, y dos gráficos: por mes del turno y por profesión. Cada barra separa los que asistieron, los que faltaron y los que no tienen dato, con los mismos colores que las metas.
- Las dos secciones respetan los filtros de período y de sede. Lo que no tiene fecha no entra en los gráficos por mes, y se avisa cuánto es.

## Archivos

En `frontend/src/app/features/graficos/`:

- `graficos.ts` y `.html`: las secciones nuevas
- `graficos.models.ts`: los datos nuevos de la API
- `graficos.spec.ts`: una prueba nueva y los datos de ejemplo

También se actualizó el `README.md` general.

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 120 pruebas automáticas, 1 de ellas nueva.
- [x] Recorrido en Edge con la API real y datos inventados en una base aparte: las dos secciones, el filtro de período, el detalle al pasar el mouse y el filtro de sede del administrador general.
- [x] Vista en celular (360 px) sin desbordes.
