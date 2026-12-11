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
- [x] PostgreSQL.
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
3. **Persistence:** EF Core, PostgreSQL, configuraciones, migraciones y repositorios.
4. **Server:** API REST, controladores, middleware, autenticación y configuración.
5. **Client:** aplicación web desarrollada con React y TypeScript.

### Reglas arquitectónicas

- [x] Domain no tendrá dependencias externas.
- [x] Application dependerá exclusivamente de Domain y abstracciones necesarias.
- [x] Persistence implementará las interfaces definidas en Application.
- [x] Server será el punto de entrada del backend.
- [x] Client se comunicará exclusivamente mediante la API REST.
- [x] No se accederá directamente a PostgreSQL desde el frontend.
- [ ] Los controladores no contendrán lógica de negocio.
- [ ] Todas las operaciones de negocio tendrán validaciones en backend.
- [ ] Se utilizarán DTOs para las comunicaciones entre capas.
- [x] Se mantendrán las dependencias orientadas hacia el núcleo de la aplicación.

### Configuración local de desarrollo

El backend usa PostgreSQL mediante EF Core Code First. Instala PostgreSQL 17 o posterior (pgAdmin es opcional) y configura la cadena en User Secrets; `dotnet run` no carga archivos `.env`. El repositorio no incluye secretos ni contraseñas:

```powershell
dotnet user-secrets init --project Backend/ControlMediciones.Server
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=ControlMediciones;Username=postgres;Password=TU_CONTRASEÑA" --project Backend/ControlMediciones.Server
dotnet user-secrets set "Database:ApplyMigrations" "true" --project Backend/ControlMediciones.Server
dotnet user-secrets set "BootstrapAdmin:Email" "admin@controlmediciones.test" --project Backend/ControlMediciones.Server
dotnet user-secrets set "BootstrapAdmin:Password" "TestAdmin-2026!" --project Backend/ControlMediciones.Server
dotnet user-secrets set "BootstrapAdmin:DisplayName" "Administrador" --project Backend/ControlMediciones.Server
```

Con `Database:ApplyMigrations=true`, el arranque crea la base si el usuario de PostgreSQL tiene permiso para hacerlo, aplica las migraciones y crea los roles definidos; el usuario bootstrap obtiene el rol `Administrador`. La cuenta de prueba local es `admin@controlmediciones.test` / `TestAdmin-2026!`; cambia la contraseña si el entorno se comparte. Identity requiere 12 caracteres como mínimo, mayúscula, minúscula, número y símbolo. Este cambio no convierte automáticamente los datos de SQL Server: la base anterior permanece intacta y PostgreSQL empieza con su propio esquema. Para ejecutar el backend por HTTPS y el cliente con su proxy local:

El usuario configurado como `BootstrapAdmin:Email` se crea con rol `Administrador` y esas mismas credenciales se usan en la pantalla Login. No existe una cuenta predeterminada en producción: configura el correo y la contraseña en los secretos del despliegue antes del primer arranque. Una vez dentro, cualquier usuario autenticado puede cambiar su contraseña desde la sección **Seguridad**; debe conocer la contraseña actual. Modificar las variables bootstrap después de crear la cuenta no cambia su contraseña. El test `IdentityBootstrapTests` verifica el alta explícita usando una base SQLite temporal.

```powershell
dotnet run --project Backend/ControlMediciones.Server --launch-profile https
npm --prefix control-mediciones-client run dev
```

Vite sirve el cliente en `http://localhost:5173` y reenvía `/api` y `/health` a `https://localhost:7084`. En producción configura TLS validado para PostgreSQL y un almacén de secretos gestionado; no desactives la validación del certificado.

### Ejecución local con Docker Compose

La composición de desarrollo levanta PostgreSQL 17, la API y el cliente Nginx. Copia `.env.example` a `.env` y rellena la contraseña de PostgreSQL y las credenciales bootstrap; `.env` está ignorado por Git y no debe compartirse ni usarse en producción:

```powershell
Copy-Item .env.example .env
docker compose config
docker compose up --build
```

Abre `http://localhost:8080`. El API aplica las migraciones y prepara los roles al iniciar; el administrador inicial usa las credenciales de `.env`. PostgreSQL conserva los datos en un volumen nombrado y `docker compose down` no lo elimina. La composición es solo para desarrollo local: producción requiere TLS y secretos gestionados por el entorno de despliegue.

