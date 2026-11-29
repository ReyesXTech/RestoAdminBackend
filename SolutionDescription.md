# 🍽️ RestoAdmin Backend – Solución Técnica

## 📋 Visión General

Backend para un panel de gestión de restaurantes construido con **.NET 10.0** siguiendo los principios de **Arquitectura Limpia (Clean Architecture)**.  
Aplica patrones tácticos de **Domain‑Driven Design (DDD)** (Entidades, Objetos Valor), **Repository Pattern** y **CQRS** con **MediatR**.

El sistema gestiona productos, pedidos, clientes, usuarios y tasas de cambio. Está diseñado para soportar un bot de IA que crea pedidos y un dashboard para que los operadores gestionen el ciclo de vida de los pedidos.

| Capa               | Estado               |
| ------------------ | -------------------- |
| **Domain**         | ✅ 100% implementado |
| **Application**    | ✅ 100% implementado |
| **Infrastructure** | ✅ 100% implementado |
| **API**            | ✅ 100% implementada |

---

## 🧱 Decisiones de Diseño Clave

- **.NET 10.0** con C# 13.
- **PostgreSQL** como base de datos, accedida mediante **Entity Framework Core**.
- **BCrypt** para hashing de contraseñas.
- **Autenticación dual**:
  - **JWT Bearer** para operadores humanos (dashboard).
  - **API Key** (header `X-Api-Key`) para el agente de IA.
- **FluentValidation** para validación de entrada.
- **MediatR** con pipelines para aspectos transversales (logging, validación).
- **UTC DateTime** consistente en todas las marcas de tiempo.
- **Objetos Valor** con validación y normalización.

---

## 📁 Estructura de la Solución

RestoAdmin.sln
├── RestoAdmin.Domain # ✅ Completado
├── RestoAdmin.Application # ✅ Completado
├── RestoAdmin.Infrastructure# ✅ Completado
└── RestoAdmin.API # ✅ Completada

text

---

## 🧩 Capa de Dominio (`RestoAdmin.Domain`)

### 📂 Estructura de Carpetas

RestoAdmin.Domain/
├── Entities/
│ ├── BaseEntity.cs
│ ├── CurrentExchangeRate.cs
│ ├── Customer.cs
│ ├── DraftOrder.cs 🆕
│ ├── DraftOrderItem.cs 🆕
│ ├── Order.cs
│ ├── OrderItem.cs
│ ├── Product.cs
│ └── User.cs
├── Enums/
│ ├── OrderStatus.cs
│ ├── Currency.cs
│ ├── ProductCategory.cs
│ └── UserRole.cs
├── Exceptions/
│ ├── DomainException.cs
│ └── ValidationException.cs
├── ValueObjects/
│ ├── Address.cs
│ ├── ExchangeRate.cs
│ ├── Money.cs
│ └── PhoneNumber.cs
└── RestoAdmin.Domain.csproj

text

### 🏷️ Entidades

#### `BaseEntity` (abstracta)

| Propiedad         | Tipo        | Descripción                                          |
| ----------------- | ----------- | ---------------------------------------------------- |
| `Id`              | `Guid`      | Inicializado con `Guid.NewGuid()`, `protected set`   |
| `CreatedAtUtc`    | `DateTime`  | Se asigna en creación, inmutable                     |
| `UpdatedAtUtc`    | `DateTime?` | Se actualiza automáticamente al modificar la entidad |
| `MarkAsUpdated()` | método      | `protected`, refresca la marca de tiempo             |

#### `Product` : `BaseEntity`

Representa un ítem del menú.

| Propiedad             | Tipo              | Requerido | Reglas                              |
| --------------------- | ----------------- | --------- | ----------------------------------- |
| `Name`                | `string`          | ✅        | Max 200, no vacío                   |
| `Description`         | `string`          | ✅        | Max 500                             |
| `DetailedDescription` | `string`          | ✅        | Max 2000 (ingredientes/preparación) |
| `ImageUrl`            | `string?`         | ❌        | Max 500                             |
| `Price`               | `Money`           | ✅        | Moneda por defecto: CUP             |
| `Category`            | `ProductCategory` | ✅        | Enum almacenado como string         |
| `IsActive`            | `bool`            | ✅        | Por defecto `true`                  |

**Comportamiento:**

- `Enable()` / `Disable()`
- `UpdateDetails(...)`
- `UpdateImage(url)`

