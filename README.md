# ControlMediciones

Aplicación web para la gestión y seguimiento de mediciones de circulación de aire en viviendas de diferentes obras.

## 1. Objetivo del proyecto

Desarrollar una aplicación web que permita registrar obras, gestionar sus portales, manos o escaleras, administrar viviendas y habitaciones, realizar mediciones de circulación de aire y comprobar automáticamente si los valores obtenidos cumplen los requisitos normativos vigentes.

La aplicación deberá permitir consultar el histórico de mediciones, controlar el estado de cada vivienda y supervisar los plazos de entrega de las obras.

## 2. Stack tecnológico

### Frontend

- [x] React.
- [x] TypeScript.
- [x] Vite.
- [x] Tailwind CSS.
- [x] Mantine UI.
- [x] React Router.
- [x] TanStack Query.
- [x] React Hook Form.
- [x] Zod.
- [x] Vitest.
- [x] React Testing Library.

### Backend

- [x] .NET 10 / C#.
- [x] ASP.NET Core Web API.
- [x] Clean Architecture.
- [x] Entity Framework Core 10.
- [x] SQL Server.
- [x] MediatR / CQRS.
- [x] FluentValidation.
- [x] ASP.NET Core Identity.
- [x] OpenAPI / Swagger.
- [x] xUnit.

### Infraestructura

- [x] Git.
- [ ] Docker.
- [ ] Docker Compose.
- [ ] Configuración de entornos Development y Production.
- [ ] Sistema de copias de seguridad.
- [ ] Configuración de despliegue.

---

# 3. Arquitectura

La solución estará dividida en cinco proyectos:

1. **Domain:** entidades, objetos de valor, enumeraciones y reglas de negocio.
2. **Application:** DTOs, Commands, Queries, validadores e interfaces de repositorios.
3. **Persistence:** EF Core, SQL Server, configuraciones, migraciones y repositorios.
4. **Server:** API REST, controladores, middleware, autenticación y configuración.
5. **Client:** aplicación web desarrollada con React y TypeScript.

### Reglas arquitectónicas

- [x] Domain no tendrá dependencias externas.
- [x] Application dependerá exclusivamente de Domain y abstracciones necesarias.
- [x] Persistence implementará las interfaces definidas en Application.
- [x] Server será el punto de entrada del backend.
- [x] Client se comunicará exclusivamente mediante la API REST.
- [x] No se accederá directamente a SQL Server desde el frontend.
- [ ] Los controladores no contendrán lógica de negocio.
- [ ] Todas las operaciones de negocio tendrán validaciones en backend.
- [ ] Se utilizarán DTOs para las comunicaciones entre capas.
- [x] Se mantendrán las dependencias orientadas hacia el núcleo de la aplicación.

### Configuración local de desarrollo

El backend usa SQL Server mediante EF Core Code First. No se incluyen credenciales ni cadenas de conexión en el repositorio; para desarrollo local, guarda la configuración con User Secrets:

```powershell
dotnet user-secrets init --project Backend/ControlMediciones.Server
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=ControlMediciones;User Id=<usuario>;Password=<contraseña>;Encrypt=True;TrustServerCertificate=True" --project Backend/ControlMediciones.Server
dotnet user-secrets set "Database:ApplyMigrations" "true" --project Backend/ControlMediciones.Server
dotnet user-secrets set "BootstrapAdmin:Email" "admin@empresa.es" --project Backend/ControlMediciones.Server
dotnet user-secrets set "BootstrapAdmin:Password" "<contraseña-segura>" --project Backend/ControlMediciones.Server
dotnet user-secrets set "BootstrapAdmin:DisplayName" "Administrador" --project Backend/ControlMediciones.Server
```

Con `Database:ApplyMigrations=true`, el arranque aplica las migraciones y crea los roles definidos; el usuario inicial solo se crea cuando se configuran el correo y la contraseña de bootstrap. La contraseña debe cumplir las reglas de Identity (12 caracteres como mínimo, mayúscula, minúscula, número y símbolo). Para ejecutar el backend por HTTPS y el cliente con su proxy local:

```powershell
dotnet run --project Backend/ControlMediciones.Server --launch-profile https
npm --prefix control-mediciones-client run dev
```

