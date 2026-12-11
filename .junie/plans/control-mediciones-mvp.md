---
sessionId: session-261211-123914-1och
---

# Requirements

### Objetivo y alcance
Completar todas las tareas pendientes del `README.md`, incluidas las funcionalidades futuras, de modo que ControlMediciones cubra el ciclo de gestión de obras, inspecciones, seguimiento, movilidad offline e implantación en producción. Cada tarea completada se documentará en el registro cronológico del README solo después de comprobarla.

### Funcionalidades incluidas
- Stack y arquitectura: completar la SPA React/TypeScript/Vite (incluidos Tailwind y Mantine), API .NET 10, Clean Architecture, CQRS/MediatR, EF Core 10 con enfoque Code First y migraciones, SQL Server, FluentValidation, Identity, OpenAPI/Swagger, xUnit, Vitest y React Testing Library; respetar las dependencias entre capas y el acceso a datos exclusivamente por API. Para cada funcionalidad, implementar y validar primero dominio, persistencia y API; después conectar su experiencia frontend.
- Gestión: CRUD, filtros, búsqueda y paginación de obras (incluidas fechas límite, cliente y estado), portales, manos/escaleras, viviendas y habitaciones; heredar la configuración de habitaciones y permitir ajustes individuales.
- Normativa e inspecciones: catálogo de puntos, reglas versionadas y vigencias modificables; crear/editar/consultar inspecciones y mediciones; evaluar mínimos y obligatoriedad, registrar resultados y conservar el criterio histórico aplicado.
- Supervisión y trazabilidad: dashboard, estadísticas por obra/portal/fecha/técnico/normativa, comparación histórica de obras, avisos y centro de notificaciones, historial de vivienda/inspección y auditoría con actor, fecha y valores anterior/nuevo.
- Seguridad: usuarios administrados, login/logout, roles Administrador/Supervisor/Técnico/Consulta, permisos en todos los endpoints, cookies seguras, CSRF, HTTPS, secretos, limitación de intentos, manejo global de excepciones y eventos de seguridad.
- Clientes y funciones avanzadas: layout y páginas enumeradas en el README; cliente HTTP centralizado; aplicación móvil de técnicos con cola offline y sincronización; fotografías, informes PDF/Excel y actas, firma digital, envío de informes e integración empresarial.
- Operación: entornos Development/Production, Docker y Compose, migraciones, copias de seguridad y recuperación, logs, monitorización y despliegue Azure con HTTPS/dominio.

### Criterios de aceptación
- Las operaciones del README están implementadas y utilizables de extremo a extremo: endpoints backend con DTOs/validación y pantallas frontend conectadas a esos endpoints; ningún cliente accede directamente a SQL Server.
- Una inspección incompleta nunca es favorable. Los resultados guardan la versión normativa, el mínimo y la unidad aplicados; cambios posteriores de normativa no recalculan inspecciones históricas.
- Los resúmenes diferencian pendientes, incompletas, favorables y desfavorables; las vistas soportan filtros, paginación, carga, error y vacío.
- Las operaciones sensibles son autorizadas y auditables; la cola móvil sincroniza sin duplicar operaciones y gestiona conflictos de forma explícita.
- La aplicación web ofrece todas las páginas y operaciones del README, no solo el armazón visual, y se adapta a móvil y escritorio: los flujos principales son utilizables desde 360 px, sin desbordamiento horizontal accidental ni pérdida de acciones; tablas y formularios se reorganizan para pantallas estrechas. La app móvil dedicada cubre el trabajo offline acordado.
- Las capacidades de despliegue, recuperación y observabilidad quedan documentadas y verificadas; el README refleja el estado real y las pruebas realizadas.

### Flujo Git
- Crear un commit inicial del estado base en `main`, crear `develop` desde ese commit y no avanzar `main` después.
- Cada tarea se desarrolla en una rama propia desde `develop` y se integra en `develop` al terminar; no se integra en `main`.

# Technical Design

