# feat/hba1c_por_paciente_backend

| | |
|---|---|
| **Rama** | `feat/hba1c_por_paciente_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Metas de UPCM y ficha del paciente: base de datos y API (`ISSUNNE.Api`) |
| **Fecha** | 28/12/2026 |

## Resumen

Agrega dos cosas que habían quedado pendientes en `feat/meta_hba1c_backend`.

- **Meta de HbA1c propia de cada paciente de UPCM.** Reemplaza la de la sede en la ficha, en los gráficos y en el cálculo de cuándo repetirla. La guía de la ADA recomienda ajustar la meta según la edad, otras enfermedades, el riesgo de hipoglucemia y la expectativa de vida.
- **Cuándo toca repetir la HbA1c:** en la ficha y en una lista de pacientes pendientes por sede. La guía indica repetirla cada 3 meses si el paciente no está en meta y cada 6 si está en meta.

Necesita el script `014_ISSUNNE_HbA1cPorPaciente.sql`. La pantalla va en la rama de frontend que sigue.

## Cómo funciona

### Meta propia

- `PUT /api/pacientes/{id}/ficha/{vinculoId}/meta-hba1c` con `{ "valor": 8, "motivo": "..." }`. Con `"valor": null` se borra y vuelve a valer la de la sede.
- Se acepta entre 3 y 25 %, igual que la de la sede, con dos decimales.
- El motivo es obligatorio, para que quede claro por qué ese paciente tiene otra meta.
- Solo en UPCM. En Salud Familiar responde 400. En otra sede responde 404, como el resto de la ficha.
- Queda en la auditoría como "Meta de HbA1c del paciente" y "Motivo de la meta de HbA1c".
- La base también controla que la meta esté entre 3 y 25 y que tenga motivo.

### En la ficha

- En las metas, la HbA1c se compara con la meta propia si el paciente la tiene: el objetivo dice, por ejemplo, "menor a 8 %". Cada meta trae `propia`.
- Hay un dato nuevo, `hbA1c`, solo en UPCM, con:
  - la meta que vale y la de la sede;
  - si es propia, y el motivo;
  - la última HbA1c, su fecha y si es la del ingreso;
  - si está en meta, cada cuántos meses repetirla y la fecha de la próxima;
  - un estado.
- Igual que en las metas, la última HbA1c es la del control más nuevo que la tenga. Si ningún control la tiene, se usa la del ingreso.

### Estados

| Estado | Cuándo |
|---|---|
| `AL_DIA` | La próxima es en más de 30 días. |
| `PROXIMA` | Vence en los próximos 30 días. |
| `VENCIDA` | Ya pasó la fecha. |
| `SIN_DATO` | Tiene DM2 y nunca se la midió, o la última se cargó sin fecha. |
| `NO_CORRESPONDE` | Está de baja; en los factores de riesgo dice que no tiene DM2; o no se respondió si tiene DM2 y nunca se la midió. |

El recordatorio es para quienes tienen diabetes. Si no se respondió si tiene DM2 pero ya tiene alguna HbA1c cargada, sí corresponde.

### Lista de pendientes

- `GET /api/hba1c/pendientes`, con `?sede=` opcional. Trae los pacientes activos de UPCM de las sedes del usuario en estado `VENCIDA`, `PROXIMA` o `SIN_DATO`.
- El orden es: primero las vencidas, de la más atrasada a la menos; después las que vencen pronto; al final las que no tienen dato.
- Cada uno trae el paciente, el vínculo de UPCM (para abrir la ficha) y el mismo dato `hbA1c` de la ficha.
- Queda en la auditoría como búsqueda ("HbA1c para repetir"), con los pacientes que se vieron, porque la lista muestra datos personales.
- Lee solo los datos que usa, como los gráficos, para no pedirle mucha memoria a SQL Server.
- Servirá para el aviso de la campana de notificaciones, que es lo que sigue después de esta tarea.

### Gráficos

- La consulta trae también la meta propia: cada paciente se compara con la suya.
- Las metas se agrupan por sede y meta, con el objetivo de la sede como título. Antes se agrupaban por el texto del objetivo, y un paciente con meta propia habría quedado en una barra aparte.

## Archivos

- `database/scripts/014_ISSUNNE_HbA1cPorPaciente.sql` (nuevo): las columnas `MetaHbA1c` y `MotivoMetaHbA1c` en `RegistroUPCM`, y el control de valores
- `backend/ISSUNNE.Api/Planillas/ControlHbA1c.cs` (nuevo): cuándo toca repetirla y el estado
- `backend/ISSUNNE.Api/Controllers/HbA1cController.cs` (nuevo): la lista de pendientes
- `backend/ISSUNNE.Api/Models/Upcm.cs` y `Data/IssunneDbContext.cs`: los campos nuevos
- `backend/ISSUNNE.Api/Planillas/Metas.cs`: la HbA1c se compara con la meta propia
- `backend/ISSUNNE.Api/Planillas/Ficha.cs` y `DTOs/FichaDtos.cs`: el dato `hbA1c` de la ficha
- `backend/ISSUNNE.Api/DTOs/MetasDtos.cs`: las respuestas y el pedido nuevos
- `backend/ISSUNNE.Api/Controllers/FichasController.cs`: guardar la meta propia
- `backend/ISSUNNE.Api/Controllers/IndicadoresController.cs`: la meta propia en los gráficos y el agrupado
- `backend/ISSUNNE.Api/Data/LectorAuditoria.cs`: los nombres de los campos en la auditoría
- `backend/ISSUNNE.Api/ISSUNNE.Api.http`: los ejemplos nuevos

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 32 comprobaciones de la API contra SQL Server, con datos inventados en una base aparte:
  - **estados:** sin dato ni DM2; DM2 sin medir; la del ingreso en meta y vencida; fuera de meta cada 3 meses; vence en menos de 30 días; sin DM2 no corresponde; de baja no corresponde;
  - **meta propia:**
    - se rechazan 2, 30, sin motivo, motivo en blanco, motivo sin meta, Salud Familiar y otra sede;
    - se guarda redondeada y con el motivo sin espacios de más;
    - cambia el objetivo, si cumple y cada cuántos meses repetirla;
    - las otras metas no se marcan como propias;
    - al borrarla vuelve la de la sede;
  - **gráficos:** el paciente con meta propia pasa de no cumplir a cumplir en la misma barra;
  - **pendientes:** quién aparece y en qué orden, solo los de la sede, Chaco no ve los de Corrientes, una sede ajena da 404, el administrador filtra por sede, y un paciente de baja sale de la lista;
  - **auditoría:** queda el cambio y queda el listado.
- [x] El script se ejecutó varias veces sobre la misma base sin errores.
- [x] Regresión de la API, sin fallas: meta de HbA1c (23), validaciones (25), auditoría (35), bajas (23), unión de fichas (31), gastos (43), Salud Familiar (47), notificaciones (20) y aviso de un solo administrador (13).

## Pendientes

- La pantalla, en `feat/hba1c_por_paciente_frontend`: la meta propia en la ficha, cuándo repetirla y la lista de pendientes.
- El aviso en la campana de notificaciones de los pacientes con la HbA1c vencida.
- Antes de usarlo, hay que ejecutar `014_ISSUNNE_HbA1cPorPaciente.sql` en la base.