#### `Order` : `BaseEntity` (Agregado raíz)

| Propiedad                | Tipo                             | Requerido | Notas                                     |
| ------------------------ | -------------------------------- | --------- | ----------------------------------------- |
| `CustomerId`             | `Guid`                           | ✅        |                                           |
| `ClientName`             | `string`                         | ✅        | Max 200, desnormalizado para historial    |
| `Phone`                  | `PhoneNumber`                    | ✅        |                                           |
| `DeliveryAddress`        | `Address`                        | ✅        |                                           |
| `Items`                  | `IReadOnlyCollection<OrderItem>` | ✅        | Lista privada                             |
| `Total`                  | `Money`                          | ✅        | Calculado                                 |
| `OrderTimeUtc`           | `DateTime`                       | ✅        | Momento en que el pedido entra al sistema |
| `DesiredDeliveryTimeUtc` | `DateTime`                       | ✅        | Hora solicitada por el cliente            |
| `ReadyTimeUtc`           | `DateTime?`                      | ❌        | Se asigna al marcar como listo            |
| `CanceledTimeUtc`        | `DateTime?`                      | ❌        | Se asigna al cancelar                     |
| `Status`                 | `OrderStatus`                    | ✅        | `Pending` (inicial), `Ready`, `Cancelled` |

**Comportamiento clave:**

- Constructor con todos los datos obligatorios.
- `AddItem()`, `RemoveItem()`, `UpdateItemQuantity()` (solo si `Pending`).
- `MarkAsReady()`, `Cancel(string reason)`, `RevertToPending()` (de `Ready` a `Pending`).
- `UpdateDeliveryAddress()`, `UpdateContactInfo()` (solo si `Pending`).
- `RecalculateTotal()` (privado).

> ⚠️ **Importante:** No existe `ReceivedTimeUtc` ni `AcknowledgedTimeUtc`. `OrderTimeUtc` es la única marca de “creación/recibido”.  
> El estado inicial se asigna mediante el inicializador de propiedad (`= OrderStatus.Pending`), no se duplica en el constructor.

#### `OrderItem` (Entidad owned por `Order`)

| Propiedad     | Tipo     | Requerido | Notas                                       |
| ------------- | -------- | --------- | ------------------------------------------- |
| `OrderId`     | `Guid`   | ✅        | FK a `Order`                                |
| `ProductId`   | `Guid`   | ✅        | **Sin FK** a `Product` (decisión de diseño) |
| `ProductName` | `string` | ✅        | Desnormalizado para historial               |
| `Quantity`    | `int`    | ✅        | > 0                                         |
| `UnitPrice`   | `Money`  | ✅        | Moneda según el pedido                      |

**Comportamiento:**

- `CalculateSubtotal()` → `Money`.
- `UpdateQuantity(int newQuantity)` – **internal**, solo `Order` puede llamarlo.

#### `Customer` : `BaseEntity`

| Propiedad        | Tipo          | Requerido | Reglas    |
| ---------------- | ------------- | --------- | --------- |
| `FullName`       | `string`      | ✅        | Max 200   |
| `Phone`          | `PhoneNumber` | ✅        | **Único** |
| `DefaultAddress` | `Address`     | ✅        |           |

**Comportamiento:**

- `UpdateName(string newName)`
- `UpdateContact(PhoneNumber phone, Address address)`

#### `User` : `BaseEntity`

| Propiedad      | Tipo           | Requerido | Notas                                        |
| -------------- | -------------- | --------- | -------------------------------------------- |
| `FullName`     | `string`       | ✅        | **Único**, usado como identificador de login |
| `Phone`        | `PhoneNumber?` | ❌        |                                              |
| `Role`         | `UserRole`     | ✅        | `Admin` o `Operator`                         |
| `PasswordHash` | `string`       | ✅        |                                              |
| `LastLoginUtc` | `DateTime?`    | ❌        |                                              |
| `IsActive`     | `bool`         | ✅        | Por defecto `true`                           |

**Comportamiento:**

- `UpdateProfile()`, `UpdateRole()`, `UpdatePassword()`, `RecordLogin()`, `Deactivate()`, `Activate()`
- `CanManageUsers()` → `true` si es `Admin`.

> 🔐 **Autenticación:** Se realiza comparando `FullName` (único) y la contraseña.

#### `CurrentExchangeRate` : `BaseEntity`

