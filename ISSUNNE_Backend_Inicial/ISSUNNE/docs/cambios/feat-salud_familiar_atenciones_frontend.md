# feat/salud_familiar_atenciones_frontend

| | |
|---|---|
| **Rama** | `feat/salud_familiar_atenciones_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), ficha y gráficos |
| **Fecha** | 23/12/2026 |

## Resumen

Pantalla de la segunda etapa del pedido. Salud Familiar ahora carga atenciones y turnos cancelados, como UPCM, y pregunta si el paciente tiene familiares afiliados a ISSUNNE. Los gráficos de Salud Familiar muestran sus atenciones y turnos cancelados. Necesita la API de `feat/salud_familiar_atenciones_backend` y el script `011_ISSUNNE_SaludFamiliar.sql`.

## Cómo funciona

- **Atenciones en Salud Familiar:** la tarjeta de atenciones de la ficha ahora está en los dos programas, con "+ Nueva atención" y "+ Turno cancelado". En Salud Familiar, una atención tiene fecha, motivo de la consulta, médico/a que atendió, peso, presión, derivaciones, si debe volver y observaciones. Un turno cancelado pide solo la fecha, el motivo y las observaciones. La lista muestra el motivo de la consulta, el peso y la presión. Los turnos cancelados no se cuentan como atenciones. Las metas y la evolución siguen siendo solo de UPCM.
- **Familiares afiliados (solo Salud Familiar):** tarjeta "Familiares afiliados a ISSUNNE". Muestra la respuesta a "¿Posee familiares que sean afiliados de ISSUNNE?" ("Sin responder", "Sí" o "No") y la lista de familiares, con el DNI con puntos. "Modificar" abre el formulario:
  - Al elegir "Sí" aparece el primer familiar para completar, con nombre completo y DNI. Se pueden agregar más con "+ Agregar familiar" y quitar cualquiera.
  - Al elegir "No" se borra la lista.
  - Antes de guardar se revisa que haya respuesta, que cada familiar tenga nombre y DNI, y que con "Sí" haya al menos uno.
  - Los errores de la API, como un DNI repetido o el del propio paciente, aparecen junto al familiar.
- **Derivaciones:** Salud Familiar sugiere también Odontología, además de UPCM.
- **Gráficos:** la sección "Atenciones y turnos cancelados" está en los dos programas, cada uno con sus propias atenciones, turnos cancelados y motivos de cancelación.

## Archivos

En `frontend/src/app/`:

- `features/pacientes/familiares.ts` y `.html` (nuevos): la tarjeta de familiares afiliados
- `features/pacientes/ficha-programa.ts` y `.html`: atenciones en los dos programas y la tarjeta de familiares
- `features/pacientes/ficha.models.ts` y `ficha.service.ts`: columnas de las atenciones de Salud Familiar, familiares y cómo guardarlos
- `features/pacientes/derivaciones.ts`: profesiones sugeridas por programa
- `features/graficos/`: atenciones y cancelaciones de cada programa
- `features/inicio/inicio.ts`: el texto de la tarjeta de gráficos
- Las pruebas de la ficha y de los gráficos

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 135 pruebas unitarias, 4 de ellas nuevas:
  - atención y turno cancelado en Salud Familiar;
  - UPCM sin familiares;
  - guardar familiares, con los errores de cada uno;
  - responder que no.
- [x] Se ampliaron las pruebas de los gráficos de Salud Familiar y de las derivaciones sugeridas.
- [x] 14 comprobaciones en Edge contra la API y SQL Server, con datos inventados en una base aparte:
  - cargar una atención y un turno cancelado en Salud Familiar;
  - rechazar una segunda en la misma fecha;
  - guardar dos familiares, con el error de DNI repetido;
  - ver que quedaron al recargar;
  - responder que no;
  - ver que UPCM no tiene la tarjeta;
  - ver los gráficos de los dos programas.

  Sin desbordes a 360 px y sin errores en la consola.

## Pendientes

- Los gráficos pueden tardar en cargar cuando SQL Server tiene poca memoria disponible. Pasa con la consulta de las atenciones de UPCM, que ya existía antes de esta rama. Conviene revisarla en una rama aparte.
