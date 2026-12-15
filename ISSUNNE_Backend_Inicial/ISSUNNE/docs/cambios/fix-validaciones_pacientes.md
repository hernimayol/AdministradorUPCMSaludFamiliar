# fix/validaciones_pacientes

| | |
|---|---|
| **Rama** | `fix/validaciones_pacientes` |
| **Rama destino** | `Backend` |
| **Tipo** | Corrección (fix) |
| **Módulo** | API de pacientes (`ISSUNNE.Api`) |
| **Fecha** | 10/12/2026 |

## Resumen

Corrige cinco problemas del alta y la búsqueda de pacientes. Ninguno cambia la base de datos ni rompe a los clientes que ya envían datos correctos. La única novedad en el contrato es un campo opcional `fechaIngreso` en el alta.

## Cambios

### 1. DNI sin números marcado como validado

**Problema:** el DNI se normaliza quitando todo lo que no es dígito. Si llegaba `"dni": "abc"` con `"dniValidado": true`, quedaba `""`, que no es `null`, así que pasaba la verificación y se guardaba **un DNI vacío como validado**.

**Corrección:**
- `NormalizarDni` devuelve `null` cuando no queda ningún dígito. Un DNI sin números se trata como ausente.
- Un DNI validado debe tener **7 u 8 dígitos**.
- En la búsqueda, `GET /api/pacientes?dni=abc` devuelve 400 en lugar de una lista vacía.
- Solo se aceptan dígitos ASCII (0-9). Antes se aceptaban dígitos de otros alfabetos Unicode.

Los DNI **no validados** siguen sin control de largo, a propósito: se guardan para revisión posterior.

### 2. Paciente sin programa

**Problema:** si `programas` llegaba vacío, o con textos en blanco como `["  "]`, se creaba un paciente sin pertenencia a ningún programa.

**Corrección:** se exige al menos un programa válido. Hay dos controles:
- `[MinLength(1)]` en el DTO, para la lista vacía.
- Un control en el controlador que descarta los textos en blanco antes de contar.

### 3. Altas simultáneas con el mismo DNI

**Problema:** antes de guardar se consulta si el DNI validado ya existe. Si dos altas con el mismo DNI llegaban al mismo tiempo, las dos pasaban esa consulta, el índice único `UX_Pacientes_DNI_Validado` rechazaba la segunda y la API respondía **500**.

**Corrección:** se captura ese rechazo (errores 2601 y 2627 de SQL Server) y se responde **409** con el mismo mensaje que el control previo. El índice único de la base sigue siendo la protección final.

### 4. `FechaIngreso` vacía

**Problema:** al vincular un paciente a un programa, `PacientePrograma.FechaIngreso` quedaba en `NULL`.

**Corrección:** se agregó el campo opcional `fechaIngreso` al alta. Si no se envía, se usa la fecha del día según la hora del servidor. Se aplica a todos los programas del alta.

### 5. README desactualizado

`backend/ISSUNNE.Api/README.md` pedía .NET 10. Ahora indica .NET 9 (C# 13), que es la versión del proyecto.

## Cambios en la API

`POST /api/pacientes`:

| Pedido | Antes | Ahora |
|---|---|---|
| `"dni": "abc", "dniValidado": true` | 201, guarda DNI `""` | **400** "No se puede validar un DNI vacío o sin números." |
| `"dni": "12345", "dniValidado": true` | 201 | **400** "Un DNI validado debe tener 7 u 8 dígitos." |
| `"programas": []` | 201, paciente sin programa | **400** (error de validación en `Programas`) |
| `"programas": ["  "]` | 400 "Programa inválido" | **400** "El paciente debe pertenecer al menos a un programa…" |
| Dos altas simultáneas, mismo DNI validado | 500 | **409** "Ya existe un paciente con ese DNI validado…" |
| Sin `fechaIngreso` | `FechaIngreso = NULL` | `FechaIngreso` = fecha del día |

Campo nuevo, opcional:

```json
{
  "nombre": "Paciente",
  "apellido": "De Prueba",
  "dni": "30123456",
  "dniValidado": true,
  "programas": ["SALUD_FAMILIAR"],
  "fechaIngreso": "2026-12-01"
}
```

`GET /api/pacientes?dni=abc`: antes devolvía 200 con una lista vacía; ahora devuelve **400** "El DNI de búsqueda debe contener números."

## Archivos modificados

- `backend/ISSUNNE.Api/Controllers/PacientesController.cs`
- `backend/ISSUNNE.Api/DTOs/CrearPacienteRequest.cs`
- `backend/ISSUNNE.Api/README.md`

No hay cambios en la base de datos.

## Pruebas

**Hechas:**
- `dotnet build` compila sin errores ni advertencias.
- Con la API levantada, cada pedido inválido devuelve el error esperado: DNI `abc` validado, DNI de 5 dígitos validado, `programas` vacío, `programas` en blanco y búsqueda `?dni=abc`.

**Con SQL Server (15/12/2026, en `feat/autenticacion` ya unida con esta rama, sobre una base temporal):**
- [x] Alta correcta: devuelve 201 y `PacientePrograma.FechaIngreso` queda con la fecha del día.
- [x] Alta con `fechaIngreso` explícita: se guarda esa fecha.
- [x] Segunda alta con el mismo DNI validado: devuelve 409.
- [x] Alta con DNI no validado y formato libre (por ejemplo `"30.123.456"`): se guarda normalizado (`30123456`).
- [x] Altas simultáneas: con una transacción abierta que ya insertó el DNI, la consulta previa no lo ve, el índice `UX_Pacientes_DNI_Validado` rechaza el alta y la API devuelve 409. Queda un solo paciente.