Entidad lógica singleton que mantiene las tasas de cambio actuales.

| Propiedad | Tipo           | Notas                                                              |
| --------- | -------------- | ------------------------------------------------------------------ |
| `Rates`   | `ExchangeRate` | Objeto valor que contiene `UsdToCup`, `EurToCup`, `LastUpdatedUtc` |

**Comportamiento:**

- `Create(usdToCup, eurToCup)` – fábrica estática.
- `UpdateRates(...)`
- `ConvertToCup(amount, fromCurrency)` – delega al VO.

**Persistencia:** Una única fila con `Id` fijo (`00000000-0000-0000-0000-000000000001`). Lógica _upsert_.

#### 🆕 `DraftOrder` : `BaseEntity`

Representa un pedido en construcción (borrador) usado por el agente de IA.

| Propiedad                | Tipo                                  | Descripción                                                     |
| ------------------------ | ------------------------------------- | --------------------------------------------------------------- |
| `ClientName`             | `string?`                             | Nombre del cliente (obligatorio para confirmar)                 |
| `Phone`                  | `PhoneNumber?`                        | Teléfono del cliente (clave para búsqueda/creación)             |
| `DeliveryAddress`        | `Address?`                            | Dirección de entrega                                            |
| `DesiredDeliveryTimeUtc` | `DateTime?`                           | Hora deseada de entrega (futura)                                |
| `UpdateCustomerName`     | `bool`                                | Indica si se debe actualizar el nombre del cliente al confirmar |
| `UpdateCustomerAddress`  | `bool`                                | Indica si se debe actualizar la dirección del cliente           |
| `Items`                  | `IReadOnlyCollection<DraftOrderItem>` | Ítems del borrador                                              |
| `IsComplete`             | `bool` (calculado)                    | Indica si todos los campos obligatorios están presentes         |

**Comportamiento:**

- `CreateEmpty()` – fábrica estática.
- `SetClientInfo()`, `SetDeliveryAddress()`, `SetDesiredDeliveryTime()`
- `AddItem()`, `UpdateItemQuantity()`, `RemoveItem()`
- `SetUpdatePreferences()`

#### 🆕 `DraftOrderItem`

Ítem contenido en un `DraftOrder`. No es una entidad independiente; se persiste como owned type.

| Propiedad     | Tipo     | Descripción                |
| ------------- | -------- | -------------------------- |
| `ProductId`   | `Guid`   | Identificador del producto |
| `ProductName` | `string` | Nombre desnormalizado      |
| `Quantity`    | `int`    | Cantidad (>0)              |
| `UnitPrice`   | `Money`  | Precio unitario congelado  |

**Comportamiento:**

- `UpdateQuantity(int newQuantity)`
- `CalculateSubtotal()` → `Money`

### 🧾 Objetos Valor (Value Objects)

| VO             | Propiedades                                                                                                       | Validación                                                                 |
| -------------- | ----------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------- |
| `Address`      | `City`, `Municipality`, `MainStreet`, `Street1`, `Street2?`, `HouseNumber`, `ApartmentNumber?`, `AdditionalInfo?` | Todos los campos obligatorios validados                                    |
| `Money`        | `Amount` (decimal, 2 decimales), `Currency` ("CUP", "USD", "EUR")                                                 | Método de fábrica `Create` con validación                                  |
| `ExchangeRate` | `UsdToCup`, `EurToCup`, `LastUpdatedUtc`                                                                          | Valores positivos; actualiza timestamp automáticamente                     |
| `PhoneNumber`  | `Value` (string)                                                                                                  | Normaliza (elimina separadores) y valida formato E.164 (7–15 dígitos, '+') |

### 🔢 Enumeraciones

- `OrderStatus`: `Pending`, `Ready`, `Cancelled`
- `ProductCategory`: (valores definidos, almacenados como string)
- `UserRole`: `Admin`, `Operator`
- `Currency`: `CUP`, `USD`, `EUR`

### ⚠️ Excepciones de Dominio

- `DomainException` – para violaciones de reglas de negocio.
- `ValidationException` – para datos de entrada inválidos.

---

## ⚙️ Capa de Aplicación (`RestoAdmin.Application`)

### 📂 Estructura de Carpetas

