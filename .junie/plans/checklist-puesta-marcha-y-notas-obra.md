---
sessionId: session-261212-091203-1oki
---

# Requisitos

### Objetivo
Añadir al detalle web de cada obra un historial de notas que siga disponible al volver y un checklist guiado para registrar la puesta en marcha del sistema de circulación de aire en cada vivienda.

### Alcance y comportamiento
- Checklist inicial fijo, con estados pendiente/completada por vivienda. Incluirá revisión de equipos y conductos, filtros, entradas y salidas de aire, mandos, funcionamiento/ruidos, comprobación de caudales y entrega.
- Las tareas sugeridas son una guía operativa inicial, no una declaración de cumplimiento normativo.
- Las notas se guardan como entradas independientes de la obra, conservando autor y fecha; se muestran como historial y no reemplazan `Obra.Observaciones`.
- Cualquier usuario autenticado podrá añadir notas. Administración, Supervisión y Técnicos podrán actualizar tareas; Consulta conservará acceso de solo lectura al checklist.
- La funcionalidad se limita a la web; no se amplía la app móvil ni su sincronización offline.

### Criterios de aceptación
- Al volver al detalle de una obra se recuperan las notas anteriores con autor y fecha, y se puede agregar otra sin borrar las existentes.
- Desde una vivienda se consultan y actualizan sus tareas; el estado queda guardado independientemente de las demás viviendas.
- La interfaz muestra estados de carga, error y vacío, y refleja los cambios persistidos.
- Los permisos se aplican tanto en la interfaz como en la API.

# Diseño técnico

### Implementación actual
`Backend/ControlMediciones.Server/Endpoints/WorksEndpoints.cs` agrupa los endpoints REST de obras y viviendas. `Backend/ControlMediciones.Application/Works/ResidentialFeature.cs` y `ResidentialContracts.cs` usan comandos/consultas MediatR, validadores FluentValidation y contratos DTO; `Backend/ControlMediciones.Persistence/Repositories/ResidentialRepository.cs` implementa persistencia EF Core. `ControlMedicionesDbContext` descubre configuraciones de entidad por ensamblado. La base de datos configurada es PostgreSQL.

En web, `control-mediciones-client/src/features/works/WorkDetailPage.tsx` muestra la obra y expande portales y viviendas; usa React Query, `worksApi.ts` y el control de permisos de sesión. `Obra.Actualizar` sustituye `Observaciones`, por lo que las notas históricas deben persistirse aparte. Las pruebas existentes incluyen `ResidentialRepositoryTests.cs`, `WorksEndpointTests.cs` y `WorkDetailPage.test.tsx`.

### Decisiones y cambios propuestos
- Mantener modelos separados: estado de tareas por vivienda e historial de notas por obra; usar definiciones de checklist fijas con claves estables y persistir solo el estado por vivienda.
- Incorporar entidades `TareaPuestaMarcha` y `NotaObra`, configuración EF, conjuntos en `ControlMedicionesDbContext` y migraciones PostgreSQL. Evitar que actualizar una obra modifique o elimine su historial de notas.
- Añadir comandos, consultas, validación y repositorios separados siguiendo los patrones de `ResidentialFeature.cs` y sus contratos. Exponerlos desde `WorksEndpoints.cs`: leer/actualizar el checklist de una vivienda y listar/crear notas de una obra.
- La API obtendrá la identidad del autor desde la sesión autenticada, no desde el cuerpo enviado por el cliente; el historial devolverá autor y fecha. Aplicar escritura de notas a usuarios autenticados y escritura de tareas a Administración, Supervisión y Técnicos.
- Extender `worksApi.ts` y `types.ts`; mostrar el checklist junto a cada vivienda en `WorkDetailPage.tsx` y añadir allí una sección de notas con historial y formulario. Mantener intactas las observaciones existentes de obra.

### Flujo
```mermaid
graph LR
 WEB[Detalle web] --> API[WorksEndpoints]
 API --> APP[Handlers MediatR]
 APP --> TASK[Tareas por vivienda]
 APP --> NOTE[Notas por obra]
 TASK --> DB[(PostgreSQL)]
 NOTE --> DB
 WEB --> CLIENT[worksApi y React Query]
 CLIENT --> API
```