### Implementación existente y patrones
- La solución contiene `Backend/ControlMediciones.Domain`, `ControlMediciones.Application`, `ControlMediciones.Persistence` y `ControlMediciones.Server`; las referencias respetan el sentido previsto de Clean Architecture (`Application` sobre `Domain`, `Persistence` sobre ambos y `Server` sobre `Application`/`Persistence`).
- `Backend/ControlMediciones.Server/Program.cs` aún expone el ejemplo `weatherforecast` y OpenAPI; los `Class1.cs` son placeholders.
- `control-mediciones-client/package.json` ya incorpora React/TypeScript, Vite, Mantine, React Router, TanStack Query, React Hook Form y Zod; `control-mediciones-client/src/App.tsx` permanece como plantilla. Tailwind, Vitest y React Testing Library aún deben comprobarse/configurarse según el README.
- `Tests/ControlMediciones.UnitTests` y `Tests/ControlMediciones.IntegrationTests` existen con xUnit, pero sus `UnitTest1.cs` no contienen casos de dominio. No hay implementaciones de negocio análogas; establecerlas siguiendo los límites de proyectos existentes.
- `README.md` es el backlog y registro cronológico de ejecución. Git está en `main` sin commits, con el proyecto sin versionar; `.gitignore` excluye artefactos, dependencias y `.env` locales.

### Decisiones arquitectónicas
- Conservar el monolito modular Clean Architecture + CQRS acordado: `Domain` posee reglas, `Application` coordina commands/queries y puertos, `Persistence` implementa EF Core/SQL Server, `Server` compone servicios y publica REST; web y móvil consumen la misma API.
- Usar EF Core Code First como fuente del esquema: modelar entidades y configuración en C#, generar cambios de base de datos mediante migraciones versionadas y probarlas contra SQL Server; no mantener un esquema paralelo editado manualmente.
- Añadir una app móvil de técnicos con persistencia local/cola de operaciones offline y sincronización contra la API. Definir idempotencia, orden de operaciones y resolución de conflictos antes de sincronizar; la API permanece como autoridad de datos.
- Gestionar tareas de informes, notificaciones y envío de correo mediante procesamiento en segundo plano y abstraer el almacenamiento de fotografías/documentos; no acoplar la lógica de negocio a un proveedor de archivos o nube.
- Mantener reglas normativas versionadas y capturar en cada medición la versión y el mínimo aplicados; las inspecciones incompletas no pueden quedar favorables.
- Aplicar Identity, roles y políticas de autorización en servidor, cookies de sesión seguras y protección CSRF para clientes web; la app móvil usa flujo autenticado adecuado sin almacenar secretos de servidor.

### Flujo de componentes
```mermaid
graph LR
  WEB[React web] -->|HTTPS REST| API[Server API]
  MOBILE[Mobile client] --> LOCAL[Offline queue]
  LOCAL -->|sync| API
  API --> APP[Application CQRS]
  APP --> DOMAIN[Domain rules]
  APP --> PERSIST[Persistence EF Core]
  PERSIST --> DB[(SQL Server)]
  APP --> FILES[File storage port]
  APP --> JOBS[Background jobs]
  JOBS --> REPORTS[Reports and notifications]
  APP --> ERP[ERP adapter]
```

### Dominio, contratos y componentes
- Mantener la jerarquía `Obra → Portal → Mano/Escalera → Vivienda → Habitación → Inspección → Medición`, junto con catálogos de puntos de medición, tipos de habitación y normativa/reglas con vigencia.
- `Obra` incluye cliente, estado y fechas para filtros y plazos; viviendas identificadas por mano/planta/puerta; habitaciones se inicializan según la mano y permiten personalización validada contra inspecciones históricas.
- Inspecciones y mediciones registran usuario/fecha, obligatoriedad, valores, unidades, resultado, versión normativa aplicada y eventos de auditoría con valores anterior/nuevo para modificaciones sensibles.
- Exponer DTOs, commands, queries, validadores y endpoints por módulo funcional; consultas optimizadas suministran paginación, filtros, dashboard, estadísticas e historial.
- En el cliente web, agrupar layout, rutas, formularios, tablas, estados de carga/error y vistas por áreas; centralizar HTTP, cookies/credenciales, errores y caché. Añadir los clientes móviles y adaptadores de sincronización, archivos, informes y ERP sin introducir dependencias externas hacia `Domain`.
- Completar datos operativos para entornos, migraciones, configuración de secretos, backup/restore, logs, monitorización y despliegue; documentar cada entrega verificada en `README.md` sin borrar registros previos.

