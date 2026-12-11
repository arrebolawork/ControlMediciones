# Preparación del backend para Render

Los archivos ya están en el repositorio; no es necesario copiarlos ni duplicarlos:

- Dockerfile: `Backend/ControlMediciones.Server/Dockerfile`.
- Contexto Docker y `.dockerignore`: raíz del repositorio.
- Configuración del servidor: `Backend/ControlMediciones.Server/Program.cs` y `Backend/ControlMediciones.Server/appsettings.Production.json`.

## Variables de entorno del Web Service de Render

Configura en Render (no las guardes en Git):

- `ASPNETCORE_ENVIRONMENT=Production`
- `Frontend__Origin=https://TU-FRONTEND.onrender.com`
- `ConnectionStrings__DefaultConnection=Host=TU_HOST_INTERNO;Port=5432;Database=TU_BASE_DE_DATOS;Username=TU_USUARIO;Password=TU_PASSWORD;SSL Mode=Require`
- `Database__ApplyMigrations=true` para el primer despliegue con base de datos vacía.
- `BootstrapAdmin__Email=correo-del-administrador`
- `BootstrapAdmin__Password=contraseña-segura-larga`
- `BootstrapAdmin__DisplayName=Administrador` (opcional)

Usa la Internal Database URL de Render para el backend.

Mantén una sola instancia del backend mientras `Database__ApplyMigrations=true`, para evitar que varias instancias intenten aplicar migraciones simultáneamente. Una vez comprobado el esquema, puedes cambiarla a `false`. Para futuras migraciones, aplica el procedimiento de migración antes de desplegar código que dependa del nuevo esquema.

## Configuración del Web Service

- Root Directory: vacío (raíz del repositorio).
- Runtime: Docker.
- Dockerfile Path: `./Backend/ControlMediciones.Server/Dockerfile`.
- Docker Context Directory: `.` (raíz del repositorio).
- Health Check Path: `/health/ready`.
- Puerto: `10000`.

## Cookies y dominios

Se conserva `SameSite=Lax` para la cookie de autenticación y `SameSite=Strict` para antiforgery. Los dominios del frontend y backend deben ser same-site para que el navegador envíe las cookies en peticiones fetch con credenciales. Para producción, es recomendable usar dos subdominios de un dominio propio, por ejemplo `app.midominio.com` y `api.midominio.com`, y configurar CORS con el origen exacto del frontend.

El frontend debe enviar `credentials: 'include'` y solicitar el token CSRF en `/api/auth/csrf` antes de las operaciones protegidas por antiforgery.

## Proxy

`Program.cs` habilita `X-Forwarded-For` y `X-Forwarded-Proto` para el proxy de Render. Esta configuración confía en el proxy de la plataforma; no expongas directamente el contenedor a redes no confiables.