Vite sirve el cliente en `http://localhost:5173` y reenvía `/api` y `/health` a `https://localhost:7084`. `TrustServerCertificate=True` es únicamente para SQL Server local de desarrollo; producción debe usar TLS validado y un almacén de secretos gestionado.

### Ejecución local con Docker Compose

La composición de desarrollo levanta SQL Server, la API y el cliente Nginx en la red local. Copia `.env.example` a `.env` y rellena las tres variables con valores aleatorios; la plantilla está vacía intencionadamente y Compose rechazará valores ausentes:

```powershell
Copy-Item .env.example .env
docker compose config
docker compose up --build
```

Abre `http://localhost:8080`. El API aplica las migraciones y prepara los roles al iniciar; el administrador inicial usa las credenciales de `.env`. SQL Server conserva los datos en un volumen nombrado y `docker compose down` no lo elimina. La composición es solo para desarrollo local: producción requiere TLS y secretos gestionados por el entorno de despliegue. Los archivos de contenedor están preparados, pero aún deben compilarse y probarse en una máquina con Docker instalado.

---

# 4. Modelo de dominio

## 4.1. Obras

Entidad: Obra.

Propiedades previstas:

- Id.
- Nombre.
- Dirección.
- Cliente.
- FechaInicio.
- FechaLimite.
- Estado.
- Observaciones.
- FechaCreacion.
- FechaModificacion.

Relaciones:

- Una obra tiene múltiples portales.

Tareas:

- [x] Crear entidad Obra.
- [x] Configurar propiedades y restricciones.
- [x] Implementar configuración EF Core.
- [ ] Crear CreateObraCommand.
- [ ] Crear UpdateObraCommand.
- [ ] Crear GetObraByIdQuery.
- [ ] Crear GetObrasQuery.
- [ ] Crear validadores.
- [ ] Crear repositorio de obras.
- [ ] Crear endpoints REST.
- [ ] Crear listado de obras en frontend.
- [ ] Crear formulario de alta.
- [ ] Crear formulario de modificación.
- [ ] Implementar consulta de fechas límite.
- [ ] Implementar filtros por estado y cliente.

## 4.2. Portales

Entidad: Portal.

Propiedades previstas:

- Id.
- ObraId.
- Identificador.
- Dirección o referencia.
- Observaciones.

Relaciones:

- Pertenece a una obra.
- Tiene múltiples manos o escaleras.

Tareas:

- [x] Crear entidad Portal.
- [x] Configurar relación con Obra.
- [ ] Crear CreatePortalCommand.
- [ ] Crear UpdatePortalCommand.
- [ ] Crear GetPortalesByObraQuery.
- [ ] Crear validadores.
- [ ] Crear repositorio.
- [ ] Crear endpoints REST.
- [ ] Crear listado de portales por obra.
- [ ] Crear formulario de alta y modificación.
- [ ] Implementar estadísticas de cada portal.

## 4.3. Manos / Escaleras

Entidad: Mano.

Propiedades previstas:

- Id.
- PortalId.
- Identificador.
- Descripción.
- Número de habitaciones predeterminado.

Relaciones:

- Pertenece a un portal.
- Contiene múltiples viviendas.

Tareas:

- [x] Crear entidad Mano.
- [x] Configurar relación con Portal.
- [ ] Crear CreateManoCommand.
- [ ] Crear UpdateManoCommand.
- [ ] Crear GetManosByPortalQuery.
- [x] Implementar configuración de habitaciones predeterminadas.
- [x] Implementar validaciones.
- [ ] Crear endpoints REST.
- [ ] Crear interfaz de administración de manos.
- [ ] Permitir modificar la configuración de una mano.

## 4.4. Viviendas

Entidad: Vivienda.

Propiedades previstas:

- Id.
- ManoId.
- Planta.
- Puerta.
- Identificador.
- Estado.
- Observaciones.

Relaciones:

- Pertenece a una mano.
- Tiene múltiples habitaciones.
- Puede tener múltiples inspecciones.

Tareas:

- [x] Crear entidad Vivienda.
- [x] Configurar relación con Mano.
- [ ] Crear CreateViviendaCommand.
- [ ] Crear UpdateViviendaCommand.
- [ ] Crear GetViviendasByManoQuery.
- [ ] Crear GetViviendasByObraQuery.
- [ ] Crear validadores.
- [ ] Crear repositorio.
- [ ] Crear endpoints REST.
- [ ] Crear listado de viviendas.
- [ ] Crear formulario de alta y modificación.
- [ ] Implementar filtros por planta, puerta y estado.
- [ ] Implementar estadísticas de viviendas por portal.

## 4.5. Habitaciones

Entidad: Habitacion.

Propiedades previstas:

- Id.
- ViviendaId.
- Nombre.
- TipoHabitacion.
- Orden.

Relaciones:

- Pertenece a una vivienda.
- Puede tener puntos de medición asociados.

Tareas:

- [x] Crear entidad Habitacion.
- [x] Configurar relación con Vivienda.
- [ ] Crear tipos de habitación.
- [ ] Implementar creación automática de habitaciones desde la configuración de la mano.
- [ ] Permitir modificar habitaciones individualmente.
- [ ] Crear endpoints REST.
- [ ] Crear interfaz de configuración.
- [ ] Validar que las mediciones correspondan a las habitaciones existentes.

## 4.6. Inspecciones

Entidad: Inspeccion.

Propiedades previstas:

- Id.
- ViviendaId.
- UsuarioId.
- NormativaId.
- FechaInspeccion.
- Estado.
- Observaciones.
- FechaCreacion.

Relaciones:

- Pertenece a una vivienda.
- Tiene múltiples mediciones.
- Está asociada a un usuario.
- Conserva la normativa aplicada.

Tareas:

- [ ] Crear entidad Inspeccion.
- [ ] Configurar relaciones.
- [ ] Crear CreateInspeccionCommand.
- [ ] Crear UpdateInspeccionCommand cuando proceda.
- [ ] Crear GetInspeccionesByViviendaQuery.
- [ ] Crear validadores.
- [ ] Implementar repositorio.
- [ ] Crear endpoints REST.
- [ ] Crear formulario de inspección.
- [ ] Permitir consultar inspecciones anteriores.
- [ ] Registrar usuario y fecha de cada inspección.
- [ ] Evitar que una inspección incompleta se considere favorable.

## 4.7. Mediciones

Entidad: Medicion.

Propiedades previstas:

- Id.
- InspeccionId.
- HabitacionId (nullable si existen mediciones generales).
- TipoPuntoMedicionId.
- ValorObtenido.
- UnidadMedida.
- ValorMinimoAplicado.
- Resultado.
- Observaciones.

Tareas:

- [ ] Crear entidad Medicion.
- [ ] Crear catálogo de tipos de punto de medición.
- [ ] Configurar relaciones.
- [ ] Crear CreateMedicionCommand.
- [ ] Crear UpdateMedicionCommand.
- [ ] Crear GetMedicionesByInspeccionQuery.
- [ ] Implementar validaciones de valores.
- [ ] Implementar cálculo automático del resultado.
- [ ] Implementar comprobación de valores mínimos.
- [ ] Implementar control de mediciones obligatorias.
- [ ] Crear endpoints REST.
- [ ] Crear formulario dinámico de mediciones.
- [ ] Mostrar visualmente los resultados favorables y desfavorables.
- [ ] Permitir modificar mediciones con auditoría.
- [ ] Conservar el valor normativo aplicado históricamente.

## 4.8. Normativas

Entidades:

- Normativa.
- ReglaNormativa.

Propiedades previstas:

- Identificador.
- Nombre.
- Versión.
- FechaInicioVigencia.
- FechaFinVigencia.
- TipoPuntoMedicionId.
- ValorMinimo.
- UnidadMedida.
- Activa.

Tareas:

- [ ] Crear entidad Normativa.
- [ ] Crear entidad ReglaNormativa.
- [ ] Configurar relaciones.
- [ ] Crear CreateNormativaCommand.
- [ ] Crear UpdateNormativaCommand.
- [ ] Crear GetNormativasQuery.
- [ ] Crear GetNormativaVigenteQuery.
- [ ] Crear validadores.
- [ ] Implementar control de vigencias.
- [ ] Implementar versionado.
- [ ] Crear endpoints REST.
- [ ] Crear pantalla de administración normativa.
- [ ] Permitir modificar valores mínimos.
- [ ] Evitar modificaciones destructivas de versiones históricas.
- [ ] Implementar selección de normativa aplicable a cada inspección.