### Riesgos y mitigaciones
- Duplicados y conflictos en sincronización: cola persistente, operaciones idempotentes, control de versión y resultados explícitos por elemento.
- Cambios de habitaciones o normativa que dañen trazabilidad: conservar snapshots/referencias versionadas y validar contra inspecciones asociadas.
- Exposición de datos/archivos: autorización por operación, validación de carga y descarga, límites de tamaño y almacenamiento fuera de rutas públicas.
- Alcance amplio del README: completar por slices funcionales, con rama por tarea integrada en `develop` y pruebas de aceptación antes de actualizar su estado.

# Testing

### Estrategia de validación
- Completar pruebas xUnit unitarias para entidades/reglas, handlers CQRS y validación; pruebas de integración para repositorios, migraciones Code First, API, integridad, autenticación y permisos.
- Configurar Vitest/React Testing Library para componentes, formularios, rutas, autenticación, notificaciones, mediciones, resultados, accesibilidad básica y layouts en anchos móvil/escritorio.
- Validar flujos web y móvil, sincronización repetible con conflictos, adjuntos, informes y autorizaciones mediante pruebas de integración automatizables.
- Ejecutar pruebas de build y despliegue en contenedores/entornos de prueba, y comprobar restauración de backup, logs, health/monitorización y configuración segura.

### Escenarios de aceptación
- CRUD y filtros de obras/portales/manos/viviendas/habitaciones; herencia y personalización de habitaciones; fechas límite y estadísticas coherentes.
- Inspecciones completas, incompletas, favorables y desfavorables; edición auditable; cambio de versión normativa sin alterar los resultados históricos.
- Autenticación por rol, protección CSRF/cookies, rate limiting, errores globales y rechazo de accesos no autorizados.
- Dashboard y búsquedas por obra, portal, fecha, técnico y normativa; avisos de vencimiento/resultado, notificaciones y generación/envío de informes.
- Uso offline y sincronización idempotente tras recuperar conectividad; adjuntos y firmas vinculados a inspecciones; integración externa aislada por adaptador.
- Comprobar los flujos web principales en viewport móvil (360 px) y escritorio: navegación, formularios, tablas/listados, mediciones, avisos y estados de carga/error sin pérdida de funciones ni overflow accidental.
- Docker Compose y perfiles Development/Production arrancan con configuración documentada; verificación de migraciones, backup/restore, HTTPS y recuperación.

### Calidad continua
En cada etapa comprobar dependencias de proyectos, validación de entrada, rendimiento de consultas, seguridad de endpoints, accesibilidad y diseño responsive; ejecutar las pruebas afectadas antes de registrar la tarea como completada en `README.md`.

# Delivery Steps

### ✓ Step 1: Registrar la base y preparar el flujo `develop`
El estado inicial queda versionado en `main` y `develop` queda creado desde ese commit, listo para recibir tareas.
- Revisar los archivos incluidos y excluir secretos, `.env` locales, dependencias y artefactos según `.gitignore`.
- Crear el commit inicial en `main` y crear `develop` desde él; no modificar `main` posteriormente.
- Ejecutar cada entrega restante en una rama de tarea independiente creada desde `develop` e integrarla en `develop` al completar sus comprobaciones.

### ! Step 2: Preparar plataforma Code First, seguridad y shell responsive
La solución dispone de persistencia SQL Server gestionada por migraciones, API protegida y una SPA navegable que constituye la base de las páginas funcionales.
- Configurar dependencias y límites Clean Architecture en `Backend/ControlMediciones.*`, CQRS/MediatR, FluentValidation, EF Core 10, SQL Server y OpenAPI en `Backend/ControlMediciones.Server/Program.cs`.
- Definir entidades iniciales en `Backend/ControlMediciones.Domain`; crear `DbContext`, configuraciones EF y migraciones Code First en `Backend/ControlMediciones.Persistence`; validar creación y actualización de la base sin mantener un esquema manual paralelo.
- Integrar Identity, login/logout, administración de usuarios, roles Administrador/Supervisor/Técnico/Consulta, políticas y protección de endpoints; configurar cookies seguras, CSRF, HTTPS, secretos, limitación de intentos, manejo global de excepciones y logs de seguridad.
- Completar el stack frontend definido por `README.md`, incluidos Tailwind, Vitest y React Testing Library; crear el cliente HTTP centralizado, layout mobile-first, navegación, componentes compartidos y estados de carga/error. La SPA tendrá una base responsive comprobable y las funcionalidades posteriores se conectarán a sus endpoints.
- Ampliar xUnit en `Tests/ControlMediciones.UnitTests` y `Tests/ControlMediciones.IntegrationTests`; añadir Dockerfiles y `docker-compose.yml`, configurar Development/Production y validar compilación, arranque, migración, autenticación y pruebas en móvil/escritorio.

