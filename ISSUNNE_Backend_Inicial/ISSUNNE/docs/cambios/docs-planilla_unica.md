# docs/planilla_unica

| | |
|---|---|
| **Rama** | `docs/planilla_unica` |
| **Rama destino** | `Backend` |
| **Tipo** | Documentación (docs) |
| **Módulo** | Importación y exportación |
| **Fecha** | 15/12/2026 |

## Resumen

Define las columnas de la planilla única que va a usar el sistema para importar y exportar. Une las planillas Excel que se usan hoy. Es solo el diseño: no cambia el código ni la base de datos.

- **UPCM** combina la planilla mensual (una hoja por mes) con las hojas Registro y Seguimiento de la planilla cardiometabólica.
- **Salud Familiar** usa la hoja Registro de su planilla.

Las dos sedes usan el mismo formato. Cada archivo corresponde a una sede, que se elige al importarlo.

## Hoja 1: Registro UPCM

Una fila por paciente.

| Columna | Mensual | Registro | Dónde se guarda |
|---|---|---|---|
| DNI | dni | | `Pacientes` |
| ID paciente | ID | ID paciente | `RegistroUPCM.IdPacienteOrigen` |
| Nombre, Apellido | nombre, apellido | Nombre Completo | `Pacientes` |
| Fecha de nacimiento | | | `Pacientes` |
| Sexo | sexo | Sexo | `Pacientes` |
| Teléfono | telefono, Contacto | | `Pacientes` |
| Fecha de ingreso | | Fecha ingreso | `RegistroUPCM` |
| Edad al ingreso | Edad | Edad | `RegistroUPCM` |
| Obra social | | Obra social/sector | `RegistroUPCM` |
| Motivo de ingreso | | Motivo ingreso | `RegistroUPCM` |
| Diagnósticos | | Diagnósticos CV/metabólicos | `RegistroUPCM` |
| HTA, DM2, Dislipemia, Obesidad, Tabaquismo, ERC, ECV previa | | Las mismas | `FactoresRiesgoUPCM` |
| Otros factores de riesgo | Factores_de_riesgo | | `FactoresRiesgoUPCM` |
| Riesgo CV inicial | | Riesgo CV inicial | `RegistroUPCM` |
| Peso, talla, cintura, PAS, PAD, HbA1c, LDL y TG iniciales | | Las mismas | `RegistroUPCM` |

## Hoja 2: Seguimiento UPCM

Una fila por visita. Junta la asistencia de la planilla mensual con las mediciones de Seguimiento.

| Columna | Mensual | Seguimiento | Dónde se guarda |
|---|---|---|---|
| DNI, ID paciente | dni, ID | ID paciente | Vínculo con el registro |
| Fecha | fecha_registro | Fecha control | `AtencionesUPCM`, `SeguimientosUPCM` |
| N° de control | Cant_Consultas_cardiometabolicas | N° control | Las dos |
| Circuito completo | ¿Circuito Completo? | | `AtencionesUPCM` |
| Circuito el mismo día | ¿Realizó el circuito el mismo dia? | | `AtencionesUPCM` |
| Derivaciones | Derivaciones otorgadas | Derivaciones | `AtencionesUPCM`, `SeguimientosUPCM` |
| Asistió a Nutrición, Asistió a Psicología | Las mismas | | `AtencionesUPCM` |
| Estudios pedidos, Estudios realizados, Volvió después de los estudios | Las mismas | | `AtencionesUPCM` |
| Debe volver, MAPA 24 hs | Las mismas | | `AtencionesUPCM` |
| Motivo de ausencia | Motivo de Ausencias o Cancelaciones | | `AtencionesUPCM` |
| Turno cancelado | (0 en el N° de control) | | `AtencionesUPCM` |
| Cálculo de riesgo realizado | Las mismas | | `AtencionesUPCM` |
| Peso, cintura, PAS, PAD, HbA1c, LDL, TG | | Las mismas | `SeguimientosUPCM` |
| Actividad física, adherencia, tabaquismo actual | | Las mismas | `SeguimientosUPCM` |
| Hipoglucemias, eventos CV, educación, conducta, próximo control | | Las mismas | `SeguimientosUPCM` |
| Observaciones | Observaciones | Observaciones | Las dos |

## Hoja 3: Salud Familiar

Una fila por paciente, con las columnas de la planilla actual.

| Columna | Dónde se guarda |
|---|---|
| DNI, nombre completo, sexo, teléfono | `Pacientes` |
| ID, fecha de registro, fecha de asignación, edad, circuito, médico referente, localidad/sector | `RegistroSaludFamiliar` |
| Motivo, antecedentes, enfermedad crónica, coordinación interdisciplinaria | `RegistroSaludFamiliar` |
| Fecha de consulta inicial, grupo de riesgo (A-D), historia clínica, vacunación, evaluación familiar | `RegistroSaludFamiliar` |
| Fecha y registro del plan de cuidados, derivaciones, observaciones | `RegistroSaludFamiliar` |
| Grupo familiar | `RegistroSaludFamiliar` (columna nueva) |
| Laboratorio, electrocardiograma, mamografía, eco doppler, radiografías, otros | `GastosSaludFamiliar`, un gasto por categoría |

## Lo que calcula el sistema

No se importa, porque sale de los demás datos. En la exportación sí aparece:

- IMC, y diferencias de peso, cintura, HbA1c y LDL respecto del inicio.
- Si cada valor está en meta, y el estado global. Usa las metas de la planilla: PA menor a 130/80, HbA1c menor a 7, LDL menor a 70, TG menor a 150, 150 minutos de actividad por semana y 80 % de adherencia.
- En Salud Familiar: días entre fechas, cumplimiento de plazos (7 y 30 días) y total de gastos.

## Cómo se van a limpiar los datos

| En las planillas | En el sistema |
|---|---|
| `SI`, `Si`, `Sí`, `si`, `s` | Sí |
| `NO`, `No`, `no` | No |
| `Sin dato` o vacío | Sin dato |
| `f`, `m` | Femenino, Masculino |
| Asistencia `Aun sin realizar` o `Sin Asignar` | Pendiente |
| Asistencia `Sin derivación asignada` | No tiene derivación |
| Nombre completo en una sola celda | Se separa en nombre y apellido, y se puede corregir antes de guardar |

Las filas con problemas no se descartan: quedan observadas para corregirlas. Por ejemplo, un DNI repetido con otro nombre, una fecha inválida o un importe que no es un número.

Para unir las planillas actuales de UPCM se usa el ID **junto con el nombre**. **Abril no se importa**: fue un mes de prueba, con otra numeración.

Las metas arrancan con los valores de la planilla, pero se van a poder cambiar desde el sistema.

Cómo quedó implementado: [feat-importar_exportar_backend.md](feat-importar_exportar_backend.md).
