# feat/unir_pacientes_frontend

| | |
|---|---|
| **Rama** | `feat/unir_pacientes_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), pacientes |
| **Fecha** | 21/12/2026 |

## Resumen

Pantalla para unir dos fichas de la misma persona, cuando quedó cargada dos veces. Necesita la API de `feat/unir_pacientes_backend`. No hay scripts para ejecutar.

## Cómo funciona

1. En la ficha, el enlace **Unir con otra ficha repetida** abre la pantalla. Ya busca pacientes con el mismo apellido, y se puede buscar por DNI, nombre o apellido.
2. **Comparar** muestra qué ficha queda y cuál se borra, los datos que no coinciden y lo que pasa de una a otra. Todavía no cambia nada.
3. **Que quede la otra** las intercambia.
4. Para unirlas hay que marcar **Sí, son la misma persona**. La pantalla avisa que no se puede deshacer.
5. Al terminar se abre la ficha que quedó.

Si las dos tienen un DNI validado, o si la unión le corresponde al administrador general, se muestra el motivo y no se pueden unir.

## Archivos

En `frontend/src/app/`:

- `features/pacientes/unir-pacientes.ts`, `.html` y `.spec.ts` (nuevos): la pantalla y sus pruebas
- `features/pacientes/detalle-paciente.html`: el enlace
- `features/pacientes/pacientes.models.ts` y `pacientes.service.ts`: los pedidos a la API
- `app.routes.ts`: la ruta `/pacientes/:id/unir`

Además, el `README.md` general marca esta pantalla como hecha.

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 119 pruebas automáticas, 3 de ellas nuevas.
- [x] Recorrido en Edge con la API real y datos inventados en una base aparte: búsqueda, comparación, unión, ficha ya unida, otra sede y auditoría.
- [x] Vista en celular (360 px) sin desbordes.
