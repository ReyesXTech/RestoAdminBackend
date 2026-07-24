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
- PostgreSQL (database)

## Quick Start
```bash
dotnet run --project RestoAdmin.API
POST /api/auth/seed (development only) creates admin user: admin / Admin123!

Authentication
1. Dashboard (JWT)
Obtain token: POST /api/auth/login with credentials.

Include token in requests: Authorization: Bearer <your_token>

2. AI Agent (API Key)
Configure the key in appsettings.json or via environment variable:

json
"ApiKey": "your-secret-key-here"
Include in requests: X-Api-Key: <your-secret-key-here>

Main Endpoints
/api/auth – Login / Logout

/api/orders – Order CRUD and status updates

/api/products – Product management

/api/customers – Customer management

/api/users – User management (Admin only)

/api/exchangerates – Exchange rates

/api/images/upload – Image upload (max 5MB)

Environment Variables (required)
Variable	Description
ConnectionStrings__DefaultConnection	PostgreSQL connection string
Jwt__SecretKey	JWT signing key (min 32 chars)
ApiKey	API Key for AI agent access
