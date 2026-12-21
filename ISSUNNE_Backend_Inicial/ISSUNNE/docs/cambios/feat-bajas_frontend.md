# feat/bajas_frontend

| | |
|---|---|
| **Rama** | `feat/bajas_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), ficha del paciente |
| **Fecha** | 21/12/2026 |

## Resumen

Desde la ficha se puede dar de baja a un paciente en un programa, y reactivarlo si vuelve. Necesita la API de `feat/bajas_backend`. No hay scripts para ejecutar.

## Cómo funciona

- Cada programa de la ficha tiene su botón **Dar de baja**. Pide la fecha y el motivo, y aclara que no se borra nada.
- Un programa de baja muestra desde cuándo y por qué, con los botones **Reactivar** y **Modificar**. Reactivar pide confirmación.
- La ficha de alguien de baja se sigue pudiendo ver y completar.
- En la búsqueda de pacientes, el programa figura como "UPCM: de baja".
- El estado se ve como **Activo** o **De baja**, en lugar de "ACTIVO" e "INACTIVO".
- En los gráficos, el texto de las metas aclara que se cuentan los pacientes activos.

## Archivos

En `frontend/src/app/features/`:

- `pacientes/baja.ts` y `.html` (nuevos): dar de baja, corregir y reactivar
- `pacientes/ficha-programa.ts` y `.html`, `ficha.models.ts`, `ficha.service.ts` y `ficha.spec.ts`
- `pacientes/buscar-pacientes.html`: las bajas en los resultados
- `graficos/graficos.html`: el texto de las metas

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 116 pruebas automáticas, 2 de ellas nuevas.
- [x] Recorrido en Edge con la API real y datos inventados en una base aparte: baja, corrección de errores, búsqueda, reactivación y auditoría.
- [x] Vista en celular (360 px) sin desbordes.

## Pendientes

- Marcar la pantalla como hecha en el `README.md` general: esa línea se agrega en `feat/bajas_backend`, y tocarla acá daría un conflicto.
- Mostrar cuántas bajas hubo por mes en los gráficos.
