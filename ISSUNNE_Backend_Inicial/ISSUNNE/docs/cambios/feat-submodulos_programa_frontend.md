# feat/submodulos_programa_frontend

| | |
|---|---|
| **Rama** | `feat/submodulos_programa_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), menú, pacientes y gráficos |
| **Fecha** | 22/12/2026 |

## Resumen

Pacientes y Gráficos se separan en dos submódulos: **UPCM** y **Salud Familiar**. Cada uno muestra solo lo de su programa. No hay una vista con los dos juntos. Necesita la API de `feat/submodulos_programa_backend`. No hay scripts para ejecutar.

## Cómo funciona

- **Menú:** Pacientes y Gráficos se despliegan en UPCM y Salud Familiar. La opción de la pantalla actual se despliega sola. El inicio tiene un botón para cada submódulo.
- **Búsqueda:** muestra solo los pacientes del programa, con su estado (activo o de baja). Cada submódulo recuerda su propia búsqueda.
- **Alta:** registra al paciente en el programa del submódulo, sin tener que elegirlo. Para agregar a alguien que ya está en el otro programa, se registra con el mismo DNI desde este submódulo, como antes.
- **Ficha:** los datos personales y solo el programa del submódulo. Si el paciente también está en el otro, hay un enlace a esa parte de la ficha.
- **Enlaces desde la auditoría y la importación:** no indican programa. Si el paciente está en uno solo, se muestra ese. Si está en los dos, se elige cuál ver.
- **Unir fichas:** se abre desde la ficha de un submódulo y vuelve a él. La búsqueda de la ficha repetida incluye los dos programas, porque puede estar cargada en el otro.
- **Gráficos de UPCM:** atenciones, turnos cancelados, ingresos y bajas, derivaciones y metas.
- **Gráficos de Salud Familiar:** gastos en estudios, ingresos y bajas, y derivaciones.
- Las direcciones anteriores siguen funcionando: `/pacientes` y `/graficos` llevan a UPCM.

## Archivos

En `frontend/src/`:

- `app/app.routes.ts`: las rutas `/pacientes/upcm`, `/pacientes/salud-familiar`, `/graficos/upcm` y `/graficos/salud-familiar`
- `app/layout/layout.ts` y `.html`, `styles.scss`: el menú desplegable
- `app/features/inicio/inicio.ts`: los botones de cada submódulo
- `app/features/pacientes/`: búsqueda, alta, ficha, unión de fichas, modelos y servicio
- `app/features/graficos/`: qué muestra cada programa
- Las pruebas de esas pantallas y del menú

También se actualizó el `README.md` general.

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 124 pruebas automáticas, 3 de ellas nuevas. La de gráficos se rehízo para probar cada programa por separado.
- [x] Recorrido en Edge con la API real y datos inventados en una base aparte: menú, búsqueda, ficha de cada programa, alta, gráficos, enlaces sin programa y botones del inicio.
- [x] Vista en celular (360 px) sin desbordes.