---

# 5. Funcionalidades generales

## 5.1. Dashboard

- [ ] Crear dashboard principal.
- [ ] Mostrar número de obras activas.
- [ ] Mostrar número de obras finalizadas.
- [ ] Mostrar viviendas pendientes.
- [ ] Mostrar viviendas con mediciones favorables.
- [ ] Mostrar viviendas con mediciones desfavorables.
- [ ] Mostrar inspecciones incompletas.
- [ ] Mostrar próximas fechas límite.
- [ ] Mostrar obras próximas a finalizar.
- [ ] Crear gráficos de seguimiento.

## 5.2. Estadísticas y seguimiento

- [ ] Calcular viviendas totales por obra.
- [ ] Calcular viviendas totales por portal.
- [ ] Calcular viviendas pendientes de inspección.
- [ ] Calcular viviendas con resultado favorable.
- [ ] Calcular viviendas con resultado desfavorable.
- [ ] Calcular viviendas con inspección incompleta.
- [ ] Consultar resultados por fecha.
- [ ] Consultar resultados por técnico.
- [ ] Consultar resultados por normativa.

## 5.3. Alertas y notificaciones

- [ ] Implementar sistema de notificaciones frontend.
- [ ] Mostrar mensajes de operaciones satisfactorias.
- [ ] Mostrar mensajes de error.
- [ ] Mostrar mensajes de validación.
- [ ] Mostrar avisos de viviendas con resultados desfavorables.
- [ ] Mostrar avisos de obras próximas a su fecha límite.
- [ ] Mostrar avisos de obras fuera de plazo.
- [ ] Crear centro de notificaciones.
- [ ] Evaluar notificaciones por correo electrónico.

## 5.4. Historial y auditoría

- [ ] Registrar quién crea una obra.
- [ ] Registrar quién modifica una obra.
- [ ] Registrar quién crea una inspección.
- [ ] Registrar quién modifica una medición.
- [ ] Guardar valor anterior y nuevo en modificaciones sensibles.
- [ ] Registrar fecha y hora de las operaciones.
- [ ] Permitir consultar el historial de una vivienda.
- [ ] Permitir consultar el historial de una inspección.

---

# 6. Seguridad y autenticación

- [x] Configurar ASP.NET Core Identity.
- [x] Crear entidad y gestión de usuarios.
- [x] Implementar registro de usuarios administrado.
- [x] Implementar inicio de sesión.
- [x] Implementar cierre de sesión.
- [x] Configurar cookies HttpOnly.
- [x] Configurar cookies Secure.
- [x] Configurar SameSite.
- [x] Implementar protección CSRF.
- [x] Implementar autorización mediante roles.
- [x] Crear rol Administrador.
- [x] Crear rol Supervisor.
- [x] Crear rol Técnico.
- [x] Crear rol Consulta.
- [x] Proteger todos los endpoints.
- [x] Implementar validaciones de permisos.
- [x] Configurar HTTPS.
- [x] Configurar gestión segura de secretos.
- [x] Implementar limitación de intentos de acceso.
- [x] Implementar gestión global de excepciones.
- [x] Implementar registro de eventos de seguridad.

---

# 7. Frontend

## 7.1. Estructura visual

- [x] Crear layout principal.
- [x] Crear menú lateral.
- [x] Crear cabecera.
- [x] Crear sistema de navegación.
- [x] Crear diseño responsive.
- [ ] Crear componentes reutilizables.
- [ ] Crear sistema de notificaciones.
- [ ] Crear componentes de tablas.
- [ ] Crear componentes de formularios.
- [x] Crear estados de carga y error (sesión y acceso).

## 7.2. Páginas

- [x] Login.
- [ ] Dashboard.
- [ ] Listado de obras.
- [ ] Alta de obra.
- [ ] Detalle de obra.
- [ ] Edición de obra.
- [ ] Listado de portales.
- [ ] Gestión de manos y escaleras.
- [ ] Gestión de viviendas.
- [ ] Detalle de vivienda.
- [ ] Registro de inspección.
- [ ] Historial de mediciones.
- [ ] Administración de normativas.
- [ ] Gestión de usuarios.
- [ ] Centro de notificaciones.

