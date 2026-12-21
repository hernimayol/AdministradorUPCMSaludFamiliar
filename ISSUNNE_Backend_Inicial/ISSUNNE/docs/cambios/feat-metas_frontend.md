# feat/metas_frontend

| | |
|---|---|
| **Rama** | `feat/metas_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), metas de UPCM |
| **Fecha** | 21/12/2026 |

## Resumen

Cada sede puede cambiar sus metas de UPCM desde el sistema. La ficha dice si el paciente las cumple y los gráficos muestran cuántos lo hacen. Usa la API de `feat/metas_backend` y necesita el script 007.

## Pantalla de metas (`/metas`)

- Se entra desde el menú o desde el inicio.
- Los administradores de Corrientes y Chaco ven y cambian solo las de su sede. El administrador general ve un formulario por sede, y cada uno se guarda por separado.
- Se envía solo lo que cambió. Los errores aparecen junto a cada dato, sin perder lo escrito.
- Los decimales se pueden escribir con coma o con punto. No se aceptan puntos de miles, para que "1.500" no se tome como 1,5.

## En la ficha del paciente

UPCM tiene una sección **Metas**: última medición de cada dato, su fecha, la meta de la sede y si cumple o no. Si solo está el dato con el que ingresó, lo aclara. Si nunca se midió, dice "sin medición".

## En los gráficos

La sección **Metas de UPCM** tiene un gráfico por sede, con la meta de cada una a la vista porque pueden ser distintas.

- Muestra cuántos pacientes cumplen, cuántos no y cuántos no tienen medición.
- El porcentaje se calcula entre los que sí tienen medición.
- No cambia con el filtro de período, porque usa la última medición de cada paciente. La pantalla lo aclara.

## Archivos

En `frontend/src/app/`:

- `features/metas/` (nuevo): la pantalla, el formulario de cada sede y sus pruebas
- `features/pacientes/ficha-programa.html` y `ficha.models.ts`: las metas en la ficha
- `features/graficos/graficos.ts`, `.html` y `graficos.models.ts`: la sección nueva
- `features/graficos/grafico.ts`, `.html` y `.scss`: cada barra puede llevar un texto propio
- `app.routes.ts`, `layout/layout.ts` y `features/inicio/inicio.ts`: acceso a la pantalla
- `app.spec.ts`, `mi-contrasena.spec.ts`, `ficha.spec.ts` y `graficos.spec.ts`: pruebas

También se actualizó el `README.md` general.

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 104 pruebas automáticas, 12 de ellas nuevas.
- [x] Recorrido de 15 pasos en Edge con la API real y datos inventados en una base aparte: permisos por sede, errores, guardado, ficha y gráficos.
- [x] Vista en celular (360 px) sin desbordes.

## Pendientes

- Meta de HbA1c, cuando el equipo médico confirme si esa columna tiene glucemias.
- El IMC, las diferencias y el estado de las metas en la exportación.