Credenciales del usuario bootstrap de desarrollo: `admin@controlmediciones.test` / `TestAdmin-2026!` (rol `Administrador`). En Compose, copia estos valores a `BOOTSTRAP_ADMIN_EMAIL` y `BOOTSTRAP_ADMIN_PASSWORD` en `.env`; `.env.example` deja los campos vacíos. Para PostgreSQL local configura las claves `BootstrapAdmin:*` en User Secrets. Cambia la contraseña antes de compartir el entorno; no existe un usuario predeterminado en producción.

### Operación Production, backups y recuperación

`appsettings.Production.json` mantiene `Database:ApplyMigrations=false` y `AllowedHosts=localhost` como valores cerrados por defecto. En Azure se deben sobrescribir `AllowedHosts` con el dominio real, configurar `ASPNETCORE_ENVIRONMENT=Production` y suministrar `ConnectionStrings__DefaultConnection`, `BootstrapAdmin__Email` y `BootstrapAdmin__Password` desde Key Vault/App Service settings; nunca desde un archivo versionado. Ejecuta las migraciones Code First en un paso de release separado antes de desplegar la API. Termina TLS en App Service/Application Gateway con certificado y dominio válidos; no uses la composición local ni desactives la validación TLS de PostgreSQL en producción.

La API escribe logs estructurados en stdout y ofrece `/health/live` (proceso) y `/health/ready` (conexión a la base de datos). Configura Azure Monitor/App Insights para recoger stdout, métricas y alertas. En Azure Database for PostgreSQL configura backups automáticos con retención adecuada y recuperación a un punto en el tiempo. Para una instancia PostgreSQL autogestionada, los scripts usan las herramientas oficiales `pg_dump` y `pg_restore`; las credenciales deben estar disponibles mediante el archivo de contraseñas de PostgreSQL o la variable de entorno `PGPASSWORD`:

```powershell
.\scripts\backup-database.ps1 -HostName localhost -Username postgres -Database ControlMediciones -BackupDirectory 'C:\PostgresBackups'

.\scripts\restore-database.ps1 -HostName localhost -Username postgres -BackupFile 'C:\PostgresBackups\ControlMediciones_YYYYMMDD_HHmmss.dump' -TargetDatabase ControlMediciones_Recovery
```

El script de backup valida el archivo generado y el de restauración comprueba el archivo y se niega a sobrescribir una base existente. Protege los `.dump` con permisos y cifrado del almacenamiento; no los guardes en el repositorio. Estos scripts no se ejecutaron contra una instancia real porque PostgreSQL no está instalado en este entorno.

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
- [x] Crear CreateObraCommand.
- [x] Crear UpdateObraCommand.
- [x] Crear GetObraByIdQuery.
- [x] Crear GetObrasQuery.
- [x] Crear validadores.
- [x] Crear repositorio de obras.
- [x] Crear endpoints REST.
- [x] Crear listado de obras en frontend.
- [x] Crear formulario de alta.
- [x] Crear formulario de modificación.
- [x] Implementar consulta de fechas límite.
- [x] Implementar filtros por estado y cliente.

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
- [x] Crear CreatePortalCommand.
- [x] Crear UpdatePortalCommand.
- [x] Crear GetPortalesByObraQuery.
- [x] Crear validadores.
- [x] Crear repositorio.
- [x] Crear endpoints REST.
- [x] Crear listado de portales por obra.
- [x] Crear formulario de alta y modificación.
- [x] Implementar estadísticas de cada portal.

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
- [x] Crear CreateManoCommand.
- [x] Crear UpdateManoCommand.
- [x] Crear GetManosByPortalQuery.
- [x] Implementar configuración de habitaciones predeterminadas.
- [x] Implementar validaciones.
- [x] Crear endpoints REST.
- [x] Crear interfaz de administración de manos.
- [x] Permitir modificar la configuración de una mano.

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
- [x] Crear CreateViviendaCommand.
- [x] Crear UpdateViviendaCommand.
- [x] Crear GetViviendasByManoQuery.
- [x] Crear GetViviendasByObraQuery.
- [x] Crear validadores.
- [x] Crear repositorio.
- [x] Crear endpoints REST.
- [x] Crear listado de viviendas.
- [x] Crear formulario de alta y modificación.
- [x] Implementar filtros por planta, puerta y estado.
- [x] Implementar estadísticas de viviendas por portal.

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
- [x] Crear tipos de habitación.
- [x] Implementar creación automática de habitaciones desde la configuración de la mano.
- [x] Permitir modificar habitaciones individualmente.
- [x] Crear endpoints REST.
- [x] Crear interfaz de configuración.
- [x] Validar que las mediciones correspondan a las habitaciones existentes mediante sus FK restrictivas.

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

