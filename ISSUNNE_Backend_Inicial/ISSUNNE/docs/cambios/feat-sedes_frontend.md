# feat/sedes_frontend

| | |
|---|---|
| **Rama** | `feat/sedes_frontend` |
| **Rama destino** | `Frontend` |
| **Tipo** | Funcionalidad nueva (feat) |
| **Módulo** | Frontend (`frontend/`), permisos, pacientes y usuarios |
| **Fecha** | 15/12/2026 |

## Resumen

Adapta las pantallas a las sedes Corrientes y Chaco, que la API maneja desde `feat/sedes_backend`. Necesita esa versión de la API y el script 004.

## Qué cambia

| Pantalla | Administrador de una sede | Administrador general, o con las dos sedes |
|---|---|---|
| Menú | Inicio, Pacientes, Mi contraseña | Lo mismo. El general también tiene Usuarios |
| Lista de pacientes | Solo los de su sede | Los de las dos, con la sede de cada programa |
| Nuevo paciente | Se registra en su sede, sin preguntar | Hay que elegir la sede |

- **Ficha del paciente:** cada programa muestra su sede.
- **DNI ya registrado:** si la persona ya está en otra sede o programa, la pantalla pregunta antes de agregarla. Al confirmar se conservan los datos que ya tenía, y un aviso pide revisarlos. Si se cambia algún dato antes de confirmar, hay que enviar de nuevo.
- **Usuarios:** los perfiles son Administrador general, Corrientes y Chaco. Con las dos sedes marcadas, un usuario ve ambas sin gestionar usuarios.

Los roles por programa quedaron comentados en `auth.models.ts`, igual que en la API.

## Archivos

En `frontend/src/app/`:

- `core/auth/auth.models.ts` y `core/auth/auth.service.ts`: sedes y perfiles
- `app.routes.ts`, `layout/layout.ts` y `features/inicio/`: acceso a pacientes
- `features/pacientes/`: lista, ficha y alta
- `features/usuarios/selector-roles.ts`: perfiles
- Pruebas de sesión, contraseña, pacientes y usuarios

## Pruebas

- [x] `npm run build` compila sin errores.
- [x] 49 pruebas automáticas, 4 de ellas nuevas.
- [x] Recorrido en Edge con la API real y una base temporal, ya borrada, con pacientes inventados: los cuatro tipos de perfil, qué ve cada uno y un paciente en las dos sedes.
- [x] Vista en celular (360 px) sin desbordes.

## Pendientes y avisos

- Quien ve las dos sedes todavía no puede filtrar la lista por sede.
