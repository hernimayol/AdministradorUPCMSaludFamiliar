# feat/importar_exportar_frontend

| | |
|---|---|
| **Rama** | `feat/importar_exportar_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), importación y exportación |
| **Fecha** | 16/12/2026 |

## Resumen

Agrega la sección **Importar y exportar** al menú, para los tres perfiles. Usa la API de `feat/importar_exportar_backend` y necesita el script 005.

## Pantallas

**Importar y exportar** (`/planillas`)

- Subir una planilla `.xlsx`, de hasta 10 MB. Quien ve las dos sedes tiene que elegir de cuál son los datos.
- Descargar la planilla vacía, o los datos de una sede. Cada administrador solo puede exportar la suya.
- Las últimas importaciones, con su estado.

**Revisar importación** (`/planillas/:id`)

- Resumen: cuántas filas están listas, cuántas tienen problemas, y qué hojas y columnas no se usan.
- Empieza mostrando las filas con problemas. También se puede ver las que tienen avisos, las excluidas o todas.
- **Corregir** abre todas las columnas de la fila, con las que tienen problemas marcadas en rojo. Al guardar se revisa todo el archivo de nuevo.
- **Excluir** deja una fila afuera. Se puede volver a incluir.
- **Cargar las filas listas** y **Cancelar importación** piden confirmación.
- Una vez cargada, la importación queda para consulta, con un enlace a cada paciente.

## Archivos

En `frontend/src/app/`:

- `features/planillas/` (nuevo): las dos pantallas, el servicio, los modelos y las pruebas
- `app.routes.ts`, `layout/layout.ts` y `features/inicio/inicio.ts`: acceso a la sección
- `app.spec.ts` y `features/mi-contrasena/mi-contrasena.spec.ts`: la opción nueva del menú

También se actualizó el `README.md` general.

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 60 pruebas automáticas, 11 de ellas nuevas.
- [x] Recorrido en Edge con la API real, una planilla inventada y una base temporal ya borrada: subir, corregir, excluir, cargar, cancelar, exportar y descargar, con el administrador general y el de Chaco.
- [x] Vista en celular (360 px) sin desbordes.

## Pendientes y avisos

- **La ficha del paciente todavía no muestra los datos de las planillas** (mediciones, visitas, estudios) ni permite cargarlos a mano. Es lo próximo, primero en la API.
- El sexo se guarda como "F" o "M" al importar y como "Femenino" o "Masculino" desde la pantalla de alta. Se unifica en la próxima rama de la API.
- Usar datos inventados hasta tener el servidor definitivo.
