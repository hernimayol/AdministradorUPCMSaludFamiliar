# feat/gastos_por_programa_frontend

| | |
|---|---|
| **Rama** | `feat/gastos_por_programa_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), ficha, gráficos y pantalla nueva |
| **Fecha** | 22/12/2026 |

## Resumen

Pantalla de la primera etapa del pedido: los dos programas cargan sus gastos de estudios y de atenciones con profesionales, cada sede administra su lista de estudios y atenciones, y los gráficos muestran los gastos de cada programa. Necesita la API de `feat/gastos_por_programa_backend` y el script `010_ISSUNNE_Gastos.sql`.

## Cómo funciona

- **Ficha (UPCM y Salud Familiar):** tarjeta "Gastos en estudios y atenciones", con el total y, si hay de los dos, el total de estudios y el de atenciones. Los gastos se muestran separados en "Estudios" y "Atenciones". Al cargar uno, la lista se divide en esos dos grupos y ofrece solo los que se usan en la sede. Un gasto que tiene un estudio que se dejó de usar lo conserva al modificarlo.
- **Estudios y atenciones** (`/tipos-gasto`, en el menú y en el inicio): una tarjeta por programa, y por sede para el administrador general. Cada usuario de sede ve solo la suya. Se puede agregar uno (nombre, y si es estudio o atención con un profesional), cambiarle el nombre, dejar de usarlo y volver a usarlo. Los errores de la API, como un nombre repetido, aparecen junto al dato.
- **Gráficos:** la sección "Gastos en estudios y atenciones" está en los dos programas, cada uno con sus gastos: total, cantidad de estudios y de atenciones, por mes, por estudio y por atención. En UPCM va después de las atenciones y turnos cancelados.

## Archivos

En `frontend/src/app/`:

- `features/tipos-gasto/` (nuevo): la pantalla de la lista, sus modelos y sus pruebas
- `features/pacientes/ficha-programa.ts` y `.html`, `ficha.models.ts`: gastos en los dos programas
- `features/pacientes/formulario-datos.html`: listas de opciones separadas en grupos
- `features/graficos/`: gastos en los dos programas, separados en estudios y atenciones
- `app.routes.ts`, `layout/layout.ts` e `features/inicio/inicio.ts`: la ruta, el menú y el inicio
- Las pruebas de la ficha, los gráficos y el menú

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 131 pruebas unitarias, 7 de ellas nuevas: gastos de UPCM con opciones agrupadas y totales por clase, estudio fuera de uso que se conserva, lista de una sede y del administrador, agregar, error de nombre repetido, cambiar el nombre y dejar de usar; y gastos de UPCM y Salud Familiar en los gráficos.
- [x] 16 comprobaciones en Edge contra la API y SQL Server, con datos inventados en una base aparte: cargar una atención y un estudio en la ficha de UPCM, agregar, rechazar un repetido, dejar de usar y volver a usar en la lista, ver el nuevo en la ficha, y los gráficos de los dos programas. Sin desbordes a 360 px y sin errores en la consola.

## Pendientes

- Segunda etapa: atenciones y turnos cancelados en Salud Familiar, familiares afiliados a ISSUNNE, esas atenciones en los gráficos, y las derivaciones sugeridas que faltan.
