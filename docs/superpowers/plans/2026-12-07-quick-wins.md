# Quick wins del dashboard — Plan de implementación

> **Para agentes:** ejecutar en orden. Cada tarea termina con build + prueba.

**Goal:** añadir al dashboard las mejoras que no dependen de un actor nuevo (repartidor/cocina): nota interna, historial de estados, disponibilidad, etiquetas, analítica, clientes, configuración, sesiones y ayuda.

**Architecture:** cambios de dominio + endpoints CQRS + una migración; páginas Angular que consumen esos endpoints. Sin cambios en el flujo del repartidor (eso es otra fase).

**Tech Stack:** .NET 10, EF Core/Npgsql, MediatR, Angular 21.

**Spec:** conversación de brainstorming del 2026-12-07 (clasificación rápida/media/lenta).

## Global Constraints
- Multi-tenant: todo dato nuevo lleva `TenantId` o cuelga de una entidad que lo lleva.
- Migración aplicada al arrancar; backup antes de desplegar.
- UI en español, consistente con las páginas existentes.
- No romper el bot: sus consultas actuales deben seguir funcionando.

## Tareas

### T1 — Nota interna + historial de estados
- Order: `InternalNote` (500). Nueva entidad `OrderStatusHistory` (TenantId, OrderId, From, To, Note, ChangedByUserId, CreatedAtUtc).
- Registrar historial al crear, marcar listo, cancelar y revertir.
- `PATCH /api/orders/{id}/note` (Admin/Operador).
- `OrderDetailResponse`: + `InternalNote`, + `CancelReason`, + `StatusHistory[]`.
- Prueba: crear → nota → listo → cancelar; el detalle muestra 4 eventos en orden.

### T2 — Disponibilidad y etiquetas de producto
- Product: `Tags` (200), `Allergens` (300). `IsActive` ya existe (agotado/disponible).
- Create/Update command aceptan tags/allergens; `ProductResponse` los expone.
- El bot filtra `IsActive = true` (workflow n8n).
- Prueba: crear producto con tags → aparece en el DTO; desactivarlo → no aparece en el bot.

### T3 — Analítica
- `GET /api/analytics/summary?days=7`: pedidos, ventas por moneda (solo Listo), ticket promedio, top 5 productos, horas pico.
- Página “Resumen” con tarjetas y dos tablas.
- Prueba: con datos de prueba, los totales coinciden con los pedidos listos.

### T4 — Clientes
- Reutilizar `GET /api/customers`; página “Clientes” con nombre, teléfono, dirección y acceso a sus pedidos (`/historial?search=`).
- Prueba: la lista muestra los clientes del tenant y el buscador filtra.

### T5 — Configuración del restaurante
- Tenant: `PaymentInstructions` (1000), `DeliveryEstimateMinutes` (int?).
- `GET/PUT /api/tenant/settings` (Admin/Owner).
- Página “Configuración” con instrucciones de pago y rango de entrega.
- Prueba: guardar y releer; usuario Operador recibe 403.

### T6 — Sesiones activas
- `GET /api/auth/sessions` (refresh tokens activos del usuario, sin hash).
- `DELETE /api/auth/sessions/{id}` (revoca; solo las propias).
- Sección en Configuración.
- Prueba: login en dos sesiones → se listan 2 → revocar una → queda 1.

### T7 — Ayuda + trial
- Página “Ayuda” estática.
- `TenantSettingsResponse` incluye `Status` y `TrialEndsAtUtc`; banner en el layout si el trial vence en ≤7 días.
- Prueba: con `TrialEndsAtUtc` cercano, el banner aparece.

### T8 — Bot: grupos y agotados
- En el workflow: ignorar `@g.us` y filtrar productos `IsActive`.
- Prueba: webhook de grupo → no ejecuta el flujo; producto agotado → no se ofrece.

## Verificación final
- `dotnet build`, migración en BD de ensayo, deploy, `dotnet test` (unitarios), pruebas API correctas/incorrectas, Playwright de las páginas nuevas.
