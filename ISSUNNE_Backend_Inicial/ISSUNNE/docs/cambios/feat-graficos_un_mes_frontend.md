# feat/graficos_un_mes_frontend

| | |
|---|---|
| **Rama** | `feat/graficos_un_mes_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), gráficos |
| **Fecha** | 22/12/2026 |

## Resumen

En los gráficos, el período tiene una opción nueva: **Un mes**. Al elegirla aparece la lista **Mes**, que empieza en el mes actual y llega hasta el primero que tiene datos. Todos los totales y gráficos pasan a ser de ese mes.

No cambia la API: ya envía todo sumado por mes, y la pantalla elige cuál mostrar. No hay scripts para ejecutar.

## Cómo funciona

- Gastos, atenciones, turnos cancelados, ingresos, bajas y derivaciones muestran solo el mes elegido. También respeta el filtro de sede.
- Lo que no tiene fecha no entra, igual que con los otros períodos.
- Las metas no cambian, porque usan la última medición de cada paciente.

## Archivos

En `frontend/src/app/features/graficos/`:

- `graficos.ts` y `.html`: la opción y la lista de meses
- `graficos.spec.ts`: una prueba nueva

También se actualizó el `README.md` general.

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 121 pruebas automáticas, 1 de ellas nueva.
- [x] Recorrido en Edge con la API real y datos inventados en una base aparte: lista de meses, meses con y sin datos, y vuelta a otro período.
- [x] Vista en celular (360 px) sin desbordes.