RestoAdmin.Application/
├── Abstractions/
│ ├── Interfaces/
│ │ ├── ICurrentExchangeRateRepository.cs
│ │ ├── ICustomerRepository.cs
│ │ ├── IDraftOrderRepository.cs 🆕
│ │ ├── IOrderRepository.cs
│ │ ├── IProductRepository.cs
│ │ ├── ISensitiveRequest.cs
│ │ └── IUserRepository.cs
│ └── Services/
│ ├── ICurrentUserService.cs
│ ├── IDateTimeProvider.cs
│ └── IJwtService.cs
├── Common/
│ ├── Behaviors/
│ │ ├── LoggingBehavior.cs
│ │ └── ValidationBehavior.cs
│ ├── Exceptions/
│ │ └── NotFoundException.cs
│ └── Models/
│ └── PagedResult.cs
├── Features/
│ ├── Auth/
│ │ └── Login.cs
│ ├── Customer/
│ │ ├── Create.cs
│ │ ├── GetAll.cs 🆕
│ │ ├── GetById.cs
│ │ ├── GetByPhone.cs
│ │ └── Update.cs
│ ├── DraftOrder/ 🆕
│ │ ├── ConfirmDraftOrder.cs
│ │ ├── Create.cs
│ │ ├── RemoveDraftOrderItem.cs
│ │ ├── SetDraftOrderAddress.cs
│ │ ├── SetDraftOrderClientInfo.cs
│ │ ├── SetDraftOrderDeliveryTime.cs
│ │ ├── AddDraftOrderItem.cs
│ │ ├── SetDraftOrderUpdatePreferences.cs
│ │ └── UpdateDraftOrderItemQuantity.cs
│ ├── ExchangeRate/
│ │ ├── GetToday.cs
│ │ └── UpsertToday.cs
│ ├── Order/
│ │ ├── Cancel.cs
│ │ ├── Create.cs
│ │ ├── GetById.cs
│ │ ├── GetOrders.cs
│ │ ├── RevertToPending.cs
│ │ └── UpdateStatus.cs
│ ├── Product/
│ │ ├── Create.cs
│ │ ├── Delete.cs
│ │ ├── GetById.cs
│ │ ├── GetScroll.cs
│ │ └── Update.cs
│ └── User/
│ ├── Create.cs
│ ├── Delete.cs
│ ├── GetAll.cs
│ ├── GetById.cs
│ ├── GetByPhone.cs
│ └── Update.cs
├── DependencyInjection.cs
└── RestoAdmin.Application.csproj

text

### 🧩 Abstracciones

#### Interfaces de Repositorio

- `ICurrentExchangeRateRepository`
- `ICustomerRepository`
- `IOrderRepository`
- `IProductRepository`
- `IUserRepository`
- 🆕 `IDraftOrderRepository`

#### Interfaces de Servicio

- `ICurrentUserService` – provee `UserId`, `FullName`, `Role`, `IsAuthenticated`.
- `IDateTimeProvider` – provee `UtcNow` y `Today` (`DateOnly`).
- `IJwtService` – `GenerateToken(...)` y `ValidateToken(...)`.

#### Interfaz Marcadora

- `ISensitiveRequest` – marca comandos/queries cuyo payload **no debe ser logueado**.

### 🚀 Features (Handlers CQRS) – Todas implementadas ✅