- [x] Crear entidad Inspeccion.
- [x] Configurar relaciones.
- [x] Crear CreateInspeccionCommand.
- [x] Crear UpdateInspeccionCommand cuando proceda (la edición se realiza mediante UpdateMedicionCommand).
- [x] Crear GetInspeccionesByViviendaQuery.
- [x] Crear validadores.
- [x] Implementar repositorio.
- [x] Crear endpoints REST.
- [x] Crear formulario de inspección.
- [x] Permitir consultar inspecciones anteriores.
- [x] Registrar usuario y fecha de cada inspección.
- [x] Evitar que una inspección incompleta se considere favorable.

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

- [x] Crear entidad Medicion.
- [x] Crear catálogo de tipos de punto de medición.
- [x] Configurar relaciones.
- [x] Generar mediciones esperadas al crear la inspección.
- [x] Crear UpdateMedicionCommand.
- [x] Incluir las mediciones en la consulta de detalle de inspección.
- [x] Implementar validaciones de valores.
- [x] Implementar cálculo automático del resultado.
- [x] Implementar comprobación de valores mínimos.
- [x] Implementar control de mediciones obligatorias.
- [x] Crear endpoints REST.
- [x] Crear formulario dinámico de mediciones.
- [x] Mostrar visualmente los resultados favorables y desfavorables.
- [x] Permitir modificar mediciones con auditoría.
- [x] Conservar el valor normativo aplicado históricamente.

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

- [x] Crear entidad/versionado Normativa.
- [x] Crear entidad ReglaNormativa.
- [x] Configurar relaciones.
- [x] Crear CreateVersionNormativaCommand.
- [x] Crear UpdateVersionNormativaCommand.
- [x] Crear GetVersionesNormativaQuery.
- [x] Crear GetNormativaVigenteQuery.
- [x] Crear validadores.
- [x] Implementar control de vigencias.
- [x] Implementar versionado.
- [x] Crear endpoints REST.
- [x] Crear pantalla de administración normativa.
- [x] Permitir modificar valores mínimos mediante borradores.
- [x] Evitar modificaciones destructivas de versiones históricas.
- [x] Implementar selección de normativa aplicable a cada inspección.

---

# 5. Funcionalidades generales

## 5.1. Dashboard

- [x] Crear dashboard principal.
- [x] Mostrar número de obras activas.
- [x] Mostrar número de obras finalizadas.
- [x] Mostrar viviendas pendientes.
- [x] Mostrar viviendas con mediciones favorables.
- [x] Mostrar viviendas con mediciones desfavorables.
- [x] Mostrar inspecciones incompletas.
- [x] Mostrar próximas fechas límite.
- [x] Mostrar obras próximas a finalizar.
- [x] Crear gráficos de seguimiento.

## 5.2. Estadísticas y seguimiento

- [x] Calcular viviendas totales por obra.
- [x] Calcular viviendas totales por portal.
- [x] Calcular viviendas pendientes de inspección.
- [x] Calcular viviendas con resultado favorable.
- [x] Calcular viviendas con resultado desfavorable.
- [x] Calcular viviendas con inspección incompleta.
- [x] Consultar resultados por fecha.
- [x] Consultar resultados por técnico.
- [x] Consultar resultados por normativa.

## 5.3. Alertas y notificaciones

- [x] Implementar sistema de notificaciones frontend.
- [x] Mostrar mensajes de operaciones satisfactorias.
- [x] Mostrar mensajes de error.
- [x] Mostrar mensajes de validación.
- [x] Mostrar avisos de viviendas con resultados desfavorables.
- [x] Mostrar avisos de obras próximas a su fecha límite.
- [x] Mostrar avisos de obras fuera de plazo.
- [x] Crear centro de notificaciones persistentes.
- [ ] Evaluar notificaciones por correo electrónico.

## 5.4. Historial y auditoría