### ! Step 3: Entregar gestión backend y frontend de obras y viviendas
La API y la web permiten administrar obras, portales, manos, viviendas y habitaciones de forma persistida y responsive.
- Primero implementar en backend entidades, restricciones, configuraciones EF Code First, repositorios/puertos, commands, queries, validadores y endpoints REST de obras, portales, manos/escaleras, viviendas y habitaciones; probar reglas, persistencia, filtros y paginación.
- Añadir datos y operaciones de obra (cliente, estado, fechas y observaciones), plazos, filtros; CRUD de portales/manos y estadísticas de portal.
- Crear viviendas por mano/obra con planta, puerta y estado; heredar habitaciones predeterminadas, permitir personalización individual y validar cambios frente a inspecciones existentes.
- Después conectar la web: listado, alta, detalle y edición de obras; portales; manos/escaleras; viviendas y habitaciones, adaptando tablas/formularios a móvil y verificando los flujos de interfaz.

### ! Step 4: Implementar backend y frontend de normativa, inspecciones y mediciones
Los técnicos registran y corrigen mediciones desde una experiencia responsive, con resultado verificable, historial y regla normativa preservada.
- Primero implementar en backend catálogos de puntos/tipos de habitación, entidades y versionado de normativa, vigencias, comandos, consultas, validadores, persistencia y endpoints de inspecciones/mediciones vinculadas a usuario y vivienda.
- Calcular automáticamente resultados y requisitos obligatorios; bloquear el estado favorable de inspecciones incompletas y guardar versión, mínimo y unidad aplicados.
- Registrar auditoría con actor, fecha y valores anteriores/nuevos; probar reglas, seguridad, concurrencia, integridad y conservación histórica.
- Después crear las pantallas de administración normativa, registro dinámico de inspección, edición de mediciones y consulta de historiales de vivienda/inspección; adaptar formularios a móvil y comprobar los flujos con pruebas frontend.

### ! Step 5: Entregar seguimiento, analítica, notificaciones e informes
La API produce resúmenes trazables y la web permite supervisar avance, avisos e informes desde móvil o escritorio.
- Primero implementar queries/servicios backend para dashboard, conteos por estado, fechas límite, estadísticas por obra, portal, fecha, técnico y normativa, y comparación histórica de obras; validar agregados, permisos y rendimiento.
- Añadir notificaciones de éxito/error/validación, resultados desfavorables y obras próximas o vencidas; crear persistencia/centro de notificaciones y envío de correo.
- Generar informes PDF, exportaciones Excel y actas de inspección; procesar tareas asíncronas y validar contenidos/permisos con pruebas.
- Después conectar dashboard, gráficos, filtros, centro de notificaciones e informes en la web responsive, incluyendo estados de carga/error/vacío y pruebas de viewport.

### ! Step 6: Incorporar movilidad offline, adjuntos y firma
Los técnicos pueden registrar inspecciones sin conexión, sincronizarlas de forma segura y asociar fotografías y firmas.
- Implementar en backend contratos de sincronización, claves de idempotencia, control de versiones y resolución explícita de conflictos.
- Crear la aplicación móvil de técnicos con persistencia local y cola offline; sincronizar con la misma API sin duplicar operaciones ni perder trazabilidad.
- Añadir fotografías y firmas digitales asociadas a inspecciones, con almacenamiento protegido y control de permisos.
- Probar sincronización repetible, recuperación de conexión, duplicados, conflictos, adjuntos y firmas; documentar en el `README.md` únicamente las capacidades verificadas.

### * Step 7: Completar integraciones y operación de producción
Las integraciones externas y el despliegue quedan aislados, configurables, observables y recuperables.
- Implementar la integración empresarial indicada en el README mediante adaptadores/contratos backend, con autorización, trazabilidad y pruebas de integración sin acoplar el dominio a un proveedor.
- Completar configuración Development/Production, contenedores, migraciones Code First, despliegue Azure, HTTPS/dominio, logs y monitorización.
- Automatizar copias de seguridad y verificar restauración y recuperación; documentar configuración, secretos y operación segura.
- Ejecutar pruebas de integración y seguridad, rendimiento y escenarios end-to-end; registrar en el README únicamente las tareas verificadas y mantener cada tarea en su rama integrada en `develop`.