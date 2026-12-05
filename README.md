# Ticket Tracker Backend

A production-quality REST API backend for **Ticket Tracker**, built with ASP.NET Core (.NET 11), Entity Framework Core 11, and Azure SQL Database.

## Technology Stack

- **Framework:** ASP.NET Core Web API (.NET 11)
- **Language:** C#
- **ORM / Database:** Entity Framework Core 11 (`Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Design`) + Azure SQL Database
- **API Documentation:** OpenAPI (`Microsoft.AspNetCore.OpenApi`) + Swagger UI (`Swashbuckle.AspNetCore.SwaggerUI`)
- **Testing:** xUnit (`xunit`, `Microsoft.EntityFrameworkCore.InMemory`)
- **Error Handling:** RFC `ProblemDetails` + `IExceptionHandler`

## Folder Structure

```text
ticket-tracker-backend/
├── TicketTracker.slnx
├── README.md
├── TicketTracker.Api/
│   ├── Controllers/
│   │   └── TicketsController.cs
│   ├── Data/
│   │   └── AppDbContext.cs
│   ├── DTOs/
│   │   ├── CreateTicketRequest.cs
│   │   ├── UpdateTicketRequest.cs
│   │   ├── TicketResponse.cs
│   │   ├── TicketListResponse.cs
│   │   └── TicketSummaryResponse.cs
│   ├── Entities/
│   │   └── Ticket.cs
│   ├── Migrations/
│   │   ├── 20261204125554_InitialCreate.cs
│   │   ├── 20261204125554_InitialCreate.Designer.cs
│   │   └── AppDbContextModelSnapshot.cs
│   ├── Properties/
│   │   └── launchSettings.json
│   ├── Services/
│   │   ├── Interfaces/
│   │   │   └── ITicketService.cs
│   │   └── TicketService.cs
│   ├── Program.cs
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   ├── TicketTracker.Api.http
│   └── TicketTracker.Api.csproj
└── TicketTracker.Tests/
    ├── TicketServiceTests.cs
    └── TicketTracker.Tests.csproj
```

### Architecture Flow

```text
Controller (TicketsController) -> Service (ITicketService / TicketService) -> EF Core (AppDbContext) -> Azure SQL Database
```

- Controllers stay thin: they bind requests, delegate to `ITicketService`, and map outcomes to HTTP responses (`ProblemDetails` for errors).
- Business rules, input normalization/validation, database queries, and database-side aggregations live in `TicketService`.
- Entities are never returned directly from endpoints; strongly typed DTOs are used for all requests and responses.

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/) (`11.0.100` or later)
- EF Core CLI (`dotnet-ef` `11.0.0`):
  ```bash
  dotnet tool install --global dotnet-ef --version 11.0.0
  ```
- An Azure SQL Database instance (or connection string)

## Package Installation Commands

Packages are already referenced in the `.csproj` files. If setting up from scratch:

```bash
# TicketTracker.Api
dotnet add TicketTracker.Api/TicketTracker.Api.csproj package Microsoft.AspNetCore.OpenApi --version 11.0.0
dotnet add TicketTracker.Api/TicketTracker.Api.csproj package Microsoft.EntityFrameworkCore.SqlServer --version 11.0.0
dotnet add TicketTracker.Api/TicketTracker.Api.csproj package Microsoft.EntityFrameworkCore.Design --version 11.0.0
dotnet add TicketTracker.Api/TicketTracker.Api.csproj package Swashbuckle.AspNetCore.SwaggerUI --version 11.0.1

# TicketTracker.Tests
dotnet add TicketTracker.Tests/TicketTracker.Tests.csproj package Microsoft.EntityFrameworkCore.InMemory --version 11.0.0
```

Restore dependencies:

```bash
dotnet restore TicketTracker.slnx
```

## Azure SQL & User Secrets Configuration

Connection strings are read from `ConnectionStrings:DefaultConnection`. Never store real database credentials in `appsettings.json` or source control.

1. Initialize User Secrets (already initialized in `TicketTracker.Api.csproj`):

   ```bash
   dotnet user-secrets init --project TicketTracker.Api
   ```