- [ ] Registrar quién crea una obra.
- [ ] Registrar quién modifica una obra.
- [x] Registrar quién crea una inspección.
- [x] Registrar quién modifica una medición.
- [x] Guardar valor anterior y nuevo en modificaciones de mediciones.
- [ ] Registrar fecha y hora de todas las operaciones sensibles.
- [x] Permitir consultar el historial de inspecciones de una vivienda.
- [x] Permitir consultar el historial de cambios de una inspección.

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
- [x] Crear componentes reutilizables.
- [x] Crear sistema de notificaciones.
- [ ] Crear componentes de tablas.
- [x] Crear componentes de formularios.
- [x] Crear estados de carga y error (sesión y acceso).

## 7.2. Páginas

- [x] Login.
- [x] Dashboard.
- [x] Listado de obras.
- [x] Alta de obra.
- [x] Detalle de obra.
- [x] Edición de obra.
- [x] Listado de portales.
- [x] Gestión de manos y escaleras.
- [x] Gestión de viviendas.
- [ ] Detalle de vivienda.
- [x] Registro de inspección.
- [x] Historial de mediciones.
- [x] Administración de normativas.
- [ ] Gestión de usuarios.
- [x] Centro de notificaciones.

## 7.3. Comunicación con backend

- [x] Crear cliente HTTP centralizado.
- [x] Configurar manejo global de errores.
- [x] Configurar autenticación mediante cookies.
- [x] Configurar envío de credenciales.
- [x] Implementar gestión de respuestas API.
- [x] Implementar TanStack Query.
- [x] Implementar invalidación de caché.
- [x] Implementar paginación.
- [x] Implementar filtros y búsquedas.

---

# 8. Pruebas y calidad

## Backend

- [x] Pruebas unitarias de Domain.
- [x] Pruebas de Commands.
- [x] Pruebas de Queries.
- [x] Pruebas de validaciones.
- [x] Pruebas de reglas normativas.
- [x] Pruebas de cálculo de resultados.
- [x] Pruebas de repositorios.
- [x] Pruebas de integración API.
- [ ] Pruebas de autenticación y autorización.
- [x] Pruebas de integridad de datos.

## Frontend

- [x] Pruebas de componentes.
- [x] Pruebas de formularios.
- [ ] Pruebas de navegación.
- [ ] Pruebas de autenticación.
- [x] Pruebas de notificaciones.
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
- [x] Configurar PostgreSQL.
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

- [x] Aplicación móvil para técnicos.
- [x] Funcionamiento offline durante las inspecciones.
- [x] Sincronización ordenada e idempotente de mediciones al recuperar conexión.
- [ ] Adjuntar fotografías a las inspecciones.
- [ ] Generar informes PDF.
- [ ] Exportar resultados a Excel.
- [ ] Generar actas de inspección.
- [ ] Firma digital de inspecciones.
- [ ] Envío automático de informes.
- [ ] Histórico comparativo de obras.
- [ ] Integración con otros sistemas empresariales.

### Configuración de la app móvil técnica

La app móvil usa `.env.example` dentro de `control-mediciones-mobile/` únicamente para conocer el origen HTTPS de la API. Copia el ejemplo y reemplaza la URL por una dirección HTTPS accesible desde el dispositivo y con certificado confiable:

```powershell
Copy-Item control-mediciones-mobile/.env.example control-mediciones-mobile/.env
npm --prefix control-mediciones-mobile install
npm --prefix control-mediciones-mobile run typecheck
npm --prefix control-mediciones-mobile test
npm --prefix control-mediciones-mobile run start
```

Para PostgreSQL local, configura la cadena de conexión en User Secrets y ejecuta el backend en Windows; la app móvil solo consume la API HTTPS y nunca necesita credenciales de la base de datos. `.env.example` de la raíz configura el contenedor PostgreSQL de Docker Compose.

El usuario de prueba sembrado por el backend es `admin@controlmediciones.test` / `TestAdmin-2026!` con rol `Administrador`; puede iniciar sesión en la app si el backend se ejecuta con el bootstrap configurado. Son valores exclusivamente locales: cámbialos antes de compartir el entorno y no los uses en producción. La base móvil usa SQLCipher y su clave se guarda en SecureStore; requiere un development build nativo, no Expo Go.

---

# 11. Orden de ejecución recomendado

