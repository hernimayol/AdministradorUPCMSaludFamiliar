# feat/datos_personales_backend

| | |
|---|---|
| **Rama** | `feat/datos_personales_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`), pacientes |
| **Fecha** | 21/12/2026 |

## Resumen

La API permite corregir los datos personales de un paciente: nombre, apellido, DNI, fecha de nacimiento, sexo, teléfono, email y observaciones. Hasta ahora, un error de carga no se podía arreglar desde el sistema. La pantalla va en la próxima rama de Frontend. No hay scripts nuevos para ejecutar.

## Endpoint

`PUT /api/pacientes/{id}` reemplaza todos los datos personales: lo que se envía vacío se borra. Responde 204, y para ver el resultado se vuelve a pedir la ficha.

## Reglas

- Cada administrador modifica solo pacientes de su sede. Con uno de otra sede responde 404.
- **Una persona que se atiende en las dos sedes es un solo paciente**, así que un cambio lo ven las dos. No cambia en qué sedes o programas se atiende.
- El DNI valida lo mismo que en el alta: 7 u 8 números para marcarlo como validado, y no puede tenerlo validado otra persona. Si lo tiene, avisa sin decir quién es, porque puede ser de la otra sede.
- Cada cambio queda en la auditoría, con el valor anterior y el nuevo.

## Otros cambios

- El alta usa las mismas validaciones. Ahora también rechaza un nombre de menos de 2 letras sin contar espacios, y una fecha de nacimiento futura o anterior a 1900.
- `GET /api/pacientes/{id}/ficha` incluye `observacionesIdentidad`, que se cargaba en el alta pero no se veía en ningún lado.

## Archivos

En `backend/ISSUNNE.Api/`:

- `DTOs/DatosPersonalesRequest.cs` (nuevo): los datos que comparten el alta y la modificación
- `Controllers/PacientesController.cs` y `DTOs/CrearPacienteRequest.cs`
- `Controllers/FichasController.cs` y `DTOs/FichaDtos.cs`: las observaciones
- `README.md` e `ISSUNNE.Api.http`: documentación

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 28 casos contra la API y SQL Server, con datos inventados en una base aparte: permisos por sede, DNI repetido, validaciones, paciente en las dos sedes y auditoría.

## Pendientes

- La pantalla para modificarlos.
- Unir dos pacientes cuando la misma persona quedó cargada dos veces.
- Dar de baja a un paciente o a uno de sus programas.
