# feat/auditoria_frontend

| | |
|---|---|
| **Rama** | `feat/auditoria_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), auditoría |
| **Fecha** | 21/12/2026 |

## Resumen

Pantalla **Auditoría**: quién cargó, modificó, borró o vio cada dato. Necesita la API de `feat/ver_auditoria_backend`, con el script `009_ISSUNNE_Auditoria.sql` ejecutado.

## Cómo funciona

- Está en el menú y en el inicio, para los tres perfiles. Cada sede ve lo suyo y el administrador general ve todo.
- Empieza con las cargas, los cambios y los borrados. Se puede elegir ver solo uno de esos tres, quién vio, buscó o exportó pacientes, o todo.
- También se filtra por usuario y por fecha. Muestra de a 50 registros, con **Ver más**.
- En un cambio se ve el valor anterior y el nuevo. En una carga o un borrado, los datos se despliegan.
- Desde la ficha de un paciente, **Quién vio o modificó esta ficha** abre la auditoría solo de esa persona.

Las fechas y horas son las de Argentina.

## Archivos

En `frontend/src/app/`:

- `features/auditoria/` (nueva): la pantalla y sus pruebas
- `features/pacientes/detalle-paciente.html`: el enlace desde la ficha
- `app.routes.ts`, `layout/layout.ts` y `features/inicio/inicio.ts`: la ruta, el menú y la tarjeta del inicio
- `app.spec.ts` y `features/mi-contrasena/mi-contrasena.spec.ts`: la opción nueva del menú

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 111 pruebas automáticas, 5 de ellas nuevas.
- [x] Recorrido en Edge con la API real y datos inventados en una base aparte, con el perfil de Corrientes y el general.
- [x] Vista en celular (360 px) sin desbordes.

## Pendientes

- Marcar la pantalla como hecha en el `README.md` general: esa línea se agrega en `feat/ver_auditoria_backend`, y tocarla acá daría un conflicto.
- La fecha de ingreso de un alta se ve con "00:00" al final: se corrige en la API (`LectorAuditoria.cs`).
