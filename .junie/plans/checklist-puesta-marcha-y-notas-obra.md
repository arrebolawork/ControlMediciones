---
sessionId: session-261212-091203-1oki
---

# Requisitos

### Objetivo
Permitir crear una obra desde un formulario amplio que defina toda su estructura física y genere automáticamente las viviendas y habitaciones donde se realizarán las inspecciones. Antes de guardar, la interfaz mostrará los totales de estructura y una estimación de puntos de medición según la normativa aplicable.

### Alcance y criterios de aceptación
- La jerarquía persistida será `Obra → Portal → Escalera → Planta → Mano → Vivienda → Habitación`; se podrán configurar varios elementos en cada nivel.
- Cada mano tendrá una composición reutilizable de habitaciones tipadas, con cantidad por tipo normativo. Se generará una vivienda por mano de planta y se clonará esa composición en habitaciones concretas de la vivienda.
- La vista previa mostrará cantidades de portales, escaleras, plantas, manos, viviendas y habitaciones, además de los puntos de medición estimados. La estimación usará las reglas aplicables en la fecha de inicio de obra; si falta esa fecha, usará la fecha actual. Si no hay versión normativa aplicable, indicará que la estimación no está disponible sin impedir el alta.
- El alta creará estructura y obra como una única operación transaccional. No se crearán inspecciones ni mediciones reales: esas seguirán iniciándose desde el flujo actual de técnicos.
- El flujo se mantiene en la web y usa la autorización existente `ManageWorks`; no se amplía la aplicación móvil.
- La migración conservará las viviendas, habitaciones e inspecciones existentes y adaptará los datos a la nueva jerarquía.

### Historias de usuario
- Como gestor de obra, quiero definir portales, escaleras, plantas, manos y tipos de habitación en un solo formulario para evitar crear las viviendas una a una.
- Como gestor, quiero ver los totales y el número estimado de mediciones antes de confirmar para dimensionar el trabajo.
- Como técnico, quiero que cada vivienda generada aparezca en la estructura y siga siendo compatible con el flujo actual de inspección.

# Diseño técnico

### Implementación actual
`Backend/ControlMediciones.Application/Works/ObrasFeature.cs` crea actualmente una obra con datos generales. `WorksEndpoints.cs` y `ResidentialFeature.cs` exponen operaciones separadas para crear portales, manos y viviendas. En el dominio, `Portal` contiene manos, `Mano` depende directamente de un portal y `Vivienda.Planta` es un número; `Vivienda.EstablecerHabitaciones` ya genera habitaciones con tipo opcional. `ResidentialConfiguration.cs` define las relaciones EF y `ResidentialRepository.cs` consulta la jerarquía actual.

`INormativaRepository` ofrece tipos de habitación y versiones normativas aplicables por fecha. `InspectionFeature.cs` crea puntos con las reglas generales una vez por vivienda y las reglas por cada habitación según su tipo; la estimación debe seguir esa misma semántica. En web, `ObraFormModal.tsx` captura solo los datos básicos y `WorksPage.tsx` la usa para crear/editar; `WorkDetailPage.tsx`, `worksApi.ts` y `types.ts` muestran y consultan la estructura. Las pruebas relevantes son `ResidentialRepositoryTests.cs`, `WorksEndpointTests.cs`, `WorksPage.test.tsx` y `WorkDetailPage.test.tsx`.

### Decisiones y cambios propuestos
- Añadir entidades `Escalera` y `Planta`; mover la relación de `Mano` al nivel `Planta` y reemplazar el número de planta directo de `Vivienda` por su pertenencia a una mano de esa planta. Persistir la composición tipada de habitaciones por mano y generar las entidades `Habitacion` mediante el patrón existente de `Vivienda.EstablecerHabitaciones`.
- Crear una migración EF para añadir los nuevos niveles y reconstruir la jerarquía histórica: una escalera predeterminada por portal, plantas a partir de los valores actuales de `Vivienda.Planta`, y manos por planta con las viviendas reasignadas. Mantener identificadores de viviendas y habitaciones para conservar referencias de inspecciones y tareas de puesta en marcha.
- Añadir contratos anidados y comandos/consultas MediatR con validación FluentValidation, siguiendo `ObrasFeature.cs` y `ResidentialFeature.cs`. Un endpoint de previsualización calculará totales y estimación normativa; otro creará la obra completa y toda la estructura en una transacción.
- Calcular la estimación con `INormativaRepository.GetVersionNormativaAplicableAsync`: contar reglas generales por vivienda y reglas específicas por cada habitación tipada, replicando `InspectionFeature.cs`. El resultado será una previsión, no registros de inspección.
- Actualizar los DTOs, repositorios y endpoints residenciales para consultar la jerarquía nueva sin romper las operaciones y las inspecciones existentes. En web, convertir el flujo de creación de `ObraFormModal.tsx` en un formulario amplio y dinámico; conservar el formulario simple para editar datos generales de una obra ya existente.