## 7.3. Comunicación con backend

- [x] Crear cliente HTTP centralizado.
- [x] Configurar manejo global de errores.
- [x] Configurar autenticación mediante cookies.
- [x] Configurar envío de credenciales.
- [x] Implementar gestión de respuestas API.
- [x] Implementar TanStack Query.
- [ ] Implementar invalidación de caché.
- [ ] Implementar paginación.
- [ ] Implementar filtros y búsquedas.

---

# 8. Pruebas y calidad

## Backend

- [x] Pruebas unitarias de Domain.
- [ ] Pruebas de Commands.
- [ ] Pruebas de Queries.
- [x] Pruebas de validaciones.
- [ ] Pruebas de reglas normativas.
- [ ] Pruebas de cálculo de resultados.
- [ ] Pruebas de repositorios.
- [x] Pruebas de integración API.
- [ ] Pruebas de autenticación y autorización.
- [ ] Pruebas de integridad de datos.

## Frontend

- [x] Pruebas de componentes.
- [x] Pruebas de formularios.
- [ ] Pruebas de navegación.
- [ ] Pruebas de autenticación.
- [ ] Pruebas de notificaciones.
- [ ] Pruebas de registro de mediciones.
- [ ] Pruebas de visualización de resultados.

## Calidad

- [x] Revisar dependencias entre proyectos.
- [ ] Revisar rendimiento de consultas.
- [x] Revisar validaciones de entrada.
- [x] Revisar seguridad de endpoints.
- [ ] Comprobar accesibilidad.
- [ ] Comprobar funcionamiento responsive.

---

# 9. Infraestructura y despliegue

- [x] Crear configuración Development.
- [ ] Crear configuración Production.
- [x] Configurar SQL Server.
- [x] Configurar cadenas de conexión seguras.
- [ ] Crear Dockerfile del backend.
- [ ] Crear Dockerfile del frontend si se despliega como contenedor.
- [ ] Crear docker-compose.yml.
- [x] Configurar migraciones.
- [ ] Configurar copias de seguridad.
- [x] Configurar logs.
- [ ] Configurar monitorización.
- [ ] Preparar despliegue en Azure.
- [ ] Configurar HTTPS y dominio.
- [ ] Preparar procedimiento de recuperación.

---

# 10. Funcionalidades futuras

Estas funcionalidades no son necesarias para la primera versión, pero la arquitectura debe permitir incorporarlas.

- [ ] Aplicación móvil para técnicos.
- [ ] Funcionamiento offline durante las inspecciones.
- [ ] Sincronización de mediciones cuando vuelva la conexión.
- [ ] Adjuntar fotografías a las inspecciones.
- [ ] Generar informes PDF.
- [ ] Exportar resultados a Excel.
- [ ] Generar actas de inspección.
- [ ] Firma digital de inspecciones.
- [ ] Envío automático de informes.
- [ ] Histórico comparativo de obras.
- [ ] Integración con otros sistemas empresariales.

---

# 11. Orden de ejecución recomendado

1. Preparación de la solución y arquitectura.
2. Diseño del modelo de dominio.
3. Configuración de SQL Server y EF Core.
4. Implementación de autenticación y autorización.
5. Desarrollo de la gestión de obras.
6. Desarrollo de portales y manos.
7. Desarrollo de viviendas y habitaciones.
8. Desarrollo del catálogo normativo.
9. Desarrollo de inspecciones y mediciones.
10. Implementación del cálculo de resultados.
11. Desarrollo del dashboard.
12. Desarrollo de estadísticas.
13. Implementación de alertas.
14. Historial y auditoría.
15. Pruebas de integración y seguridad.
16. Despliegue.

## 12. Criterios de finalización del MVP

La primera versión se considerará funcional cuando permita:

