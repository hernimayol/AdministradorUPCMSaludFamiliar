# ISSUNNE - Frontend

Aplicación web en Angular 21, con el diseño de [SB Admin](https://startbootstrap.com/template/sb-admin) (Bootstrap 5, licencia MIT).

## Requisitos
- Node.js 20.19 o superior de la versión 20, 22.12 o superior de la 22, o 24
- El backend funcionando en `http://localhost:5080` (ver `backend/ISSUNNE.Api/README.md`)

## Ejecutar
Desde esta carpeta:

```powershell
npm install   # la primera vez, o cuando cambie package.json
npm start
```

Abrir `http://localhost:4200` e iniciar sesión con el administrador configurado en el backend.

Durante el desarrollo, los pedidos a `/api` se redirigen al backend según `proxy.conf.json`. Si el backend usa otro puerto, cambiarlo ahí.

## Comandos

| Comando | Para qué |
|---|---|
| `npm start` | Servidor de desarrollo |
| `npm test -- --watch=false` | Pruebas automáticas |
| `npm run build` | Versión para publicar, en `dist/` |
| `npx prettier --write src` | Formato del código |

## Estructura

| Carpeta | Contenido |
|---|---|
| `src/app/core/auth` | Sesión, token y control de acceso por rol |
| `src/app/layout` | Barra superior y menú lateral |
| `src/app/features` | Una carpeta por pantalla |

Para agregar una pantalla: crear el componente en `features/`, sumar la ruta en `app.routes.ts` (con `conRol(...)` si es solo para algunos roles) y la opción en `MENU`, en `layout/layout.ts`.
