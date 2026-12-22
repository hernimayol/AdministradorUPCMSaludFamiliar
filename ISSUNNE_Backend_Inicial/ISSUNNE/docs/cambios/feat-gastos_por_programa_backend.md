# feat/gastos_por_programa_backend

| | |
|---|---|
| **Rama** | `feat/gastos_por_programa_backend` |
| **Rama destino** | `Backend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | API (`ISSUNNE.Api`), ficha, gráficos y planillas |
| **Fecha** | 22/12/2026 |

## Resumen

Los gastos dejan de ser solo de Salud Familiar: cada programa mide los suyos, tanto de estudios como de atenciones con un profesional. Cada sede tiene su lista de estudios y atenciones para cada programa, y la puede ampliar. Es la primera etapa del pedido; la segunda (atenciones y familiares en Salud Familiar) va en otras ramas. La pantalla va en la próxima rama de Frontend.

**Hay que ejecutar `database/scripts/010_ISSUNNE_Gastos.sql` en la base** (después del 009). Se puede ejecutar más de una vez sin problema.

## Cómo funciona

- **Tipos de gasto:** tabla `TiposGasto`, uno por sede, programa y código. Cada uno es un **estudio** (`ESTUDIO`) o una **atención con un profesional** (`ATENCION`). El script carga en las dos sedes:

  | Programa | Estudios | Atenciones |
  |---|---|---|
  | UPCM | Laboratorio, Eco doppler color, Eco doppler vascular, MAPA 24 hs, Fondo de ojo, Electrocardiograma | Cardiología, Asistente social, Enfermería, Nutrición, Oftalmología, Psicología |
  | Salud Familiar | Los de la planilla: Laboratorio, Electrocardiograma, Mamografía, Eco doppler, Radiografías, Otros estudios | Medicina familiar, Nutrición, Psicología, Oftalmología, Otorrinolaringología, Odontología |

- **Administrar la lista** (`/api/tipos-gasto`): cada usuario de sede ve y cambia solo la de su sede; el administrador general, las dos. Se puede agregar uno, cambiarle el nombre, dejar de usarlo y volver a usarlo. No se borran, para que los gastos ya cargados sigan teniendo nombre.
  - El código se arma con el nombre ("Eco doppler (color)" da `ECO_DOPPLER_COLOR`) y no cambia aunque cambie el nombre.
  - No puede haber dos con el mismo nombre en la misma sede y programa, sin contar mayúsculas, tildes ni signos. Si el repetido se dejó de usar, el mensaje dice que se vuelva a usar.
  - Otra sede, u otro programa que no existe, responde 404.
- **Ficha:** los gastos se cargan, modifican y borran en los dos programas, con las mismas reglas de antes (fecha, e importe u observaciones). En UPCM van a la tabla nueva `GastosUPCM`; si el paciente todavía no tenía datos de ingreso en UPCM, se crean.
  - Solo se puede elegir un estudio o atención de la lista de la sede y el programa que esté en uso. Un gasto ya cargado puede conservar uno que se dejó de usar.
  - Cada gasto trae su nombre y su clase, y cada programa de la ficha trae `tiposDeGasto`: los que están en uso, y los que se dejaron de usar pero algún gasto del paciente tiene.
- **Gráficos:** cada fila de `gastos` en `GET /api/indicadores` indica el programa (`programa`) y si es estudio o atención (`clase`). Primero los estudios y después las atenciones.
- **Exportación:** hoja nueva "Gastos", solo para consultar, con los gastos de los dos programas: fecha, si es estudio o atención, cuál, importe y observaciones. Al importar, se saltea como "Bajas" y "Derivaciones". La hoja de Salud Familiar sigue con sus columnas de gastos, como la planilla original.
- **Unión de fichas:** los gastos de UPCM pasan a la ficha que queda, sin duplicar los iguales, como ya pasaba en Salud Familiar.
- **Auditoría:** los gastos de UPCM y los cambios en la lista quedan registrados con su sede.

## Archivos

- `database/scripts/010_ISSUNNE_Gastos.sql`: tablas `TiposGasto` y `GastosUPCM`, y la lista inicial

En `backend/ISSUNNE.Api/`:

- `Models/Gastos.cs` (nuevo): `IGasto`, común a los dos programas, y `TipoGasto`
- `Models/Upcm.cs` y `Models/SaludFamiliar.cs`: `GastoUpcm`, y los gastos del registro de UPCM
- `Controllers/TiposGastoController.cs` y `DTOs/TiposGastoDtos.cs` (nuevos): la lista de cada sede
- `Controllers/FichasController.cs`, `Planillas/Ficha.cs` y `DTOs/FichaDtos.cs`: gastos en los dos programas
- `Controllers/IndicadoresController.cs` y `DTOs/IndicadoresDtos.cs`: programa y clase de cada gasto
- `Planillas/Exportador.cs`, `Planillas/LectorPlanilla.cs` y `Controllers/PlanillasController.cs`: hoja "Gastos"
- `Data/UnionPacientes.cs`: gastos de UPCM al unir fichas
- `Data/IssunneDbContext.cs` y `Data/LectorAuditoria.cs`: tablas nuevas y sus nombres en la auditoría
- `README.md` e `ISSUNNE.Api.http`: documentación

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] El script 010 se ejecutó varias veces seguidas sobre una base aparte, sin errores.
- [x] 43 casos nuevos contra la API y SQL Server, con datos inventados en una base aparte: lista de cada sede, agregar, nombre repetido, datos inválidos, otra sede, cambiar nombre, dejar de usar y volver a usar; gastos de estudios y atenciones en UPCM y en Salud Familiar, tipos de otro programa, de otra sede o fuera de uso, borrar, crear el registro de UPCM; gráficos por programa y clase; hoja "Gastos"; unión de fichas con gastos de UPCM; auditoría.
- [x] Los casos de ficha, auditoría, bajas, importación, unión de fichas y gráficos de nuevo.

## Pendientes

- La pantalla: gastos en la ficha de los dos programas, separados en estudios y atenciones, la lista de cada sede y los gastos en los gráficos.
- Segunda etapa: atenciones y turnos cancelados en Salud Familiar, familiares afiliados, y esas atenciones en los gráficos.