# Pruebas

### Validación
- Pruebas de repositorio/API con persistencia SQLite, siguiendo `ResidentialRepositoryTests.cs`; verificar migraciones y configuración EF para PostgreSQL.
- Pruebas de autorización en el estilo de `WorksEndpointTests.cs`: solo sesiones autenticadas pueden crear notas; Técnicos pueden actualizar tareas; Consulta recibe prohibición al escribir tareas.
- Pruebas web con Vitest y Testing Library, siguiendo `WorkDetailPage.test.tsx`.

### Escenarios clave
- Crear varias notas y comprobar que la primera permanece, que se muestran en orden cronológico inverso y que el autor/fecha corresponden a quien las creó.
- Completar una tarea en una vivienda y comprobar que persiste al recargar y no cambia el estado de otra vivienda.
- Mostrar tareas aún no registradas como pendientes y rechazar claves o viviendas inexistentes.
- Comprobar la visibilidad de los controles según rol, errores de API y revalidación de consultas tras guardar.

# Delivery Steps

### ✓ Step 1: Persistir el checklist de puesta en marcha por vivienda
El backend ofrece y guarda el estado independiente de cada tarea de puesta en marcha para cada vivienda.
- Añadir `TareaPuestaMarcha` y un catálogo fijo de tareas con claves estables en `Backend/ControlMediciones.Domain` y `Backend/ControlMediciones.Application/Works`.
- Implementar contrato y repositorio de checklist, configuración EF y `DbSet` en `ControlMedicionesDbContext`; devolver como pendientes las tareas del catálogo sin estado persistido.
- Exponer lectura y actualización del checklist en `WorksEndpoints.cs`, limitando la escritura a Administración, Supervisión y Técnicos.
- Añadir migración PostgreSQL y pruebas de persistencia/API para estados, aislamiento entre viviendas y permisos.

### ✓ Step 2: Guardar notas históricas de obra en la API
El backend conserva notas sucesivas por obra con autor y fecha sin sobrescribir las observaciones actuales.
- Añadir `NotaObra`, configuración EF y el repositorio/contratos MediatR para consultar y crear notas.
- Ampliar `ControlMedicionesDbContext` y crear la migración PostgreSQL correspondiente.
- Añadir endpoints para listar y crear notas bajo la obra; derivar el autor de la sesión y permitir la creación a cualquier usuario autenticado.
- Probar persistencia de varias notas, orden, autor, fecha y rechazo de sesiones no autenticadas.

### ✓ Step 3: Integrar el checklist en el detalle web de viviendas
El detalle de obra permite revisar y marcar tareas por vivienda, y presenta el estado guardado al volver a cargar.
- Añadir DTOs y métodos de API en `control-mediciones-client/src/features/works/types.ts` y `worksApi.ts`.
- Incorporar el checklist junto a la vivienda en `WorkDetailPage.tsx`, usando las tareas sugeridas de equipos/conductos, filtros, entradas/salidas, mandos, funcionamiento, caudales y entrega.
- Habilitar la actualización solo para Administración, Supervisión y Técnicos; invalidar las consultas de React Query después de guardar.
- Añadir pruebas Vitest para estado pendiente/completada, guardado, carga, errores y permisos.

### ✓ Step 4: Añadir historial de notas al detalle de obra
Los usuarios autenticados pueden añadir notas al detalle y consultar las notas anteriores con autor y fecha.
- Añadir el panel de historial y el formulario de nueva nota en `WorkDetailPage.tsx` o un componente del área `features/works`.
- Conectar listado/creación a los métodos de `worksApi.ts`, mostrar primero las entradas recientes y limpiar el formulario tras guardar con éxito.
- Mantener los controles de notas disponibles para toda sesión autenticada, sin hacer editable el historial previo ni alterar `Obra.Observaciones`.
- Añadir pruebas Vitest para historial, creación, errores de API y actualización de la lista.