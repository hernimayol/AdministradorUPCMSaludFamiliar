# feat/hba1c_por_paciente_frontend

| | |
|---|---|
| **Rama** | `feat/hba1c_por_paciente_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`): ficha del paciente de UPCM y pantalla "HbA1c para repetir" |
| **Fecha** | 28/12/2026 |

## Resumen

Agrega las pantallas de lo que hizo `feat/hba1c_por_paciente_backend`:

- en la ficha de UPCM, un bloque de HbA1c con cuándo toca repetirla y la meta propia del paciente;
- una pantalla nueva, **HbA1c para repetir**, con la lista de los pacientes de la sede a los que les toca repetirla.

Necesita esa API y el script `014_ISSUNNE_HbA1cPorPaciente.sql`.

## Cómo funciona

### Bloque HbA1c de la ficha

Está debajo de las metas, solo en UPCM, y muestra:

- **Estado**, arriba a la derecha: Vencida (rojo), Vence pronto (amarillo), Al día (verde), Sin dato (gris) o No corresponde.
- **Última HbA1c:** el valor, si es un control o el dato de ingreso, la fecha y si está en meta.
- **Cuándo repetirla:** "Había que repetirla el ...", "Hay que repetirla el ..." o "Próxima: ...". También dice cada cuántos meses y por qué: cada 3 si no está en meta, cada 6 si está.
- **Sin fecha para calcular:** explica por qué. Puede ser:
  - tiene DM2 y no tiene ninguna HbA1c;
  - la última se cargó sin fecha;
  - es para pacientes con DM2;
  - está de baja.
- **Meta:** dice si es la de la sede o la propia del paciente. Si es propia, muestra el motivo y la meta de la sede.

**Meta propia:**

- "Poner una meta propia" pide el valor y el motivo, los dos obligatorios.
- El valor acepta coma o punto (8,5 u 8.5) y tiene que estar entre 3 y 25 %, igual que en la API.
- Los datos se revisan antes de enviarlos, y los errores de la API aparecen en su campo.
- "Cambiar la meta propia" abre el formulario con la meta actual.
- "Usar la de la sede" pregunta antes de quitarla.

En la tarjeta de metas, la HbA1c dice "(propia del paciente)" cuando corresponde.

### Pantalla "HbA1c para repetir"

- **Dónde está:** nueva opción del menú, entre Gráficos y Metas, en `/hba1c`. La ven el administrador general y los de cada sede, cada uno con sus sedes.
- **Qué muestra:** los pacientes activos de UPCM con la HbA1c vencida, que vence en los próximos 30 días, o con DM2 y sin ninguna. El orden es el de la API: primero las vencidas, de la más atrasada.
- **Filtros:** botones Todas / Vencidas / Vencen pronto / Sin dato, con la cantidad de cada uno.
- **Columnas:**
  - el paciente, con un enlace a su ficha de UPCM;
  - el DNI;
  - la sede, solo si el usuario ve las dos;
  - la última HbA1c y su fecha;
  - la meta, y si es propia;
  - el estado con la fecha en que hay que repetirla.
- **Sin pacientes:** si no hay ninguno, lo dice. Si no se pudo cargar, muestra el error.

## Archivos

- `frontend/src/app/features/pacientes/hba1c.ts` y `hba1c.html` (nuevos): el bloque de la ficha
- `frontend/src/app/features/hba1c/hba1c-pendientes.ts` y `hba1c-pendientes.html` (nuevos): la pantalla de pendientes
- `frontend/src/app/features/pacientes/ficha.models.ts` y `ficha.service.ts`: los datos nuevos y guardar la meta
- `frontend/src/app/features/pacientes/ficha-programa.ts` y `ficha-programa.html`: el bloque en la ficha y la marca de meta propia
- `frontend/src/app/app.routes.ts` y `layout/layout.ts`: la ruta y la opción del menú
- Pruebas: `pacientes/hba1c.spec.ts` y `hba1c/hba1c-pendientes.spec.ts` (nuevos); `pacientes/ficha.spec.ts`, `app.spec.ts` y `mi-contrasena/mi-contrasena.spec.ts`

También se actualizó el `README.md` general.

## Pruebas

- [x] Compila sin errores ni advertencias.
- [x] 169 pruebas unitarias, todas pasan. Son 23 nuevas:
  - el bloque en la ficha: vencida, meta propia con sus validaciones, cambiarla, volver a la de la sede, error de la API y que no está en Salud Familiar;
  - los mensajes de cada estado;
  - cómo se lee el número;
  - la lista: orden, columna de sede, filtros, vacía y con error.
- [x] 13 comprobaciones en Edge, con la API y una base de prueba con datos inventados:
  - la ficha con la HbA1c vencida;
  - poner la meta propia, que se valida, se guarda y queda al recargar;
  - la opción del menú, la lista con el paciente y el enlace a su ficha;
  - volver a la meta de la sede;
  - sin desbordes a 360 px en la ficha y en la lista;
  - sin errores en la consola.

## Pendientes

- El aviso en la campana de notificaciones de los pacientes con la HbA1c vencida: es la tarea que sigue.
