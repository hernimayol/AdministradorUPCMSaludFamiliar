# feat/auditoria_consultas_backend

| | |
|---|---|
| **Rama** | `feat/auditoria_consultas_backend` |
| **Rama destino** | `Backend`, después de `feat/auditoria_backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`), auditoría |
| **Fecha** | 15/12/2026 |

## Resumen

La auditoría también registra quién **consulta** datos de pacientes, no solo quién los modifica. No cambian los endpoints ni la base de datos: usa la misma tabla `Auditoria`.

## Qué se registra

| Acción | Cuándo | Contenido |
|---|---|---|
| `CONSULTA` | Al abrir la ficha de un paciente | El paciente, en `EntidadId` |
| `BUSQUEDA` | Al buscar pacientes | Un solo registro, con lo que se buscó y los pacientes que aparecieron |

Ejemplo del `Detalle` de una búsqueda:

```json
{ "dni": "30111222", "nombre": null, "pacientes": [1] }
```

- Las búsquedas sin resultados también quedan.
- No quedan registrados los pedidos rechazados: sin sesión, con un DNI inválido o de un paciente que el usuario no puede ver.
- Si no se puede guardar el registro, la API no muestra los datos.

En el `README.md` del backend hay una consulta SQL para saber quién vio a un paciente.

## Para programar

Las consultas **no se registran solas**, a diferencia de los cambios. Todo endpoint nuevo que muestre datos de pacientes tiene que llamar a `db.RegistrarConsultaAsync(...)` antes de responder.

## Archivos

En `backend/ISSUNNE.Api/`:

- `Controllers/PacientesController.cs`: registra la ficha y la búsqueda
- `Data/IssunneDbContext.cs` y `Data/Auditor.cs`: `RegistrarConsultaAsync`
- `Models/RegistroAuditoria.cs` y `README.md`: documentación

También se actualizó el `README.md` general.

## Pruebas

- [x] `dotnet build` sin errores ni advertencias.
- [x] 11 casos contra la API y SQL Server, con una base temporal ya borrada: ficha, búsquedas por DNI, por nombre, sin filtros y sin resultados, pedidos rechazados, la consulta SQL del README, y que no se muestren datos si falla el registro.

## Pendientes y avisos

- La tabla `Auditoria` va a crecer con cada búsqueda. Con pocos usuarios no es un problema, pero más adelante hay que definir cuánto tiempo se conservan los registros.
- Falta la pantalla para ver la auditoría.