| Área              | Archivo                             | Descripción                                                                                   |
| ----------------- | ----------------------------------- | --------------------------------------------------------------------------------------------- |
| **Auth**          | `Login.cs`                          | `LoginCommand` (FullName, Password). Retorna `LoginResponse`. Implementa `ISensitiveRequest`. |
| **Customer**      | `Create.cs`                         | Registra nuevo cliente.                                                                       |
|                   | `GetAll.cs`                         | Obtiene todos los clientes.                                                                   |
|                   | `GetById.cs`                        | Obtiene cliente por `Guid`.                                                                   |
|                   | `GetByPhone.cs`                     | Busca cliente por teléfono.                                                                   |
|                   | `Update.cs`                         | Actualiza datos del cliente.                                                                  |
| **ExchangeRate**  | `GetToday.cs`                       | Obtiene la tasa actual.                                                                       |
|                   | `UpsertToday.cs`                    | Crea o actualiza la tasa singleton.                                                           |
| **Order**         | `Cancel.cs`                         | Cancela un pedido.                                                                            |
|                   | `Create.cs`                         | Crea un pedido con sus ítems.                                                                 |
|                   | `GetById.cs`                        | Obtiene detalle completo de un pedido.                                                        |
|                   | `GetOrders.cs`                      | Lista paginada y filtrada.                                                                    |
|                   | `RevertToPending.cs`                | Revierte `Ready` → `Pending`.                                                                 |
|                   | `UpdateStatus.cs`                   | Actualización genérica de estado.                                                             |
| **Product**       | `Create.cs`                         | Crea nuevo producto.                                                                          |
|                   | `Delete.cs`                         | Elimina producto.                                                                             |
|                   | `GetById.cs`                        | Obtiene producto por `Guid`.                                                                  |
|                   | `GetScroll.cs`                      | Paginación por cursor con filtros.                                                            |
|                   | `Update.cs`                         | Actualiza producto.                                                                           |
| **User**          | `Create.cs`                         | Crea nuevo usuario (solo admin).                                                              |
|                   | `Delete.cs`                         | Elimina usuario.                                                                              |
|                   | `GetAll.cs`                         | Obtiene todos los usuarios.                                                                   |
|                   | `GetById.cs`                        | Usuario por `Guid`.                                                                           |
|                   | `GetByPhone.cs`                     | Usuario por teléfono.                                                                         |
|                   | `Update.cs`                         | Actualiza perfil de usuario.                                                                  |
| 🆕 **DraftOrder** | `Create.cs`                         | Crea un borrador vacío y retorna su `Guid`.                                                   |
|                   | `SetDraftOrderClientInfo.cs`        | Asigna nombre y teléfono al borrador.                                                         |
|                   | `SetDraftOrderAddress.cs`           | Asigna dirección de entrega.                                                                  |
|                   | `SetDraftOrderDeliveryTime.cs`      | Establece hora de entrega deseada.                                                            |
|                   | `AddDraftOrderItem.cs`              | Añade un ítem al borrador.                                                                    |
|                   | `UpdateDraftOrderItemQuantity.cs`   | Modifica cantidad de un ítem.                                                                 |
|                   | `RemoveDraftOrderItem.cs`           | Elimina un ítem.                                                                              |
|                   | `SetDraftOrderUpdatePreferences.cs` | Configura si se actualizará nombre/dirección del cliente al confirmar.                        |
|                   | `ConfirmDraftOrder.cs`              | Convierte el borrador en una `Order` real, resuelve cliente y elimina borrador.               |

### 🔄 Comportamientos Transversales (Pipelines de MediatR)

- **`ValidationBehavior`** – ✅ Implementado.
- **`LoggingBehavior`** – ✅ Implementado, respeta `ISensitiveRequest`.

### 📦 Tipos Comunes

- **`PagedResult<T>`** – ✅ Implementado.
- **`NotFoundException`** – ✅ Implementado.

---

## 🏗️ Capa de Infraestructura (`RestoAdmin.Infrastructure`)

### 📂 Estructura de Carpetas (todos los archivos implementados)

RestoAdmin.Infrastructure/
├── Persistence/
│ ├── Configurations/
│ │ ├── CurrentExchangeRateConfiguration.cs
│ │ ├── CustomerConfiguration.cs
│ │ ├── DraftOrderConfiguration.cs 🆕
│ │ ├── OrderConfiguration.cs
│ │ ├── OrderItemConfiguration.cs
│ │ ├── ProductConfiguration.cs
│ │ └── UserConfiguration.cs
│ └── ApplicationDbContext.cs
├── Repositories/
│ ├── CurrentExchangeRateRepository.cs
│ ├── CustomerRepository.cs
│ ├── DraftOrderRepository.cs 🆕
│ ├── OrderRepository.cs
│ ├── ProductRepository.cs
│ └── UserRepository.cs
├── Services/
│ ├── CurrentUserService.cs
│ ├── DateTimeProvider.cs
│ ├── DraftOrderCleanupService.cs 🆕
│ ├── JwtService.cs
│ └── PasswordHasher.cs
├── DependencyInjection.cs
└── RestoAdmin.Infrastructure.csproj

text

### 💾 Persistencia

