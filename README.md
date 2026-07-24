# ReiSushi.Transactional.Backend

Transactional backend for the order system. Exposes endpoints for the dashboard (JWT) and the AI agent (API Key).

## Tech Stack
- .NET 10.0 | ASP.NET Core
- Clean Architecture (Domain, Application, Infrastructure, API)
- CQRS with MediatR
- Entity Framework Core + PostgreSQL
- Serilog | xUnit

## Project Structure
RestoAdmin.Domain/
RestoAdmin.Application/
RestoAdmin.Infrastructure/
RestoAdmin.API/
RestoAdmin.UnitTests/

text

## Requirements
- .NET 10.0 SDK
- PostgreSQL

## Quick Start
```bash
dotnet run --project RestoAdmin.API
```
Development seed: POST /api/auth/seed creates admin user admin / Admin123!

## Authentication
### Dashboard (JWT)
Login: POST /api/auth/login → returns token

Include in requests: Authorization: Bearer <token>

### AI Agent (API Key)
Configure in appsettings.json or environment variable: ApiKey

Include in requests: X-Api-Key: <your-key>

## Main Endpoints
/api/auth – Login / Logout

/api/orders – Order CRUD & status updates

/api/products – Product management

/api/customers – Customer management

/api/users – User management (Admin only)

/api/exchangerates – Exchange rates

/api/images/upload – Image upload (max 5MB)

## Configuration
### Required environment variables:

ConnectionStrings__DefaultConnection – PostgreSQL connection string

Jwt__SecretKey – JWT signing key (min 32 chars)

ApiKey – API Key for AI agent