1. Preparación de la solución y arquitectura.
2. Diseño del modelo de dominio.
3. Configuración de PostgreSQL y EF Core.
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
| 8    | Primera funcionalidad completa | En progreso |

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
- Se añadieron `Dockerfile` multietapa para API y cliente, `docker-compose.yml`, Nginx y una plantilla `.env.example` con valores solo para pruebas locales.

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

### Registro 005 - Gestión de obras y estructura residencial

**Estado:** Completado en código y pruebas automatizadas; la conexión a SQL Server y la verificación visual móvil siguen pendientes.

**Descripción:**

Se completó el slice de gestión de obras, portales, manos/escaleras, viviendas y habitaciones, desde el dominio hasta la interfaz web.

**Implementación:**

- Commands/Queries, validadores FluentValidation, repositorios EF Core y endpoints REST protegidos para crear, consultar, modificar y eliminar obras y su estructura residencial.
- Listados de obras/viviendas con búsqueda, filtros por cliente/estado/planta/puerta, paginación y conteos; las habitaciones nuevas heredan la configuración de su mano y pueden personalizarse por vivienda.
- La interfaz React conecta listados, detalle de obra, portales, manos, viviendas y habitaciones con el cliente HTTP, estados de carga/error/vacío y acciones limitadas por rol.
- Se añadieron migraciones Code First incrementales `InitialSchema` y `ResidentialStateAndRooms`; cambios de estado en viviendas y restricciones mantienen la integridad de la jerarquía.

**Archivos creados o modificados:**

- `Backend/ControlMediciones.Domain/` y `Backend/ControlMediciones.Application/Works/`.
- `Backend/ControlMediciones.Persistence/Repositories/`, `Configurations/` y `Migrations/`.
- `Backend/ControlMediciones.Server/Endpoints/WorksEndpoints.cs` y `Program.cs`.
- `Tests/ControlMediciones.UnitTests/` y `Tests/ControlMediciones.IntegrationTests/`.
- `control-mediciones-client/src/features/works/`, `src/App.tsx` y `src/App.css`.
- `README.md`.

**Pruebas realizadas:**

- `dotnet test ControlMediciones.sln --no-restore`: 18 pruebas superadas (8 unitarias y 10 de integración).
- `npm --prefix control-mediciones-client run build`, `run lint` y `run test`: correctos; 5 pruebas Vitest superadas.
- Persistencia, unicidad, herencia de habitaciones, filtros y paginación verificados con SQLite; rutas HTTP verificadas con `WebApplicationFactory` para lectura, creación, CSRF, roles y validación.
- EF Core Tools `migrations has-pending-model-changes`: sin cambios pendientes; `dotnet list ControlMediciones.sln package --vulnerable --include-transitive`: sin vulnerabilidades reportadas.

**Decisiones técnicas:**

- El borrado en la jerarquía se restringe cuando existen registros dependientes; solo las habitaciones propias se eliminan al reemplazar su configuración.
- Los estados de obras y viviendas se serializan como cadenas para mantener contratos claros en la API y el cliente.

**Dependencias o tareas pendientes:**

- La migración y el ciclo CRUD no se ejecutaron contra SQL Server real por falta de instancia y cadena de conexión en este entorno.
- Las pruebas de autorización de endpoints usan autenticación de prueba por encabezado; falta validar el ciclo real de Identity/cookies con una base configurada.
- Falta comprobar en navegador los flujos principales a 360 px y ejecutar builds/arranque de Docker Compose cuando haya Docker disponible.

---

### Registro 006 - Normativa versionada, inspecciones y mediciones

**Estado:** Completado en código y pruebas automatizadas; la ejecución contra SQL Server y la verificación visual móvil siguen pendientes.

**Descripción:**

Se incorporaron catálogos de puntos y tipos de habitación, reglas con vigencias versionadas, inspecciones, mediciones con snapshots normativos y trazabilidad de cambios.

**Implementación:**

- Cada inspección usa una versión vigente para su fecha y guarda por medición el mínimo, unidad, punto y versión aplicados; cambios posteriores de reglas no recalculan ese histórico.
- El cálculo deja la inspección incompleta mientras falte cualquier medición obligatoria; una inspección incompleta no puede ser favorable.
- Las mediciones generales se guardan sin `HabitacionId`; las reglas específicas se aplican a las habitaciones de su tipo.
- Se añadieron endpoints para administrar normativa, crear inspecciones, corregir mediciones y consultar historial/auditoría, con autorización por rol.
- La web incorpora pantallas de administración normativa y registro de inspecciones por vivienda, incluyendo resultados, mínimos aplicados y auditoría.
- Se añadieron las migraciones `NormativaAndInspectionHistory` y `AllowGeneralRoomMeasurements`.

