# feat/pacientes_frontend

| | |
|---|---|
| **Rama** | `feat/pacientes_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), pacientes |
| **Fecha** | 15/12/2026 |

## Resumen

Reemplaza la pantalla "en construcción" de Pacientes por la búsqueda, el detalle y el alta. Requiere el rol `SALUD_FAMILIAR` o `UPCM`. No cambia el backend ni la base de datos.

## Pantallas

### Búsqueda (`/pacientes`)

- Un solo campo para DNI, nombre o apellido. Si el texto tiene solo números, con o sin puntos, busca por DNI; si no, por nombre o apellido.
- Al entrar muestra los primeros pacientes. Si llega al máximo de 100 que devuelve la API, avisa que puede haber más.
- Los DNI sin validar llevan la etiqueta "Sin validar".
- Al volver del detalle se conserva la búsqueda.
- **Privacidad:** el texto buscado no se pone en la dirección de la página, para que los DNI no queden en el historial del navegador. Tampoco lo ve otro usuario que inicie sesión en la misma pestaña.

### Detalle (`/pacientes/:id`)

- Datos personales y programas, con estado y fecha de ingreso.
- Si el paciente no existe o no es de los programas del usuario, muestra el mismo aviso en los dos casos.

### Alta (`/pacientes/nuevo`)

- Aplica las mismas reglas que la API antes de enviar: nombre de al menos 2 letras, al menos un programa, y DNI de 7 u 8 números si se marca como validado.
- Además, no acepta fechas futuras. La API no lo controla.
- Ofrece solo los programas del usuario. Si tiene uno, ya viene marcado.
- La fecha de ingreso propone el día de hoy.
- Si el DNI ya existe, avisa que el paciente puede estar en otro programa y conserva lo cargado.
- Al guardar, abre el detalle con la confirmación.

## Archivos

En `frontend/src/app/`:

- `features/pacientes/`: las tres pantallas, el servicio, los tipos y las pruebas (nuevos)
- `shared/fechas.ts`: formato dd/mm/aaaa sin corrimientos por zona horaria (nuevo)
- `shared/errores.ts`: textos para los errores de la API (nuevo)
- `app.routes.ts`: rutas de pacientes (modificado)

También se actualizó la lista de avances de `README.md`.

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 19 pruebas automáticas, 8 de ellas de pacientes.
- [x] Recorrido en Edge con la API real y una base temporal, ya borrada: alta completa y mínima, DNI repetido, búsqueda por DNI y por apellido con ñ y acento, alta en dos programas, y un usuario de Salud Familiar que no puede ver pacientes de UPCM.
- [x] Vista en celular sin desbordes.

## Pendientes y avisos

Dependen de cambios en la API:

- Editar pacientes y darlos de baja.
- Sumar un paciente existente a otro programa.
- Buscar por nombre y apellido juntos, y paginar los resultados.
- Ver las observaciones sobre la identidad: se guardan en el alta, pero la API no las devuelve.