- Crear y modificar obras.
- Crear y modificar portales.
- Configurar manos y escaleras.
- Crear viviendas y definir sus habitaciones.
- Administrar valores normativos.
- Realizar inspecciones.
- Introducir y modificar mediciones.
- Calcular automáticamente si se cumplen los valores mínimos.
- Consultar el estado de las viviendas.
- Consultar las estadísticas de los portales.
- Consultar fechas límite de las obras.
- Conservar el histórico de inspecciones.
- Autenticar usuarios y controlar sus permisos.
- Mostrar notificaciones de errores y operaciones satisfactorias.

**Principio de desarrollo:** priorizar la integridad de los datos, la trazabilidad de las mediciones y la posibilidad de modificar los criterios normativos sin alterar los resultados históricos.

# 13. Registro de ejecución del proyecto

Este apartado documenta cronológicamente el desarrollo real del proyecto.

Cada tarea completada deberá quedar registrada indicando qué se ha realizado, cómo se ha implementado y qué archivos se han creado o modificado.

No se marcará ninguna tarea como completada hasta haber comprobado su funcionamiento.

## 13.1. Estado general

| Fase | Descripción                    | Estado    |
| ---- | ------------------------------ | --------- |
| 1    | Preparación del entorno        | Completado |
| 2    | Creación de proyectos .NET     | Completado |
| 3    | Referencias entre proyectos    | Completado |
| 4    | Configuración interna .NET     | Completado |
| 5    | Creación del frontend React    | Completado |
| 6    | Proyectos de pruebas           | Completado |
| 7    | Base de datos y comunicación   | En progreso |
| 8    | Primera funcionalidad completa | Pendiente |

## 13.2. Historial de implementación

### Registro 001 - Definición de arquitectura

**Estado:** Completado (diseño).

**Descripción:**

Se ha definido la arquitectura inicial del proyecto mediante Clean Architecture, con cuatro proyectos backend y una aplicación frontend independiente.

**Decisiones tomadas:**

- Backend desarrollado con .NET 10.
- Frontend desarrollado con React y TypeScript.
- Persistencia mediante Entity Framework Core y SQL Server.
- Arquitectura modular.
- Organización funcional mediante CQRS.
- API REST como medio de comunicación.
- Pruebas unitarias y de integración.

**Modelo funcional definido:**

- Mediciones de admisión y extracción.
- Reglas normativas configurables.
- Cálculo de valores según habitaciones y superficie.
- Distribución de habitaciones heredada desde la mano.
- Posibilidad de personalización individual de viviendas.

**Archivos creados:** Ninguno todavía.

**Pruebas realizadas:** No aplicable.

---

### Registro 002 - Preparación del entorno

**Estado:** Completado.

**Descripción:**

Se verificaron las herramientas de desarrollo y se estableció el flujo Git solicitado: commit inicial en `main`, rama `develop` y rama de tarea independiente, sin avanzar `main`.

**Implementación:**

- .NET SDK 10.0.401, Node.js 24.21.0, npm 11.19.0 y EF Core Tools 10.0.16.
- Se documentó la configuración local con User Secrets y se excluyó `.tools/` del control de versiones.

**Archivos creados o modificados:**

- `.gitignore`.
- `README.md`.
- `.junie/plans/control-mediciones-mvp.md`.

**Pruebas realizadas:**

- Verificación de las versiones instaladas y del historial/ramas Git.

**Decisiones técnicas:**

- No guardar cadenas de conexión ni credenciales en archivos versionados.

---

### Registro 003 - Creación de la solución .NET

**Estado:** Completado (estructura existente, verificada).

**Descripción:**

Se comprobó la solución .NET 10 existente y el sentido de las referencias entre Domain, Application, Persistence y Server.

**Implementación:**

- La solución mantiene los cuatro proyectos backend y los dos proyectos xUnit.
- La solución completa compila y sus pruebas unitarias/de integración se ejecutan correctamente.

**Archivos creados o modificados:**

- `ControlMediciones.sln`.
- `Backend/ControlMediciones.*/*.csproj`.
- `Tests/ControlMediciones.*Tests/*.csproj`.

**Pruebas realizadas:**

- `dotnet test ControlMediciones.sln`.

**Decisiones técnicas:**

- Se conserva la estructura Clean Architecture existente, sin crear servicios independientes.

---

### Registro 004 - Plataforma Code First, seguridad y shell responsive

**Estado:** Parcial; las imágenes y Compose están definidos, pero la verificación en contenedores está bloqueada porque Docker no está instalado.

