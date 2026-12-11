# Despliegue de ControlMediciones en Render

La imagen Docker de la raíz compila el cliente React y el servidor .NET, y los publica en un único Web Service. Así la interfaz y la API comparten el mismo dominio, necesario para que las cookies de autenticación funcionen sin una configuración CORS entre servicios.

- Dockerfile: `Dockerfile` (raíz del repositorio).
- Contexto Docker y `.dockerignore`: raíz del repositorio.
- Configuración del servidor: `Backend/ControlMediciones.Server/Program.cs` y `Backend/ControlMediciones.Server/appsettings.Production.json`.

## Variables de entorno del Web Service de Render

Configura en Render (no las guardes en Git):

- `ASPNETCORE_ENVIRONMENT=Production`
- `Frontend__Origin=https://TU-SERVICIO.onrender.com` (el mismo origen del Web Service)
- `ConnectionStrings__DefaultConnection=Host=TU_HOST_INTERNO;Port=5432;Database=TU_BASE_DE_DATOS;Username=TU_USUARIO;Password=TU_PASSWORD;SSL Mode=Require`
- `Database__ApplyMigrations=true` para el primer despliegue con base de datos vacía.
- `BootstrapAdmin__Email=correo-del-administrador`
- `BootstrapAdmin__Password=contraseña-segura-larga`
- `BootstrapAdmin__DisplayName=Administrador` (opcional)

Usa la Internal Database URL de Render para el backend.

Después de crear el servicio, reemplaza `TU-SERVICIO` por el dominio asignado por Render en `Frontend__Origin` y guarda los cambios. No configures `VITE_API_BASE_URL`: el cliente usa rutas relativas y se conecta a la API del mismo servicio.

Mantén una sola instancia del backend mientras `Database__ApplyMigrations=true`, para evitar que varias instancias intenten aplicar migraciones simultáneamente. Una vez comprobado el esquema, puedes cambiarla a `false`. Para futuras migraciones, aplica el procedimiento de migración antes de desplegar código que dependa del nuevo esquema.

## Configuración del Web Service

- Root Directory: vacío (raíz del repositorio).
- Runtime: Docker.
- Dockerfile Path: `./Dockerfile`.
- Docker Context Directory: `.` (raíz del repositorio).
- Health Check Path: `/health/ready`.
- Puerto: `10000`.

## Si el frontend y la API están en servicios separados

Para un frontend publicado como Static Site, configura en su panel **Redirects/Rewrites** una regla:

- Source: `/api/*`
- Destination: `https://control-mediciones-api.onrender.com/api/*`
- Action: `Rewrite` (no `Redirect`)

Si ya existe una regla general `/*` hacia `/index.html` para React Router, coloca la regla `/api/*` antes de ella. El cliente conserva las rutas relativas `/api/...`; no configures `VITE_API_BASE_URL`. Render reenvía esas peticiones al backend sin cambiar el origen visible para el navegador, necesario para que las cookies de autenticación y CSRF funcionen.

En el Web Service del backend, configura `Frontend__Origin` con el origen exacto del Static Site, por ejemplo `https://TU-FRONTEND.onrender.com` (sin ruta). El backend valida este valor al arrancar en producción y lo usa para CORS.

## Cookies y dominios

Se conserva `SameSite=Lax` para la cookie de autenticación y `SameSite=Strict` para antiforgery. En esta configuración, el frontend y el backend usan el mismo dominio y no necesitan un servicio frontend separado.

El frontend debe enviar `credentials: 'include'` y solicitar el token CSRF en `/api/auth/csrf` antes de las operaciones protegidas por antiforgery.

## Proxy

`Program.cs` habilita `X-Forwarded-For` y `X-Forwarded-Proto` para el proxy de Render. Esta configuración confía en el proxy de la plataforma; no expongas directamente el contenedor a redes no confiables.