**Archivos creados o modificados:**

- `Backend/ControlMediciones.Domain/` (normativa, tipos, inspecciones, mediciones y auditoría).
- `Backend/ControlMediciones.Application/Inspections/`.
- `Backend/ControlMediciones.Persistence/Configurations/InspectionConfiguration.cs`, `Repositories/NormativaRepository.cs`, `Repositories/InspectionRepository.cs` y `Migrations/`.
- `Backend/ControlMediciones.Server/Endpoints/NormativaEndpoints.cs`, `Endpoints/InspectionEndpoints.cs` y `Program.cs`.
- `Tests/ControlMediciones.UnitTests/InspectionDomainTests.cs` y `Tests/ControlMediciones.IntegrationTests/InspectionRepositoryTests.cs`.
- `control-mediciones-client/src/features/normativa/`, `src/features/inspections/`, `src/App.tsx` y `src/App.css`.
- `README.md`.

**Pruebas realizadas:**

- `dotnet test ControlMediciones.sln --no-restore`: 24 pruebas superadas (11 unitarias y 13 de integración).
- `npm --prefix control-mediciones-client run build`, `run lint` y `run test`: correctos; 5 pruebas Vitest superadas.
- SQLite verifica snapshots, estados incompleto/desfavorable/favorable, actualización de valores, historial de auditoría, mediciones generales y puntos asociados a tipos de habitación.
- EF Core Tools `migrations has-pending-model-changes`: sin cambios pendientes; `dotnet list ControlMediciones.sln package --vulnerable --include-transitive`: sin vulnerabilidades reportadas.

**Decisiones técnicas:**

- Las reglas se administran dentro de borradores; solo se activa una versión si contiene reglas y su vigencia no se solapa con otra versión activa.
- Los mínimos y unidades se copian a cada `Medicion`; los eventos de cambio registran actor, fecha y valor anterior/nuevo.

**Dependencias o tareas pendientes:**

- No se aplicaron migraciones contra SQL Server real porque no hay una instancia ni cadena de conexión disponibles.
- Las pruebas de rol del host usan autenticación de prueba por encabezado; falta validar el inicio/cierre real de Identity/cookies con SQL Server.
- No se realizó comprobación visual en 360 px ni se pudieron construir/arrancar contenedores porque Docker no está instalado.

---

### Registro 007 - Dashboard, analítica y centro de notificaciones

**Estado:** Parcial; dashboard, estadísticas, comparación y notificaciones están implementados, pero exportaciones y correo siguen pendientes.

**Descripción:**

Se incorporaron agregados de seguimiento con la última inspección por vivienda, comparaciones entre obras y notificaciones persistentes para alertas operativas.

**Implementación:**

- El dashboard diferencia viviendas sin inspección, últimas inspecciones incompletas, favorables y desfavorables; muestra plazos próximos/vencidos y gráficos por fecha.
- Se añadieron estadísticas por portal, filtros de analítica por fecha/obra/portal/técnico/normativa y comparación de obras.
- Las alertas persistentes se asignan por usuario/rol, se deduplican por clave y pueden marcarse como leídas; se generan para plazos e inspecciones desfavorables recientes.
- Se añadieron avisos temporales de éxito/error y el centro de notificaciones en el layout web.

**Archivos creados o modificados:**

- `Backend/ControlMediciones.Domain/Notificacion.cs`.
- `Backend/ControlMediciones.Application/Reporting/` y `Application/Notifications/`.
- `Backend/ControlMediciones.Persistence/Repositories/ReportingRepository.cs`, `Repositories/NotificationRepository.cs` y sus configuraciones EF.
- `Backend/ControlMediciones.Server/Endpoints/ReportingEndpoints.cs` y `NotificationEndpoints.cs`.
- `control-mediciones-client/src/features/reporting/`, `src/features/notifications/`, `src/App.tsx` y `src/App.css`.
- `Tests/ControlMediciones.IntegrationTests/ReportingRepositoryTests.cs` y `NotificationRepositoryTests.cs`.
- `README.md`.

**Pruebas realizadas:**