**Descripción:**

Se preparó la persistencia inicial Code First, la autenticación por cookies y una SPA navegable con rutas protegidas. Este registro no da por completados los CRUD funcionales del backlog.

**Implementación:**

- Se modelaron Obra, Portal, Mano, Vivienda y Habitación con restricciones de dominio y configuración EF Core; se añadió la migración `InitialSchema` para SQL Server e Identity.
- Se configuraron MediatR, FluentValidation, Identity, los roles acordados, limitación de intentos, cookies `HttpOnly`/`Secure`/`SameSite`, CSRF, HTTPS, autorización por defecto y errores globales.
- Se añadieron login/logout, consulta de sesión y endpoints de administración de usuarios limitados al rol Administrador.
- El cliente tiene acceso validado, navegación protegida, shell responsive, cliente HTTP con cookies/CSRF, Tailwind y Vitest/Testing Library.
- Se documentó el arranque local sin guardar secretos; Vite reenvía `/api` y `/health` al servidor HTTPS.
- Se añadieron `Dockerfile` multietapa para API y cliente, `docker-compose.yml`, Nginx y plantillas de entorno sin credenciales.

**Archivos creados o modificados:**

- `Backend/ControlMediciones.Domain/` (entidades y reglas iniciales).
- `Backend/ControlMediciones.Application/` (CQRS, validación y contratos de usuarios).
- `Backend/ControlMediciones.Persistence/` (DbContext, Identity, configuraciones y migración).
- `Backend/ControlMediciones.Server/Program.cs` y `Security/`.
- `Tests/ControlMediciones.UnitTests/` y `Tests/ControlMediciones.IntegrationTests/`.
- `control-mediciones-client/src/`, `vite.config.ts`, `package.json` y `package-lock.json`.
- `README.md` y `.gitignore`.
- `.dockerignore`, `.env.example`, `docker-compose.yml`, `Backend/ControlMediciones.Server/Dockerfile` y `control-mediciones-client/Dockerfile`/`nginx.conf`.

**Pruebas realizadas:**

- `dotnet test ControlMediciones.sln`: 8 pruebas superadas (5 unitarias y 3 de integración).
- `npm --prefix control-mediciones-client run build`, `run lint` y `run test`: correctos; 2 pruebas Vitest superadas.
- `dotnet-ef migrations has-pending-model-changes`: sin cambios pendientes.
- `dotnet list ControlMediciones.sln package --vulnerable --include-transitive`: sin paquetes vulnerables.

**Decisiones técnicas:**

- EF Core Code First es la fuente del esquema; `Database:ApplyMigrations` permite controlar la migración inicial durante el arranque.
- El acceso administrativo inicial requiere credenciales configuradas explícitamente; no se crea una contraseña predeterminada.

**Dependencias o tareas pendientes:**

- La migración no se aplicó contra una base real: no hay una cadena de conexión de desarrollo configurada y `localhost:1433` no acepta conexiones en este entorno.
- `docker` y `docker compose` no están instalados; no se pudieron validar `docker compose config`, los builds ni el arranque de contenedores.
- Las páginas de negocio y sus endpoints CRUD, las pruebas de autorización por rol y la comprobación visual en 360 px quedan para las siguientes entregas.

---

## 13.3. Plantilla para nuevos registros

Para cada nueva tarea completada se utilizará el siguiente formato:

### Registro XXX - Nombre de la tarea

**Estado:** Completado / En progreso / Bloqueado.

**Objetivo:**

**Implementación realizada:**

**Archivos creados:**

-

**Archivos modificados:**

-

**Pruebas realizadas:**

-

**Decisiones técnicas:**

-

**Dependencias o tareas pendientes:**

-

---

## 13.4. Normas de mantenimiento del registro

1. No eliminar registros anteriores.
2. Mantener el orden cronológico.
3. No marcar tareas como completadas sin verificar su funcionamiento.
4. Documentar las decisiones que afecten a la arquitectura.
5. Registrar los cambios realizados en el modelo de datos.
6. Actualizar el estado general cuando una fase finalice.
7. Si se modifica una implementación anterior, documentar el motivo.
8. Mantener el README como referencia principal del estado del proyecto.
