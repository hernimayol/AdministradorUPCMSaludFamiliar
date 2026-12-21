# feat/datos_personales_frontend

| | |
|---|---|
| **Rama** | `feat/datos_personales_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), ficha del paciente |
| **Fecha** | 21/12/2026 |

## Resumen

Los datos personales de un paciente se pueden corregir desde su ficha. Usa la API de `feat/datos_personales_backend`. No hay scripts para ejecutar.

## Cómo funciona

- En la ficha, **Datos personales** tiene un botón **Modificar**. Se pueden cambiar nombre, apellido, DNI, fecha de nacimiento, sexo, teléfono, email y observaciones.
- Los errores aparecen junto a cada dato. Si el DNI validado ya lo tiene otra persona, lo avisa sin perder lo escrito.
- Aclara que, si la persona se atiende en las dos sedes, el cambio se ve en las dos.
- Al guardar no se pierde lo que se estaba cargando en otra parte de la ficha, como una atención nueva.
- Las **observaciones sobre la identidad**, que se cargaban en el alta y no se veían en ningún lado, ahora aparecen en la ficha.

El alta y la modificación usan los mismos campos y validaciones. El alta no cambia para el usuario.

## Archivos

En `frontend/src/app/features/pacientes/`:

- `campos-personales.ts` y `.html` (nuevos): los campos que comparten el alta y la modificación
- `editar-datos.ts` (nuevo): el formulario para corregirlos
- `detalle-paciente.ts` y `.html`: el botón y las observaciones
- `nuevo-paciente.ts` y `.html`: usan los campos compartidos
- `pacientes.models.ts`, `pacientes.service.ts`, `ficha.models.ts` y `ficha.spec.ts`

También se actualizó el `README.md` general.

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 106 pruebas automáticas, 2 de ellas nuevas.
- [x] Recorrido en Edge con la API real y datos inventados en una base aparte: alta, modificación y DNI repetido.
- [x] Vista en celular (360 px) sin desbordes.

## Pendientes

- Unir dos pacientes cuando la misma persona quedó cargada dos veces.
- Dar de baja a un paciente o a uno de sus programas.