2. Set your Azure SQL connection string in User Secrets:

   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=tcp:<your-server>.database.windows.net,1433;Initial Catalog=<your-db>;Persist Security Info=False;User ID=<your-user>;Password=<your-password>;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;" --project TicketTracker.Api
   ```

   *(For Azure SQL, ensure your client IP address is allowed in the Azure SQL Server networking/firewall rules.)*

3. For non-development environments, supply `ConnectionStrings__DefaultConnection` and `Cors__AllowedOrigins__0` via environment variables or secure secret management (e.g. Azure Key Vault / App Service Configuration).

## Entity Framework Migrations

Migrations are **not** executed automatically on application startup.

Create a new migration (the `InitialCreate` migration is already generated):

```bash
dotnet ef migrations add InitialCreate --project TicketTracker.Api --startup-project TicketTracker.Api
```

Apply pending migrations to Azure SQL Database (after setting `ConnectionStrings:DefaultConnection`):

```bash
dotnet ef database update --project TicketTracker.Api --startup-project TicketTracker.Api
```

## Running the API

```bash
dotnet run --project TicketTracker.Api
```

Default development URLs from `launchSettings.json`:

- HTTP profile: `http://localhost:5285`
- HTTPS profile (`dotnet run --project TicketTracker.Api --launch-profile https`): `https://localhost:7107` and `http://localhost:5285`

CORS is configured in `appsettings.Development.json` to allow requests from the React development server at `http://localhost:5173`.

## Swagger / OpenAPI

In `Development` mode:

- **Swagger UI:** `http://localhost:5285/swagger` (or `https://localhost:7107/swagger`)
- **OpenAPI Spec JSON:** `http://localhost:5285/openapi/v1.json`

## Running Unit Tests

Unit tests use xUnit and EF Core InMemory (`Microsoft.EntityFrameworkCore.InMemory`) so they run fast without requiring an Azure SQL connection. *(Note: InMemory tests validate service logic and query behavior, not SQL Server-specific collation or check-constraint execution.)*

```bash
dotnet test TicketTracker.slnx
```

## API Endpoints

All endpoints return `application/json` and use `ProblemDetails` / `ValidationProblemDetails` for error responses (`400`, `404`, `500`).

### 1. List Tickets (Filter, Search, Paginate)

`GET /api/tickets`

Query parameters:

| Parameter | Type | Default | Constraints / Notes |
| --- | --- | --- | --- |
| `status` | string | `null` | Optional: `open`, `in-progress`, `resolved` |
| `search` | string | `null` | Optional case-insensitive title substring match |
| `page` | int | `1` | Minimum `1` |
| `pageSize` | int | `10` | `1` to `100` |

Example:

```http
GET /api/tickets?status=open&search=login&page=1&pageSize=10
```

Response (`200 OK`):

```json
{
  "items": [
    {
      "id": 1,
      "title": "Unable to sign in with SSO",
      "description": "Users are redirected back to login page after SSO callback.",
      "status": "open",
      "priority": "high",
      "createdAt": "2026-12-04T12:00:00Z",
      "updatedAt": "2026-12-04T12:00:00Z"
    }
  ],
  "totalCount": 1,
  "page": 1,
  "pageSize": 10,
  "totalPages": 1
}
```

### 2. Get Ticket by ID

`GET /api/tickets/{id}`

- `200 OK`: Returns `TicketResponse`.
- `404 Not Found`: Returned when the ticket does not exist.

### 3. Create Ticket

`POST /api/tickets`

Request body:

```json
{
  "title": "Unable to sign in with SSO",
  "description": "Optional details up to 1000 characters",
  "priority": "high"
}
```

Validation rules:
- `title`: Required, non-whitespace, max `120` characters.
- `description`: Optional, max `1000` characters.
- `priority`: `low`, `medium`, or `high` (defaults to `medium` if omitted).
- Initial `status` is always `open`; `createdAt` and `updatedAt` are stored in UTC.

Responses:
- `201 Created` with `Location` header and `TicketResponse` body.
- `400 Bad Request` (`ValidationProblemDetails`) if invalid.

### 4. Update Ticket

`PUT /api/tickets/{id}`

Request body:

```json
{
  "title": "SSO callback redirect issue",
  "description": "Updated root cause notes.",
  "status": "in-progress",
  "priority": "high"
}
```

Validation rules:
- `title`: Required, non-whitespace, max `120` characters.
- `description`: Optional, max `1000` characters.
- `status`: Required (`open`, `in-progress`, `resolved`).
- `priority`: Required (`low`, `medium`, `high`).

Responses:
- `200 OK` with updated `TicketResponse`.
- `400 Bad Request` if validation fails.
- `404 Not Found` if the ticket does not exist.

### 5. Delete Ticket

`DELETE /api/tickets/{id}`

Responses:
- `204 No Content` on success.
- `404 Not Found` if the ticket does not exist.

### 6. Ticket Summary

`GET /api/tickets/summary`

Calculated via database-side `GROUP BY` aggregations.

Response (`200 OK`):

```json
{
  "totalTickets": 6,
  "byStatus": {
    "open": 3,
    "in-progress": 2,
    "resolved": 1
  },
  "byPriority": {
    "low": 2,
    "medium": 2,
    "high": 2
  }
}
```
