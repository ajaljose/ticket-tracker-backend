# Ticket Tracker Backend

A production-quality REST API backend for **Ticket Tracker**, built with ASP.NET Core (.NET 11), Entity Framework Core 11, and Azure SQL Database.

## Overview

The backend exposes REST endpoints to create, list (with status filtering, title search, and pagination), inspect, update, soft-delete, and summarize support tickets.

### Architecture Flow

```text
Controller (TicketsController) -> Service (ITicketService / TicketService) -> EF Core (AppDbContext) -> Azure SQL Database
```

- **Controllers (`TicketsController`)** remain thin: they handle HTTP routing, model binding, and HTTP status mapping (`200`, `201`, `204`, `400`, `404`, `500`) using `ProblemDetails` / `ValidationProblemDetails`.
- **Service layer (`TicketService`)** owns input normalization/validation, UTC timestamps, soft-delete semantics, database-side filtering/searching/pagination, and `GroupBy` summary aggregation.
- **Data layer (`AppDbContext`)** defines schema constraints, default values, SQL check constraints, global soft-delete query filters, and indexes via Fluent API.
- **DTO isolation:** EF Core entities are never returned directly from API endpoints.

---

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
│   │   ├── 20261205050823_AddTicketSoftDelete.cs
│   │   ├── 20261205050823_AddTicketSoftDelete.Designer.cs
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

---

## How to Set Up and Run

### Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/) (`11.0.100` or later)
- EF Core CLI (`dotnet-ef` `11.0.0`):
  ```bash
  dotnet tool install --global dotnet-ef --version 11.0.0
  ```
  *(On macOS zsh, ensure `~/.dotnet/tools` is on your `PATH`, or invoke `~/.dotnet/tools/dotnet-ef` directly.)*
- An Azure SQL Database instance (with your client IP allowed in its firewall rules)

### 1. Restore & Build

```bash
dotnet restore TicketTracker.slnx
dotnet build TicketTracker.slnx
```

### 2. Configure Azure SQL via User Secrets

Connection strings are read from `ConnectionStrings:DefaultConnection`. Real credentials are never committed in `appsettings.json`.

User Secrets is already initialized in `TicketTracker.Api.csproj`. Set your Azure SQL connection string:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=tcp:<your-server>.database.windows.net,1433;Initial Catalog=<your-db>;Persist Security Info=False;User ID=<your-user>;Password=<your-password>;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;" --project TicketTracker.Api
```

For non-development deployments, provide `ConnectionStrings__DefaultConnection` and `Cors__AllowedOrigins__0` via environment variables or Azure App Service / Key Vault configuration.

### 3. Apply Database Migrations

Migrations are **not** run automatically on application startup. Apply all pending migrations (`InitialCreate` and `AddTicketSoftDelete`) before starting the API:

```bash
dotnet ef database update --project TicketTracker.Api --startup-project TicketTracker.Api
```

To create a new migration after schema changes:

```bash
dotnet ef migrations add <MigrationName> --project TicketTracker.Api --startup-project TicketTracker.Api
```

### 4. Run the API

```bash
dotnet run --project TicketTracker.Api
```

Default URLs (from `TicketTracker.Api/Properties/launchSettings.json`):

- **HTTP profile:** `http://localhost:5285`
- **HTTPS profile** (`dotnet run --project TicketTracker.Api --launch-profile https`): `https://localhost:7107` and `http://localhost:5285`
- **Swagger UI (Development):** `http://localhost:5285/swagger`
- **OpenAPI Spec JSON (Development):** `http://localhost:5285/openapi/v1.json`

CORS allows `http://localhost:5173` by default in `appsettings.Development.json` for the React frontend. HTTPS redirection is disabled in Development so HTTP CORS preflight requests from `http://localhost:5173` to `http://localhost:5285` succeed cleanly.

### 5. Swagger / OpenAPI Documentation

Interactive API documentation is configured in `TicketTracker.Api/Program.cs` and enabled only when `ASPNETCORE_ENVIRONMENT=Development` (the default in `launchSettings.json`):

- **Swagger UI (HTTP):** `http://localhost:5285/swagger`
- **Swagger UI (HTTPS profile):** `https://localhost:7107/swagger`
- **OpenAPI Spec JSON:** `http://localhost:5285/openapi/v1.json` (or `https://localhost:7107/openapi/v1.json`)

**Implementation details:**
- `Microsoft.AspNetCore.OpenApi` (`11.0.0`) generates the `/openapi/v1.json` schema from `TicketsController` routes, DTO validation attributes, and `[ProducesResponseType]` metadata.
- `Swashbuckle.AspNetCore.SwaggerUI` (`11.0.1`) serves the interactive UI at `/swagger` configured with `SwaggerEndpoint("/openapi/v1.json", "Ticket Tracker API v1")`.
- In non-development environments (`IsDevelopment() == false`), both `MapOpenApi()` and `UseSwaggerUI()` are skipped so the spec and UI are not exposed publicly in production.
- You can also exercise endpoints directly from `TicketTracker.Api/TicketTracker.Api.http`.

### 6. Run Unit Tests

```bash
dotnet test TicketTracker.slnx
```

The test suite (`TicketServiceTests.cs`) runs 28 xUnit tests using EF Core InMemory (`Microsoft.EntityFrameworkCore.InMemory`), verifying CRUD, soft delete, filtering, case-insensitive search, pagination, summary aggregations, and validation rules without requiring a live Azure SQL connection.

---

## Technology Choices & Why

