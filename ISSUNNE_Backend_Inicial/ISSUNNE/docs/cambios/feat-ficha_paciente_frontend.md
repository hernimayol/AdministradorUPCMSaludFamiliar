# feat/ficha_paciente_frontend

| | |
|---|---|
| **Rama** | `feat/ficha_paciente_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), ficha del paciente |
| **Fecha** | 18/12/2026 |

## Resumen

Al entrar a un paciente se ve su ficha completa, con los datos que antes estaban en las planillas, y se puede cargar a mano. Usa la API de `feat/ficha_paciente_backend` y necesita el script 006.

## La ficha (`/pacientes/:id`)

Arriba están los datos personales. Debajo hay una sección por cada programa y sede en los que se atiende.

**UPCM**

- **Datos de ingreso** y factores de riesgo, con el IMC calculado.
- **Atenciones:** el título dice cuántas tiene, y cada una aparece en la lista con su número y fecha. Al tocarla se abren los datos de esa visita.
- **Turnos cancelados:** están en la misma lista con su motivo, sin sumar en la cantidad de atenciones.
- **+ Nueva atención** y **+ Turno cancelado**. El segundo solo pide la fecha, el motivo y las observaciones.
- **Evolución:** tabla que compara peso, IMC, cintura, presión y laboratorio entre el ingreso y cada control. Aparece cuando hay al menos dos mediciones.
- Si el número de control de la planilla indica atenciones que no están cargadas, la ficha lo avisa.

**Salud Familiar**

- Datos del registro.
- **Gastos en estudios**, en pesos, con el total. Se pueden agregar, modificar y borrar.

**Al cargar datos**

- Los errores aparecen junto a cada dato y no se pierde lo escrito.
- Se envía solo lo que cambió, para no pisar lo que otra persona cargó mientras tanto.
- Borrar pide confirmación.
- Una atención cargada por error como cancelada se puede corregir, y al revés.

Los formularios se arman con la lista de columnas que da la API. Si se agrega una columna a las planillas, aparece sola en la ficha.

## Cambios en la API

- **Arreglo de la fecha de ingreso:** la primera vez que se guardaba algo de un paciente cargado a mano, su fecha de ingreso desaparecía de los datos de ingreso. Ahora se conserva.
- **Bloqueo de cuenta más corto:** tras 5 intentos fallidos, la cuenta se bloquea 10 minutos en lugar de 15.

Después de actualizar hay que reiniciar la API.

## Archivos

En `frontend/src/app/features/pacientes/`:

- `detalle-paciente.ts` y `.html`: ahora muestran la ficha
- `ficha-programa.ts` y `.html` (nuevos): la sección de cada programa
- `formulario-datos.ts` y `.html`, `lista-datos.ts` y `.html` (nuevos): cargar y mostrar datos según su tipo
- `ficha.models.ts`, `ficha.service.ts` y `ficha.spec.ts` (nuevos)
- `pacientes.service.ts` y `pacientes.spec.ts`

En `backend/ISSUNNE.Api/`: `Planillas/Ficha.cs`, `Controllers/FichasController.cs`, `Program.cs` y `README.md`.

También se actualizó el `README.md` general.

## Pruebas

- [x] `npm run build` y la API compilan sin errores.
- [x] 79 pruebas automáticas, 19 de ellas nuevas.
- [x] Recorrido de 25 pasos en Edge con la API real, un paciente inventado y una base temporal ya borrada.
- [x] Vista en celular (360 px) sin desbordes.

## Pendientes

- Modificar los datos personales (nombre, DNI, teléfono).
- Gráficos de gastos y de turnos cancelados, y metas editables.
- Confirmar con el equipo médico si la columna HbA1c tiene glucemias.