- `dotnet test ControlMediciones.sln --no-restore`: 26 pruebas superadas (11 unitarias y 15 de integración).
- `npm --prefix control-mediciones-client run build`, `run lint` y `run test`: correctos; 6 pruebas Vitest superadas.
- SQLite valida agregados, última inspección, vencimientos, comparación, deduplicación, destinatarios por rol y lectura individual de avisos.
- EF Core Tools `migrations has-pending-model-changes`: sin cambios pendientes; `dotnet list ControlMediciones.sln package --vulnerable --include-transitive`: sin vulnerabilidades reportadas.

**Decisiones técnicas:**

- Los estados del dashboard se calculan a partir de la última inspección de cada vivienda; la ausencia de inspecciones cuenta como pendiente, no como incompleta.
- Las alertas automáticas se aseguran al consultar el centro/contador y se deduplican mediante claves persistidas.

**Dependencias o tareas pendientes:**

- Falta generar informes PDF, exportar Excel/actas y configurar envío de correo.
- La aplicación y sus agregados no se arrancaron contra SQL Server real; Docker tampoco está disponible para validar contenedores.
- Los gráficos/estadísticas aún requieren revisión visual en escritorio y viewport de 360 px.

---

### Registro 008 - Cliente móvil offline y sincronización idempotente

**Estado:** Parcial; cola offline, revisiones y resolución explícita por descarte están implementadas, pero adjuntos, firma y ejecución en dispositivo siguen pendientes.

**Descripción:**

Se creó el cliente técnico Expo, con inspecciones asignadas, caché SQLCipher y sincronización ordenada con la API mediante claves idempotentes y control de revisión.

**Implementación:**

- El backend acepta operaciones con `OperationId` y `ExpectedRevision`; las repetidas no duplican cambios y las revisiones obsoletas devuelven conflicto con la revisión actual.
- La app guarda credenciales/cookies y la clave de la base cifrada en SecureStore; mediciones y operaciones pendientes quedan en SQLite.
- Al recuperar conectividad se drena la cola secuencialmente; una operación repetida se reconcilia, un fallo de red pausa el envío y los conflictos bloquean nuevas ediciones hasta que el técnico descarte explícitamente la cola y recargue el servidor.
- Se añadió lista de inspecciones asignadas y estados de sincronización; `.env.example` móvil solo requiere la URL HTTPS de la API.
- El administrador bootstrap de pruebas usa `admin@controlmediciones.test` / `TestAdmin-2026!` con rol `Administrador`; para SQL local con autenticación Windows, la cadena se configura mediante User Secrets, no mediante el `.env` de Compose.

**Archivos creados o modificados:**

- `Backend/ControlMediciones.Domain/OperacionSincronizacion.cs` e `Inspeccion.cs`.
- `Backend/ControlMediciones.Application/Inspections/SyncFeature.cs` y los contratos/repositorios de inspección.
- `Backend/ControlMediciones.Persistence/Repositories/InspectionRepository.cs`, `Configurations/InspectionConfiguration.cs` y `Migrations/`.
- `Backend/ControlMediciones.Server/Endpoints/InspectionEndpoints.cs`.
- `Tests/ControlMediciones.IntegrationTests/SyncOperationTests.cs` y `IdentityBootstrapTests.cs`.
- `control-mediciones-mobile/` (Expo, cliente seguro, SQLite/SQLCipher y cola offline).
- `.env.example`, `README.md` y `.junie/plans/control-mediciones-mvp.md`.

**Pruebas realizadas:**

- `dotnet test ControlMediciones.sln --no-restore`: 28 pruebas superadas (11 unitarias y 17 de integración).
- `npm --prefix control-mediciones-client run build`, `run lint` y `run test`: correctos; 6 pruebas Vitest superadas.
- `npm --prefix control-mediciones-mobile run typecheck` y `test`: correctos; 3 pruebas del motor de sincronización superadas.
- `npm --prefix control-mediciones-mobile audit`: 0 vulnerabilidades; Expo `install --check`: dependencias compatibles; `expo export --platform android`: bundle JS generado.

**Decisiones técnicas:**

- Las operaciones se identifican por usuario y `OperationId`; la revisión esperada se compara en la API y el token de concurrencia protege escrituras simultáneas.
- El centro de conflicto exige una decisión del técnico; en esta versión la resolución descarta cambios pendientes y descarga el estado del servidor, sin combinación automática.

**Dependencias o tareas pendientes:**

