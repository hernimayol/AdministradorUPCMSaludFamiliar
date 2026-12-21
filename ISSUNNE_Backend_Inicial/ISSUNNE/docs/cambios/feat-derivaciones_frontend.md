# feat/derivaciones_frontend

| | |
|---|---|
| **Rama** | `feat/derivaciones_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), ficha del paciente |
| **Fecha** | 21/12/2026 |

## Resumen

La ficha del paciente tiene una sección **Derivaciones** en cada programa. Usa la API de `feat/derivaciones_backend`, que necesita el script `008_ISSUNNE_Derivaciones.sql`.

## Cómo funciona

- **+ Nueva derivación** pide la profesión o el programa y la fecha del turno. Sugiere las profesiones más comunes, el otro programa y los de la otra sede, pero se puede escribir cualquiera.
- Desde el día del turno pregunta **"¿Asistió a Nutrición el día 20/06/2026?"**, con los botones **Sí** y **No**. La respuesta se guarda al tocarla. Si fue un error, se toca de nuevo y se quita.
- Antes de ese día muestra solo la fecha del turno.
- Se puede modificar o borrar. Borrar pide confirmación.
- Si el turno pasa a un día futuro, la respuesta anterior se quita.

Derivar a otro programa o a la otra sede no registra ahí al paciente. Las derivaciones importadas de las planillas siguen como texto en los datos de siempre.

## Archivos

En `frontend/src/app/features/pacientes/`:

- `derivaciones.ts` y `.html` (nuevos): la sección
- `ficha-programa.ts` y `.html`: la incluyen en los dos programas
- `ficha.models.ts`, `ficha.service.ts` y `ficha.spec.ts`

También se actualizó el `README.md` general.

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 109 pruebas automáticas, 3 de ellas nuevas.
- [x] Recorrido en Edge con la API real y datos inventados en una base aparte, en los dos programas.
- [x] Vista en celular (360 px) sin desbordes.

## Pendientes

- Incluir las derivaciones en la exportación y en los gráficos.
