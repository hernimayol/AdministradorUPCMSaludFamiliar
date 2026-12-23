# feat/salud_familiar_atenciones_backend

| | |
|---|---|
| **Rama** | `feat/salud_familiar_atenciones_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`), ficha de Salud Familiar, gráficos y planillas |
| **Fecha** | 23/12/2026 |

## Resumen

Segunda etapa del pedido: Salud Familiar tiene atenciones y turnos cancelados, como UPCM, para registrar que el paciente vuelve. También se puede indicar si el paciente tiene familiares que son afiliados de ISSUNNE, con el nombre completo y el DNI de cada uno. La pantalla va en la próxima rama de Frontend.

**Hay que ejecutar `database/scripts/011_ISSUNNE_SaludFamiliar.sql` en la base** (después del 010). Se puede ejecutar más de una vez sin problema.

## Cómo funciona

- **Atenciones de Salud Familiar:** se cargan, modifican y borran con los mismos endpoints que las de UPCM (`.../ficha/{vinculoId}/atenciones`). Tienen fecha, motivo de la consulta, médico/a que atendió, peso, presión (PAS y PAD), derivaciones, si debe volver y observaciones. Las claves de cada dato están en `atencionSaludFamiliar` de `GET /api/planillas/columnas`.
  - Un **turno cancelado** se carga con `"cancelado": "Sí"` y el motivo. No cuenta como atención, pero sí en los gráficos, como en UPCM. No puede tener mediciones.
  - Una por día: si ya hay una atención o un turno cancelado en esa fecha, se avisa. Si dos personas cargan la misma al mismo tiempo, la segunda recibe un aviso (409).
  - La fecha no puede ser posterior a hoy, y la diastólica tiene que ser menor que la sistólica.
  - La ficha las numera por fecha (1ª atención, 2ª...) y cuenta los turnos cancelados aparte. Sus ids empiezan con "F".
  - Las derivaciones de la atención son un texto. Los turnos con otros profesionales, con su fecha y si asistió, siguen en la tarjeta de derivaciones.
- **Familiares afiliados** (`PUT .../ficha/{vinculoId}/familiares`, solo en Salud Familiar): la respuesta a "¿Posee familiares que sean afiliados de ISSUNNE?" y la lista entera, que reemplaza a la anterior.
  - Con "sí" hay que indicar al menos uno; con "no", ninguno.
  - De cada uno, el nombre completo y el DNI (7 u 8 números; se aceptan con puntos). No se puede repetir un DNI ni poner el del paciente. Los errores vienen por familiar: `lista[0].dni`.
  - La ficha trae `familiares`: la respuesta (null si todavía no se preguntó) y la lista, por nombre.
- **Gráficos:** cada fila de `atenciones` y de `cancelaciones` en `GET /api/indicadores` indica el programa (`programa`).
- **Exportación:** dos hojas nuevas, solo para consultar: "Atenciones de Salud Familiar" y "Familiares afiliados". Al importar, se saltean como las demás hojas informativas.
- **Unión de fichas:** las atenciones pasan a la ficha que queda. Si las dos tienen una el mismo día, queda la de la ficha que se conserva y, si eran distintas, se avisa. Los familiares se juntan por DNI; si el nombre es distinto, se avisa. Si la que se descarta tenía familiares, la respuesta queda en sí.
- **Auditoría:** las atenciones y los familiares quedan registrados con su sede y paciente.

## Archivos

- `database/scripts/011_ISSUNNE_SaludFamiliar.sql`: tablas `AtencionesSF` y `FamiliaresSF`, y la respuesta en `RegistroSaludFamiliar`

En `backend/ISSUNNE.Api/`:

- `Models/SaludFamiliar.cs` y `Data/IssunneDbContext.cs`: las tablas nuevas
- `Planillas/Catalogo.cs`, `Planillas/Columnas.cs` y `Planillas/Conversor.cs`: los datos de la atención
- `Planillas/Ficha.cs`, `Controllers/FichasController.cs` y `DTOs/FichaDtos.cs`: atenciones y familiares en la ficha
- `Controllers/IndicadoresController.cs` y `DTOs/IndicadoresDtos.cs`: el programa de las atenciones y cancelaciones
- `Planillas/Exportador.cs`, `Planillas/LectorPlanilla.cs` y `Controllers/PlanillasController.cs`: las hojas nuevas
- `Data/UnionPacientes.cs`: atenciones y familiares al unir fichas
- `Data/LectorAuditoria.cs`: los nombres de las tablas y los datos nuevos
- `README.md` e `ISSUNNE.Api.http`: documentación

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] El script 011 se ejecutó varias veces seguidas sobre una base aparte, sin errores.
- [x] 47 casos nuevos contra la API y SQL Server, con datos inventados en una base aparte: columnas; cargar, modificar, cancelar y borrar atenciones; nueve validaciones; ids de otro programa; otra sede; dos cargas al mismo tiempo; familiares con sus validaciones y el reemplazo de la lista; auditoría; gráficos; hojas nuevas y reimportación; unión de fichas.
- [x] Los casos de ficha, auditoría, bajas, importación, unión de fichas, gráficos y gastos de nuevo.

## Pendientes

- La pantalla: atenciones y turnos cancelados en la ficha de Salud Familiar, los familiares afiliados, las atenciones en los gráficos y las derivaciones sugeridas que faltan (Oftalmología, Otorrinolaringología, Odontología y UPCM).
