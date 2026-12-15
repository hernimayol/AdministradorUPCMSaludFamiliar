# fix/conflicto_readme

| | |
|---|---|
| **Rama** | `fix/conflicto_readme` |
| **Rama destino** | `Backend` |
| **Tipo** | Corrección (fix) |
| **Módulo** | Documentación |
| **Fecha** | 15/12/2026 |

## Resumen

Resuelve el conflicto que impedía pasar `Backend` a `main`. `feat/sedes_frontend` y `feat/importar_exportar_backend` habían cambiado la misma parte de la lista "Estado de desarrollo" del `README.md`.

La rama trae a `Backend` lo que ya estaba en `main` (las pantallas por sede) y deja en la lista lo de las dos ramas. No cambia el código.

## Pruebas

- [x] La API compila sin errores ni advertencias.
- [x] `Backend` se puede unir a `main` sin conflictos.
