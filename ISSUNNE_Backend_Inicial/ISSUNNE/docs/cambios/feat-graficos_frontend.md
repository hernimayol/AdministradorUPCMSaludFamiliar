# feat/graficos_frontend

| | |
|---|---|
| **Rama** | `feat/graficos_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), gráficos |
| **Fecha** | 18/12/2026 |

## Resumen

Pantalla nueva con los gráficos de gastos en estudios, atenciones y turnos cancelados. Usa `GET /api/indicadores`, de `feat/graficos_backend`. No cambia la API ni la base.

## La pantalla (`/graficos`)

Se entra desde el menú o desde el inicio. Cada administrador ve solo los datos de sus sedes.

**Filtros**

- **Período:** todo, últimos 3, 6 o 12 meses, o este año. Los meses se cuentan incluyendo el actual.
- **Sede:** aparece solo si el usuario ve las dos.

Los filtros cambian todos los números y gráficos. Al elegir un período, lo que no tiene fecha queda afuera.

**Gastos en estudios (Salud Familiar)**

- Total en pesos y cantidad de estudios.
- Gastos por mes y por tipo de estudio, separados por sede.
- Los gastos sin fecha se ubican en el mes en que se registró el paciente, y la pantalla aclara cuánto suman. Si tampoco se conoce ese mes, cuentan en el total pero no en el gráfico por mes.
- Los estudios sin importe se informan aparte, porque no suman en el total.

**Atenciones y turnos cancelados (UPCM)**

- Cantidad de atenciones, de turnos cancelados y qué porcentaje representan los cancelados.
- Atenciones y cancelados por mes.
- Motivos de cancelación agrupados, con los textos originales para controlar cómo quedaron.

**En todos los gráficos**

- El detalle se ve al pasar el mouse o al recorrerlos con la tecla Tab.
- "Ver tabla" muestra los mismos valores en una tabla.
- Cada sede tiene siempre el mismo color, y los colores se distinguen también con daltonismo.
- Si los meses no entran en la pantalla, el gráfico se desplaza y empieza por los más recientes.

Los gráficos están hechos con HTML y CSS, sin agregar librerías.

## Archivos

En `frontend/src/app/`:

- `features/graficos/graficos.ts`, `.html`, `graficos.models.ts` y `graficos.spec.ts` (nuevos): la pantalla
- `features/graficos/grafico.ts`, `.html` y `.scss` (nuevos): el gráfico de columnas o de barras
- `shared/numeros.ts` (nuevo): formato de números y pesos, que antes estaba en la ficha
- `features/pacientes/ficha.models.ts` y `ficha-programa.ts`: usan ese archivo
- `app.routes.ts`, `layout/layout.ts` y `features/inicio/inicio.ts`: acceso a la pantalla
- `app.spec.ts` y `features/mi-contrasena/mi-contrasena.spec.ts`: el menú tiene una opción más

También se actualizó el `README.md` general.

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 92 pruebas automáticas, 13 de ellas nuevas.
- [x] Recorrido en Edge con datos inventados y las respuestas de la API simuladas: filtros, detalle, pantalla vacía, error y acceso de una sola sede.
- [x] Vista en celular (360 px) sin desbordes.
- [ ] Recorrido con la API y la base reales.

## Pendientes

- Metas editables y cuántos pacientes las cumplen.
