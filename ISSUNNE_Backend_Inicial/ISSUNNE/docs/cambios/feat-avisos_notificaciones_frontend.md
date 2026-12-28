# feat/avisos_notificaciones_frontend

| | |
|---|---|
| **Rama** | `feat/avisos_notificaciones_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`): pantalla "Turnos" y atenciones de la ficha del paciente |
| **Fecha** | 28/12/2026 |

## Resumen

Agrega las pantallas de lo que hizo `feat/avisos_notificaciones_backend`:

- una pantalla nueva, **Turnos**, con los próximos turnos de las sedes del usuario y los pacientes de UPCM a los que les falta el próximo control;
- en la ficha, el próximo control o turno en el resumen de cada atención;
- en la ficha de UPCM, un aviso cuando a la última atención le falta el próximo control.

Los avisos de la campana ya los crea la API. Los de "falta cargar el próximo control" llevan a `/turnos`, que ahora existe.

Necesita esa API y el script `015_ISSUNNE_Avisos.sql`.

## Cómo funciona

### Pantalla "Turnos"

- **Dónde está:** nueva opción del menú, entre Gráficos y HbA1c para repetir, en `/turnos`. La ven el administrador general y los de cada sede, cada uno con sus sedes.
- **Próximos turnos:** los de los pacientes activos, del más cercano al más lejano:
  - el próximo control de UPCM;
  - el próximo turno de Salud Familiar;
  - las derivaciones (Nutrición, Psicología...) mientras no se indique si asistió.
- **Plazo:** botones 7 / 30 / 90 días. Arranca en 30.
- **Columnas:**
  - la fecha, marcada **Hoy** en rojo y **Mañana** en amarillo;
  - el paciente, con un enlace a su ficha del programa que corresponde;
  - el DNI;
  - la sede, solo si el usuario ve las dos;
  - qué turno es, por ejemplo "Nutrición (derivación de UPCM)".
- **Falta cargar el próximo control:** los pacientes de UPCM con 2 atenciones o más que en la última no tienen el próximo control. Muestra cuál fue la última (2ª, 3ª...) y su fecha. Después de la 1ª no hace falta, porque el paciente vuelve cuando tiene los estudios hechos.
- **Sin datos:** si no hay turnos o si a nadie le falta el próximo control, lo dice. Si no se pudo cargar, muestra el error.

### Ficha del paciente

- **Resumen de cada atención:** se agrega "Próximo control dd/mm/aaaa" en UPCM y "Próximo turno dd/mm/aaaa" en Salud Familiar, si está cargado.
- **Aviso en UPCM:** si la última atención no cancelada es la 2ª o una posterior y no tiene el próximo control, la lista de atenciones lo avisa en amarillo. No aparece si el paciente está de baja, igual que en la API.
- **Campo "Próximo turno" de Salud Familiar:** aparece solo en el formulario de la atención, porque viene de la lista de columnas de la API.

## Archivos

- `frontend/src/app/features/turnos/turnos.ts` y `turnos.html` (nuevos): la pantalla y sus datos
- `frontend/src/app/features/pacientes/ficha-programa.ts` y `ficha-programa.html`: el próximo turno en el resumen y el aviso
- `frontend/src/app/app.routes.ts` y `layout/layout.ts`: la ruta y la opción del menú
- Pruebas: `turnos/turnos.spec.ts` (nuevo); `pacientes/ficha.spec.ts`, `app.spec.ts` y `mi-contrasena/mi-contrasena.spec.ts`

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 176 pruebas unitarias, todas pasan. Son 7 nuevas:
  - la lista de turnos: orden, marcas de hoy y mañana, enlaces, columna de sede, cambio de plazo, vacía y con error;
  - los pacientes sin próximo control;
  - cómo se suma un día a la fecha.
  
  En la ficha se agregaron comprobaciones del resumen y del aviso.
- [x] 12 comprobaciones en Edge, con la API y una base de prueba con datos inventados:
  - la opción del menú;
  - los turnos de hoy y mañana, con sus marcas;
  - el cambio a 90 y a 7 días;
  - el paciente sin próximo control y el aviso en su ficha;
  - el resumen con el próximo control en UPCM y con el próximo turno en Salud Familiar;
  - el campo "Próximo turno" en una atención nueva de Salud Familiar;
  - la columna de sede para el administrador general;
  - sin desbordes a 360 px;
  - sin errores en la consola.

## Pendientes

- Tarea 6: reportes en PDF.