- **DbContext:** `ApplicationDbContext` (PostgreSQL con Npgsql).
- **Configuraciones:** API Fluente en `Persistence/Configurations/`.
  - `OrderConfiguration`: Mapea `DeliveryAddress` y `Total` como tipos owned. Configura borrado en cascada para items. Índices en `Status`, `OrderTimeUtc`, `CustomerId`.
  - `OrderItemConfiguration`: Clave primaria compuesta (`OrderId`, `ProductId`). Mapea `UnitPrice` como owned. **No duplica** configuración de relaciones.
  - `CustomerConfiguration`: Índice único en `Phone_Value`.
  - `UserConfiguration`: Índice único en `FullName`.
  - `CurrentExchangeRateConfiguration`: `Id` fijo con valor por defecto.
  - 🆕 `DraftOrderConfiguration`: Mapea `DraftOrder` con owned types (`Phone`, `Address`) y colección owned de `DraftOrderItem` (incluyendo `Money`).
- **Auditoría Automática:** `SaveChangesAsync` actualiza `UpdatedAtUtc` para todas las entidades modificadas **sin reflexión** (usa `PropertyEntry`).

### 🗄️ Repositorios

Todas las interfaces de repositorio están implementadas con EF Core. Todos los métodos son asíncronos con `CancellationToken`.

### 🛠️ Servicios

| Servicio                      | Implementa            | Estado                                                       |
| ----------------------------- | --------------------- | ------------------------------------------------------------ |
| `JwtService`                  | `IJwtService`         | ✅ Implementado                                              |
| `DateTimeProvider`            | `IDateTimeProvider`   | ✅ Implementado                                              |
| `CurrentUserService`          | `ICurrentUserService` | ✅ Implementado                                              |
| `PasswordHasher`              | `IPasswordHasher`     | ✅ Implementado                                              |
| 🆕 `DraftOrderCleanupService` | `BackgroundService`   | ✅ Implementado – Elimina borradores expirados cada 6 horas. |

### 🔌 Inyección de Dependencias

`DependencyInjection.AddInfrastructure` registra DbContext, repositorios, servicios y configuración JWT.

---

## 🌐 Capa API (`RestoAdmin.API`)

### 📂 Estructura Real (Implementada)

RestoAdmin.API/
├── Attributes/
│ ├── ApiKeyAttribute.cs 🆕
│ └── JwtOrApiKeyAttribute.cs 🆕
├── Controllers/
│ ├── ApiControllerBase.cs
│ ├── AuthController.cs
│ ├── CustomersController.cs
│ ├── DraftOrdersController.cs 🆕
│ ├── ExchangeRatesController.cs
│ ├── OrdersController.cs
│ ├── ProductsController.cs
│ └── UsersController.cs
├── Extensions/
│ └── ServiceCollectionExtensions.cs
├── Middleware/
│ ├── ApplicationBuilderExtensions.cs
│ └── ExceptionHandlingMiddleware.cs
├── Properties/
│ └── launchSettings.json
├── appsettings.Development.json
├── appsettings.json
├── Program.cs
└── RestoAdmin.API.csproj

text

### 🔌 Endpoints Principales

| Método HTTP   | Ruta                                        | Descripción                                          | Autenticación                             |
| ------------- | ------------------------------------------- | ---------------------------------------------------- | ----------------------------------------- |
| POST          | `/api/auth/login`                           | Autenticación, retorna token JWT                     | Público                                   |
| GET           | `/api/orders`                               | Pedidos paginados (filtros: fecha, estado, búsqueda) | JWT                                       |
| POST          | `/api/orders`                               | Crear pedido (manual, dashboard)                     | JWT                                       |
| PATCH         | `/api/orders/{id}/ready`                    | Marcar como listo                                    | JWT                                       |
| PATCH         | `/api/orders/{id}/cancel`                   | Cancelar pedido                                      | JWT                                       |
| PATCH         | `/api/orders/{id}/revert-to-pending`        | Revertir pedido listo a pendiente                    | JWT                                       |
| GET           | `/api/customers`                            | Lista todos los clientes                             | JWT o API Key                             |
| GET           | `/api/customers/{id}`                       | Obtener cliente por ID                               | JWT o API Key                             |
| GET           | `/api/customers/by-phone/{phone}`           | Buscar cliente por teléfono (usado por el bot)       | JWT o API Key                             |
| POST/PUT      | `/api/customers`                            | Crear/actualizar cliente                             | JWT                                       |
| CRUD          | `/api/products`                             | Gestión de productos (lectura pública para IA)       | JWT (escritura) / JWT o API Key (lectura) |
| CRUD          | `/api/users`                                | Gestión de usuarios (solo admin)                     | JWT (Admin)                               |
| GET / PUT     | `/api/exchange-rates/current`               | Obtener o actualizar tasas de cambio                 | JWT (PUT solo Admin)                      |
| 🆕 POST       | `/api/draft-orders`                         | Crear borrador                                       | API Key                                   |
| 🆕 PUT        | `/api/draft-orders/{id}/client`             | Establecer datos del cliente                         | API Key                                   |
| 🆕 PUT        | `/api/draft-orders/{id}/address`            | Establecer dirección                                 | API Key                                   |
| 🆕 PUT        | `/api/draft-orders/{id}/delivery-time`      | Establecer hora de entrega                           | API Key                                   |
| 🆕 POST       | `/api/draft-orders/{id}/items`              | Añadir ítem                                          | API Key                                   |
| 🆕 PUT/DELETE | `/api/draft-orders/{id}/items/{productId}`  | Actualizar/eliminar ítem                             | API Key                                   |
| 🆕 PUT        | `/api/draft-orders/{id}/update-preferences` | Preferencias de actualización de cliente             | API Key                                   |
| 🆕 POST       | `/api/draft-orders/{id}/confirm`            | Confirmar borrador y crear Order                     | API Key                                   |

