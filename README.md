# 🍽️ RestoAdmin Backend

[![.NET](https://img.shields.io/badge/.NET-10.0-blueviolet?logo=dotnet)](https://dotnet.microsoft.com/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-15+-blue?logo=postgresql)](https://www.postgresql.org/)
[![License](https://img.shields.io/badge/license-MIT-green)](LICENSE)

**Backend para la gestión inteligente de restaurantes**, construido con **.NET 10**, **Clean Architecture** y principios de **Domain‑Driven Design (DDD)**.  
Diseñado para dar soporte a un **panel de administración (dashboard)** y a un **agente de IA conversacional** que construye pedidos de forma incremental.

---

## 🚀 Características Principales

- ✅ **Gestión completa de productos** – CRUD con paginación por cursor.
- ✅ **Pedidos (Orders)** – Ciclo de vida completo: `Pending` → `Ready` → `Cancelled`.
- ✅ **Clientes** – Búsqueda y actualización por teléfono (clave natural).
- ✅ **Autenticación dual** – JWT para operadores humanos + API Key para agentes IA.
- ✅ **Borradores de pedido (`DraftOrder`)** – El agente IA construye pedidos paso a paso.
  - Resolución transparente de clientes por teléfono.
  - Confirmación atómica: crea la `Order` definitiva y elimina el borrador.
- ✅ **Tasas de cambio** – Soporte multi‑moneda (CUP, USD, EUR).
- ✅ **Limpieza automática** de borradores expirados (Background Service).
- ✅ **Arquitectura Limpia (Clean Architecture)** – Separación estricta de capas.
- ✅ **CQRS con MediatR** – Comandos, Queries y Behaviors para logging y validación.
- ✅ **Logging estructurado con Serilog**.

---

## 🧱 Tecnologías

| Capa               | Tecnologías                                                             |
| ------------------ | ----------------------------------------------------------------------- |
| **API**            | ASP.NET Core 10, Swagger (OpenAPI), JWT Bearer, API Key Authentication  |
| **Application**    | MediatR, FluentValidation, AutoMapper (opcional)                        |
| **Domain**         | Entidades, Value Objects, Domain Exceptions                             |
| **Infrastructure** | Entity Framework Core 10, PostgreSQL, Repositorios, Background Services |
| **Logging**        | Serilog                                                                 |

---

## 📁 Estructura del Proyecto

RestoAdminBack/
├── RestoAdmin.Domain # Entidades, Value Objects, Enums, Excepciones
├── RestoAdmin.Application # Casos de uso (Commands/Queries), Interfaces
├── RestoAdmin.Infrastructure # EF Core, Repositorios, Servicios externos
├── RestoAdmin.API # Controladores, Middleware, Configuración
└── RestoAdmin.sln

text

---

## ⚙️ Requisitos Previos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [PostgreSQL 15+](https://www.postgresql.org/)
- [EF Core Tools](https://docs.microsoft.com/en-us/ef/core/cli/dotnet) (instalar globalmente: `dotnet tool install --global dotnet-ef`)

---

## 🔧 Configuración Rápida

### 1. Clonar el repositorio

```bash
git clone https://github.com/tu-usuario/RestoAdminBack.git
cd RestoAdminBack
2. Configurar la base de datos
Edita el archivo RestoAdmin.API/appsettings.json (o appsettings.Development.json):

json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Database=restoadmin;Username=postgres;Password=tu_password"
}
3. Aplicar migraciones
Desde la raíz de la solución:

bash
dotnet ef database update -s RestoAdmin.API -p RestoAdmin.Infrastructure
4. Ejecutar la API
bash
dotnet run --project RestoAdmin.API
La API estará disponible en https://localhost:5001 (o http://localhost:5000).
Swagger se abre en /swagger.

🔐 Autenticación
Método	Uso principal	Header / Endpoint
JWT Bearer	Operadores humanos (dashboard)	Authorization: Bearer <token>
API Key	Agente de IA (creación de borradores)	X-Api-Key: <clave configurada>
Obtén un token JWT en POST /api/auth/login con fullName y password.

La API Key se configura en appsettings.json ("ApiKey": "tu-clave-secreta").

📡 Endpoints Principales
🧾 Draft Orders (Borradores) – Usados por el agente IA
Método	Ruta	Descripción
POST	/api/draft-orders	Crea un nuevo borrador vacío (retorna id)
PUT	/api/draft-orders/{id}/client	Establece nombre y teléfono del cliente
PUT	/api/draft-orders/{id}/address	Dirección de entrega
PUT	/api/draft-orders/{id}/delivery-time	Hora deseada (UTC)
POST	/api/draft-orders/{id}/items	Añade un producto al borrador
PUT	/api/draft-orders/{id}/items/{productId}	Actualiza cantidad de un ítem
DELETE	/api/draft-orders/{id}/items/{productId}	Elimina un ítem
PUT	/api/draft-orders/{id}/update-preferences	Indica si se debe actualizar el perfil del cliente
POST	/api/draft-orders/{id}/confirm	Confirma y crea la Order definitiva
📦 Órdenes, Productos, Clientes (Dashboard)
Módulo	Endpoints (resumen)
Orders	GET /api/orders, POST /api/orders, PATCH /api/orders/{id}/ready, .../cancel, etc.
Products	GET /api/products/scroll, POST, PUT, DELETE
Customers	GET /api/customers/by-phone/{phone}, POST, PUT, GET
Users	CRUD completo (solo admin)
Auth	POST /api/auth/login
Consulta la documentación completa en Swagger (/swagger).

🧪 Flujo de Ejemplo: Agente IA creando un pedido
POST /api/draft-orders → obtiene draftId

PUT /api/draft-orders/{draftId}/client → nombre y teléfono

PUT /api/draft-orders/{draftId}/address → dirección completa

PUT /api/draft-orders/{draftId}/delivery-time → hora futura UTC

POST /api/draft-orders/{draftId}/items (repetir por cada producto)

POST /api/draft-orders/{draftId}/confirm → recibe orderId y el borrador desaparece

El backend se encarga automáticamente de:

Buscar o crear el Customer usando el teléfono.

Actualizar nombre/dirección del cliente según las preferencias indicadas.

Crear la Order con todos sus ítems.

Eliminar el borrador.

🧹 Tarea Programada: Limpieza de Borradores
Un BackgroundService (DraftOrderCleanupService) se ejecuta cada 6 horas y elimina los borradores con más de 24 horas de antigüedad.
Los intervalos se pueden ajustar en el código.

🧩 Extensibilidad
Gracias a la Clean Architecture, agregar nuevas funcionalidades es sencillo:

Domain – Define entidades y Value Objects.

Application – Crea comandos/queries y sus handlers.

Infrastructure – Implementa repositorios y configuraciones EF.

API – Expón endpoints en un controlador.

📜 Licencia
Este proyecto está bajo la licencia MIT. Consulta el archivo LICENSE para más detalles.

🤝 Contribuciones
¿Ideas, mejoras o reportes de bugs?
Abre un Issue o envía un Pull Request. Toda contribución es bienvenida.

Desarrollado con ❤️ para la automatización de restaurantes.
Powered by .NET 10, Clean Architecture y café. ☕

text

Este README es auto-contenido, visualmente atractivo y proporciona toda la información crítica tanto para nuevos desarrolladores como para usuarios del sistema. Puedes ajustar los enlaces, badges o detalles de configuración según tu entorno real.
```