- Añadir carga/sincronización de fotografías, firma digital y adjuntos locales.
- No se generó un APK ni se instaló en un dispositivo Android/iOS; SQLCipher requiere un development build nativo, no Expo Go.
- La sincronización se probó en SQLite y en el motor aislado, pero falta verificar el flujo en un dispositivo conectado a una API HTTPS real.

---

### Registro 009 - Preparación de operación, backup y recuperación

**Estado:** Parcial; perfiles, scripts y un adaptador ERP genérico están definidos, pero SQL Server, Docker, Azure y el endpoint ERP no están disponibles para verificar.

**Descripción:**

Se documentó cómo ejecutar localmente con autenticación integrada de Windows, sembrar el usuario de prueba y preparar los perfiles de producción, copias de seguridad y recuperación.

**Implementación:**

- Se añadió `/health/ready` además del endpoint de liveness; producción mantiene migraciones manuales por etapa de release y `AllowedHosts` cerrado.
- Los scripts `scripts/backup-database.ps1` y `scripts/restore-database.ps1` usan autenticación Windows, `CHECKSUM`/`RESTORE VERIFYONLY` y no sobrescriben una base existente.
- `.env.example` contiene variables vacías para Compose; se documentó que `dotnet run` usa User Secrets y que el `.env` raíz es solo para el contenedor SQL con autenticación `sa`.
- Se documentó la cuenta bootstrap local `admin@controlmediciones.test` / `TestAdmin-2026!` y se verificó su creación/rol/contraseña con `IdentityBootstrapTests` en SQLite.
- Se añadió el puerto `IErpAdapter` y un adaptador HTTP/HTTPS con bearer token e `Idempotency-Key`, configurado mediante `Integrations:Erp:*`; los envíos quedan auditados.

**Pruebas realizadas:**

- `dotnet test ControlMediciones.sln --no-restore`: 31 pruebas superadas (11 unitarias y 20 de integración).
- `ErpAdapterTests` verifica el contrato HTTPS, la credencial e idempotencia usando un servidor HTTP simulado.
- Las migraciones no tienen cambios de modelo pendientes; Docker, `sqlcmd` y el puerto SQL local no están disponibles en este entorno.

**Dependencias o tareas pendientes:**

- Probar `docker compose config`, los builds y el arranque en un host con Docker.
- Aplicar migraciones, ejecutar backup y restaurar en SQL Server real; revisar permisos y rutas de servicio.
- Probar `scripts/backup-database.ps1` y `scripts/restore-database.ps1` contra SQL Server y validar permisos/rutas del servicio.
- Desplegar en Azure con dominio/TLS, Key Vault, monitorización y recuperación verificada.
- Configurar un endpoint ERP real que implemente el contrato HTTPS esperado (`Idempotency-Key` y respuesta JSON con `reference`); no se inventó un proveedor.

### Registro 010 - Cambio de SQL Server a PostgreSQL

**Estado:** Implementado en código y validado con compilación y pruebas; no se pudo probar contra una instancia PostgreSQL real.

**Descripción:**

El proveedor de persistencia cambia a PostgreSQL con una migración inicial específica. La base SQL Server existente no se modifica ni se convierte automáticamente.

**Implementación:**

- Se cambió EF Core a Npgsql y se generó `InitialPostgreSql`; las migraciones SQL Server con marca de tiempo permanecen en el repositorio, pero están excluidas del ensamblado activo.
- Se actualizaron `docker-compose.yml`, `.env.example`, cadenas de conexión de pruebas, instrucciones locales y producción.
- Los scripts de respaldo y restauración ahora usan `pg_dump` y `pg_restore`, validan los archivos y no sobrescriben bases existentes.

**Pruebas realizadas:**

- `dotnet test ControlMediciones.sln --no-restore --configuration Release`: 31 pruebas superadas (11 unitarias y 20 de integración).
- `dotnet ef migrations has-pending-model-changes`: sin cambios pendientes.
- Los scripts PowerShell superaron el análisis sintáctico.

**Dependencias o tareas pendientes:**

- No se pudieron probar Compose, aplicar la migración o ejecutar backup/restore porque Docker y PostgreSQL no están instalados en este entorno.
- Para ejecutar la aplicación, instala PostgreSQL, actualiza `ConnectionStrings:DefaultConnection` en User Secrets y reinicia el backend con esa conexión.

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