### 🛡️ Middleware

- **`ExceptionHandlingMiddleware`** – Captura excepciones y las mapea a códigos de estado HTTP apropiados.

### 🔐 Autenticación y Autorización

- **JWT Bearer** configurado mediante `AddAuthentication` / `AddJwtBearer` en `Program.cs`.
- **API Key** validada mediante atributo personalizado `ApiKeyAttribute`.
- **Atributo híbrido `JwtOrApiKeyAttribute`** – Permite acceso con JWT **o** API Key en endpoints seleccionados (lectura de clientes y productos).

---

## 🗃️ Esquema de Base de Datos – Puntos Clave

| Tabla                  | Detalles relevantes                                                              |
| ---------------------- | -------------------------------------------------------------------------------- |
| `Orders`               | Columnas para dirección embebida: `Delivery_City`, `Delivery_Municipality`, etc. |
|                        | `DesiredDeliveryTimeUtc` **NOT NULL**.                                           |
|                        | **No existe** columna `ReceivedTimeUtc`.                                         |
| `OrderItems`           | Clave primaria compuesta (`OrderId`, `ProductId`).                               |
|                        | **Sin FK** a la tabla `Products` (intencional).                                  |
| `Customers`            | `Phone_Value` con índice único.                                                  |
| `Users`                | `FullName` con índice único.                                                     |
| `CurrentExchangeRates` | Una sola fila con `Id` fijo.                                                     |
| 🆕 `DraftOrders`       | Almacena borradores. Incluye columnas owned para dirección y colección de ítems. |

---

## 🔒 Seguridad y Buenas Prácticas

- **JWT** con tokens de corta duración (expiración configurable).
- **API Key** para autenticación de agentes externos sin exponer credenciales de usuario.
- **BCrypt** con _work factor_ 11 para hashing de contraseñas.
- **Protección de datos sensibles** en logs mediante `ISensitiveRequest`.
- **Sin reflexión** para auditoría o asignación de IDs.
- **Migraciones de EF Core** con política de reintentos ante fallos.
- **UTC en todas partes** – todas las marcas de tiempo se almacenan en UTC.
- **Limpieza automática** de borradores abandonados mediante `BackgroundService`.

---

## 📊 Resumen de Estado de Implementación

| Capa               | Porcentaje | Estado                        |
| ------------------ | ---------- | ----------------------------- |
| **Domain**         | 100%       | ✅ Completamente implementada |
| **Application**    | 100%       | ✅ Todas las features listas  |
| **Infrastructure** | 100%       | ✅ Completamente implementada |
| **API**            | 100%       | ✅ Implementada y funcional   |

---

## 📅 Historial de Versiones

| Fecha      | Cambios                                                                                                                                                                                                        |
| ---------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 2026-04-11 | Confirmadas todas las features de Application. Eliminadas marcas de "placeholder". Clarificado que la API es la única capa pendiente.                                                                          |
| 2026-04-14 | **Actualización mayor**: Incorporación de entidades `DraftOrder` y `DraftOrderItem`. Autenticación por API Key. Endpoints híbridos (`JwtOrApiKey`). Limpieza automática de borradores. API completada al 100%. |
