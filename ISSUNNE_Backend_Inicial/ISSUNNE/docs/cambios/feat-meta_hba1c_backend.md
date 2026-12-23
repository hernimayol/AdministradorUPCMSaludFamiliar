# feat/meta_hba1c_backend

| | |
|---|---|
| **Rama** | `feat/meta_hba1c_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Metas de UPCM: base de datos y API (`ISSUNNE.Api`) |
| **Fecha** | 23/12/2026 |

## Resumen

Agrega la meta de HbA1c de UPCM: menor a 7 %, según la tabla de metas del equipo, tomada de la guía de la ADA (Standards of Care in Diabetes, sección 6). Cada sede la puede cambiar en la pantalla de Metas, como las demás. Aparece en la ficha de cada paciente de UPCM y en los gráficos de metas. Necesita el script `012_ISSUNNE_MetaHbA1c.sql`.

No hace falta una rama de frontend: la pantalla muestra las metas que le manda la API.

## Cómo funciona

- **Valor:** el script agrega la meta con 7 % en cada sede. Se puede ejecutar más de una vez y no pisa un valor que la sede ya cambió.
- **Qué se compara:** la última HbA1c cargada en un control. Si no tiene ninguna, se usa la HbA1c inicial del registro. Igual que en las otras metas, un valor igual al límite no cumple: con 7 % no está en meta.
- **Valores que parecían glucemias:** la meta había quedado afuera porque en la planilla había valores de HbA1c que parecían glucemias. La ficha y el importador ya aceptan la HbA1c solo entre 3 y 25 %, así que una glucemia en mg/dL (70, 110, 180...) se rechaza y no puede dar mal la meta. En la base actual no hay ninguna HbA1c cargada.
- **Cambiar la meta:** se acepta entre 3 y 25 %, con decimales. Queda en la auditoría como las demás.
- **Gráficos:** la consulta de los gráficos, que desde `fix/consulta_graficos_backend` trae solo los datos que usan las metas, ahora trae también la HbA1c inicial y la de cada control.

## Archivos

- `database/scripts/012_ISSUNNE_MetaHbA1c.sql` (nuevo): la meta en cada sede
- `database/scripts/007_ISSUNNE_Metas.sql`: solo el comentario, que ahora dice dónde está la HbA1c
- `backend/ISSUNNE.Api/Planillas/Metas.cs`: la meta, después de la presión
- `backend/ISSUNNE.Api/Controllers/IndicadoresController.cs`: la HbA1c en la consulta de los gráficos
- `backend/ISSUNNE.Api/ISSUNNE.Api.http`: el ejemplo de cambiar metas

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 23 comprobaciones de la API contra SQL Server, con datos inventados en una base aparte:
  - la meta aparece en las dos sedes, con 7 %, entre 3 y 25 %, en el orden de la pantalla;
  - se rechazan 2, 26, 110 y vacío, y se acepta 6,5; cambiarla en una sede no cambia la otra;
  - ejecutar el script de nuevo no pisa una meta cambiada y deja una sola por sede;
  - en la ficha: sin medición, cumple con la inicial, 7 % no cumple, vale el último control con HbA1c y una glucemia de 110 se rechaza;
  - los gráficos cuentan lo mismo que las fichas, y un paciente de baja deja de contar.
- [x] Regresión de la API: validaciones (25), auditoría (35), bajas (23), importación (4), unión de fichas (31), exportar (19), gastos (43) y Salud Familiar (47), sin fallas.
- [x] 7 comprobaciones en Edge con el frontend actual: la meta en la pantalla de Metas (se guarda 6,5 y queda al recargar), en la ficha y en los gráficos. Sin desbordes a 360 px y sin errores en la consola.

## Pendientes

- La guía recomienda ajustar la meta según la edad, otras enfermedades, el riesgo de hipoglucemia y la expectativa de vida. Hoy hay un solo valor por sede. Un valor por paciente sería un pedido aparte.
- Tampoco se avisa cuándo toca repetir la HbA1c (cada 3 meses si no está en meta, cada 6 si está estable).