| Choice | Why |
| --- | --- |
| **ASP.NET Core (.NET 11) Web API with Controllers** | Provides predictable attribute routing, automatic `[ApiController]` model validation (`ValidationProblemDetails`), and clean separation from the service layer without minimal-API boilerplate bloat. |
| **Layered architecture (`Controller -> ITicketService -> AppDbContext`)** | Keeps HTTP concerns out of business logic while avoiding unnecessary abstractions like generic repositories over EF Core (`DbContext` already implements Unit of Work / Repository). |
| **Entity Framework Core 11 + Azure SQL Server** | Gives strongly typed LINQ queries, Fluent API constraints (`HasMaxLength`, `HasCheckConstraint`, indexes), `EnableRetryOnFailure` transient fault handling for Azure SQL, and deterministic schema migrations. |
| **Global soft delete (`IsDeleted`, `DeletedAt`, `HasQueryFilter`)** | Prevents accidental data loss while keeping all queries (`GET`, `PUT`, `DELETE`, `summary`) automatically excluding deleted records without repeating `.Where(t => !t.IsDeleted)` everywhere. |
| **Database-side pagination & `GroupBy` summary aggregation** | Uses SQL `COUNT`/`OFFSET-FETCH` and `GROUP BY` projections with `AsNoTracking()` so memory usage stays constant regardless of table size. |
| **`Microsoft.AspNetCore.OpenApi` + `Swashbuckle.AspNetCore.SwaggerUI`** | Combines .NET's built-in OpenAPI document generator (`/openapi/v1.json`) with Swagger UI (`/swagger`) without OpenAPI schema version conflicts. |
| **`AddProblemDetails()` + `IExceptionHandler` (`GlobalExceptionHandler`)** | Standardizes `400`, `404`, and `500` error payloads as RFC `ProblemDetails`, logging full exceptions server-side while never leaking connection strings or stack traces to clients. |
| **xUnit + EF Core InMemory** | Enables fast, isolated unit tests (`Guid`-named in-memory DBs per test) that run locally or in CI without needing SQL Server / Docker on Apple Silicon. |

---

## Assumptions

- **Single-workspace / unauthenticated scope:** Authentication, user accounts, and role-based authorization are not included; all endpoints are open for local and assessment evaluation.
- **Canonical domain values:** Statuses are `open`, `in-progress`, and `resolved`; priorities are `low`, `medium`, and `high`. Input matching is case-insensitive and normalized to lowercase before persisting.
- **Full replacement on `PUT /api/tickets/{id}`:** `PUT` expects `title`, `status`, and `priority` (plus optional `description`) rather than partial patching.
- **UTC timestamps:** All `CreatedAt`, `UpdatedAt`, and `DeletedAt` timestamps are generated and stored as UTC (`DateTime.UtcNow`).
- **Migrations run explicitly:** Schema updates are applied manually via `dotnet ef database update` rather than auto-migrating on app startup (safer for multi-instance or production Azure SQL deployments).
- **InMemory vs. Azure SQL fidelity:** EF Core InMemory tests validate service logic and query composition, not SQL Server-specific check constraints, collations, or index execution plans.
- **Pagination bounds:** `page` defaults to `1`, `pageSize` defaults to `10` and is capped at `100` to prevent unbounded queries.

---

## What I Would Improve With More Time

1. **Integration tests against real SQL Server:** Add `WebApplicationFactory<Program>` + Testcontainers (or an ephemeral Azure SQL test DB in CI) to verify HTTP routing, CORS headers, `ProblemDetails` serialization, SQL check constraints, and SQL Server collation behavior end-to-end.
2. **Authentication & Authorization:** Add JWT Bearer / Microsoft Entra ID authentication, per-user or role-based policies, and audit fields (`CreatedBy`, `UpdatedBy`, `DeletedBy`).
3. **Partial updates (`PATCH`) & Optimistic Concurrency:** Support `PATCH /api/tickets/{id}` for status-only transitions and add a SQL `rowversion` concurrency token (`[Timestamp]`) to prevent lost updates on concurrent edits.
4. **Restore & Audit endpoints:** Add `POST /api/tickets/{id}/restore` (using `IgnoreQueryFilters()`) and optional admin visibility into soft-deleted tickets.
5. **Observability & Health Checks:** Add `/health` (with `AddDbContextCheck<AppDbContext>()`), structured logging (Serilog / OpenTelemetry), and rate limiting middleware.
6. **Sorting & Multi-field Filtering:** Extend `GET /api/tickets` with `priority` filtering and allowlisted sort fields (`createdAt`, `updatedAt`, `priority`).

---

## API Endpoints Reference

All endpoints return `application/json` and `ProblemDetails` / `ValidationProblemDetails` on errors (`400`, `404`, `500`).

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/api/tickets` | List tickets with optional `status`, `search`, `page` (default `1`), `pageSize` (default `10`, max `100`) |
| `GET` | `/api/tickets/{id}` | Get a single non-deleted ticket by ID (`404` if missing or soft-deleted) |
| `POST` | `/api/tickets` | Create a new ticket (`title` required max 120, `description` optional max 1000, `priority` low/medium/high) |
| `PUT` | `/api/tickets/{id}` | Update `title`, `description`, `status` (`open`, `in-progress`, `resolved`), and `priority` |
| `DELETE` | `/api/tickets/{id}` | Soft-delete a ticket (`204 No Content`, or `404` if missing / already deleted) |
| `GET` | `/api/tickets/summary` | Total count plus counts grouped by status and priority via DB-side `GROUP BY` |