### Contratos y flujo
- Entrada anidada `CrearObraConEstructuraInput`: datos generales de obra y portales; cada portal contiene escaleras, cada escalera plantas, cada planta manos, y cada mano una composición `{ tipoHabitacionId, cantidad }`.
- `POST /api/obras/estructura/previsualizar` valida la configuración y devuelve los conteos de niveles y el total estimado de puntos de medición.
- `POST /api/obras/estructura` persiste el mismo contrato de entrada en una transacción y devuelve la obra creada con sus totales.

```mermaid
graph LR
 UI[Formulario React] --> API[Endpoints de obras]
 API --> APP[Handlers MediatR]
 APP --> NORM[Normativa por fecha]
 APP --> REPO[Repositorio EF]
 REPO --> DB[(PostgreSQL)]
 DB --> TREE[Portal Escalera Planta Mano Vivienda Habitacion]
 APP --> PREVIEW[Totales y estimacion]
 PREVIEW --> UI
```

# Pruebas

### Validación y escenarios
- Extender pruebas SQLite de `ResidentialRepositoryTests.cs` para verificar la jerarquía, generación de una vivienda por mano y copia de la composición de habitaciones con sus tipos.
- Extender `WorksEndpointTests.cs` para validar permisos `ManageWorks`, validaciones de cantidades y tipos inactivos/inexistentes, estimación con reglas generales y específicas, ausencia de versión normativa y atomicidad ante errores.
- Añadir pruebas web con Vitest y Testing Library para agregar/quitar elementos de cada nivel, actualizar la vista previa, enviar la estructura y mostrar errores sin duplicar obras.
- Verificar la migración con datos preexistentes en varias plantas: conserva viviendas, habitaciones e inspecciones y las agrupa bajo escalera/planta; verificar que el flujo de creación de inspecciones sigue encontrando los tipos de habitación.
- Validar el ejemplo de 1 portal, 1 escalera, 7 plantas y 4 manos por planta: 28 viviendas; comprobar que el total de puntos coincide con las reglas aplicables a las composiciones A/B de dos habitaciones y C/D de tres habitaciones.

# Delivery Steps

### ✓ Step 1: Persistir la jerarquía portal, escalera, planta, mano y vivienda
El modelo y la migración representan la jerarquía física completa y conservan la estructura residencial ya almacenada.
- Añadir entidades y relaciones EF para `Escalera` y `Planta`, asociar `Mano` a `Planta` y conservar `Vivienda` bajo su mano.
- Persistir por mano la composición tipada de habitaciones y actualizar contratos/repositorios residenciales para leer la planta por la nueva relación.
- Crear la migración PostgreSQL que genera una escalera predeterminada por portal, reconstruye plantas desde `Vivienda.Planta`, divide manos históricas por planta y reasigna viviendas manteniendo sus IDs.
- Probar la conversión de datos previos, restricciones de unicidad y lectura de viviendas con sus habitaciones e inspecciones.

### ✓ Step 2: Añadir el alta transaccional y la estimación normativa
La API previsualiza los totales y crea en una única transacción la obra, su estructura y las viviendas con habitaciones tipadas.
- Definir el contrato anidado y validadores MediatR para portales, escaleras, plantas, manos y cantidades/tipos de habitación.
- Implementar la creación del grafo y un endpoint de previsualización que devuelva conteos y estimación de puntos según `INormativaRepository` y la fecha normativa aplicable.
- Replicar la semántica de `InspectionFeature`: reglas generales por vivienda y reglas específicas por habitación, sin crear inspecciones reales.
- Autorizar las operaciones con `ManageWorks` y cubrir atomicidad, reglas normativas, tipos inválidos y falta de versión vigente con pruebas API/repositorio.

### ✓ Step 3: Crear el formulario amplio de estructura de obra
El flujo de nueva obra permite introducir datos generales y configurar dinámicamente todos los niveles con vista previa antes de guardar.
- Actualizar `ObraFormModal.tsx` y `WorksPage.tsx` para capturar los datos completos de obra y añadir/quitar portales, escaleras, plantas y manos.
- Permitir definir por mano la cantidad de habitaciones de cada tipo normativo y mostrar el resumen de viviendas, habitaciones y puntos estimados.
- Conectar la vista previa y el envío a los contratos de `worksApi.ts`; conservar el flujo simple de edición de datos generales para obras existentes.
- Añadir pruebas web de edición dinámica, resumen, validación, guardado y errores del servicio.

### ✓ Step 4: Integrar la jerarquía nueva en el detalle de obra y las inspecciones
El detalle web muestra la jerarquía persistida y las viviendas generadas continúan disponibles en el flujo actual de inspección.
- Actualizar DTOs, `types.ts`, `worksApi.ts` y `WorkDetailPage.tsx` para recorrer portal → escalera → planta → mano → vivienda.
- Adaptar las operaciones existentes de consulta y mantenimiento residencial a los nuevos IDs y relaciones, manteniendo accesibles las viviendas creadas antes y después del cambio.
- Verificar que la creación de inspecciones conserva habitaciones y tipos y que checklist, notas e historial existentes siguen vinculados a las mismas viviendas/obras.
- Probar el ejemplo de 7 plantas × 4 manos, confirmando 28 viviendas y la estimación correspondiente a las composiciones de dos y tres habitaciones.