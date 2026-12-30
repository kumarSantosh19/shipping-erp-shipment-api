# Shipping ERP — Shipment Management API

A clean, production-minded **ASP.NET Core Web API** built with **.NET 10**, **Clean Architecture**, and **Entity Framework Core (SQL Server)** for the Lead .NET Developer technical assessment.

---

## Prerequisites
- **.NET 10 SDK** (`10.0.x`)
- **SQL Server** (`Server=localhost` default instance in `appsettings.Development.json`) — Express, Developer, LocalDB, or Docker all work.
- Optional: **EF Core CLI tool** (`dotnet tool install --global dotnet-ef`) to apply migrations from the command line.

---

## Solution Structure
```text
ShippingErp.sln
├── src/
│   ├── ShippingErp.Domain/          # Entities, enums, domain exceptions, workflow rules
│   ├── ShippingErp.Application/     # Interfaces/, Services/, DTOs/, Validators/, Common/
│   ├── ShippingErp.Infrastructure/  # EF Core DbContext (SQL Server), Configurations, Migrations, Repositories, Seed
│   └── ShippingErp.API/             # Controllers/, GlobalExceptionHandler, Program.cs, Swagger, ShippingErp.http
└── tests/
    └── ShippingErp.Tests/           # xUnit unit & repository tests (SQLite in-memory — no live SQL Server required)
```

---

## Database Setup & Running Locally

### 1. Update Connection String (if not using default SQL Server instance)
Edit `src/ShippingErp.API/appsettings.Development.json` (or use `dotnet user-secrets` / environment variable `ConnectionStrings__DefaultConnection`):
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=ShippingErpDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
}
```

### 2. Apply Migrations (SQL Server)
```powershell
dotnet ef database update --project src/ShippingErp.Infrastructure --startup-project src/ShippingErp.API
```
> **Note:** In `Development`, when `SeedSampleData` is `true` (default in `appsettings.Development.json`), startup also runs `MigrateAsync()` and seeds 6 realistic sample shipments (including delayed, closed, active, and cancelled examples) if the database is empty.

### 3. Restore, Build, Run, and Test
```powershell
dotnet restore
dotnet build
dotnet run --project src/ShippingErp.API
dotnet test
```
- **Swagger UI:** `http://localhost:5150/swagger`
- **Sample HTTP requests:** `src/ShippingErp.API/ShippingErp.http`

---

## API Endpoints

| Method | Endpoint | Description |
|---|---|---|
| `POST` | `/api/shipments` | Create a new shipment (`Draft` status). Auto-generates unique `ShipmentNumber` if omitted. |
| `GET` | `/api/shipments/{id}` | Get shipment by ID, including calculated `EstimatedProfit` and `StatusHistory`. |
| `GET` | `/api/shipments` | Search shipments with **database-level** filtering, sorting, and pagination. |
| `PATCH` | `/api/shipments/{id}/status` | Transition shipment status with strict workflow checks and audit history. |
| `GET` | `/api/shipments/summary` | Management summary: total shipments, counts by status, total revenue/cost/profit, and delayed count. |

### Supported Search Filters (`GET /api/shipments`)
`shipmentNumber`, `customerName`, `origin`, `destination`, `mode`, `status`, `branchId`, `assignedEmployeeId`, `departureFrom`, `departureTo`, `arrivalFrom`, `arrivalTo`, `sortBy`, `sortDirection`, `page` (default `1`), `pageSize` (default `20`, max `100`).

---

## Business Rules & Workflow
- **Modes:** `Air`, `Sea`, `Road`, `Rail`
- **Workflow:** `Draft -> Booked -> InTransit -> CustomsClearance -> Delivered -> Closed`
- **Cancellation:** Active pre-delivery states (`Draft`, `Booked`, `InTransit`, `CustomsClearance`) may transition to `Cancelled`.
- **Terminal states:** `Closed` and `Cancelled` cannot transition back to any active status.
- **Estimated profit:** `EstimatedRevenue - EstimatedCost`
- **Delayed shipment:** `ExpectedArrivalDate < UtcNow` and status is **not** `Delivered`, `Closed`, or `Cancelled`.

---

## Assumptions & Known Limitations
- **Cancellation after Delivery:** Assumed `Delivered` shipments represent completed physical delivery and can only transition to `Closed` (disputes would be handled via billing/credit notes in the Billing module).
- **Shipment Number Generation:** Uses a simple collision-checked count-based generator (`SHP-YYYY-NNNNN`). In high-concurrency production, replace this with a SQL Server `SEQUENCE` object.
- **Authentication & Authorization:** Explicitly out of scope per assessment instructions; addressed in [ARCHITECTURE.md](ARCHITECTURE.md).
- **Test Database:** Application targets SQL Server with full EF Core migrations; automated repository tests use **SQLite in-memory** via a test-only `DbContext` adapter so `dotnet test` runs cleanly on any machine without requiring a live SQL Server instance.

---

## Completed vs. Incomplete Requirements

### Completed
- [x] .NET 10 ASP.NET Core Web API with Clean Architecture (`Controllers/`, `Interfaces/`, `Services/`).
- [x] EF Core with SQL Server, Fluent API configurations, unique & filter indexes, check constraints, decimal precision, and optimistic concurrency (`RowVersion`).
- [x] Initial EF Core migration for SQL Server + optional Development sample data seeder.
- [x] Create shipment endpoint (validation, unique number generation/check, negative cost/revenue rejection, arrival > departure check, initial `Draft` status & history).
- [x] Get shipment by ID endpoint with `EstimatedProfit` and ordered `StatusHistory`.
- [x] Searchable, sortable, paginated list endpoint supporting all 10 filter types at the database `IQueryable` level.
- [x] Dedicated status update endpoint with strict workflow enforcement and history recording (`PreviousStatus`, `NewStatus`, `ChangedAt`, `ChangedByEmployeeId`, optional `Remarks`).
- [x] Management summary endpoint with DB-level aggregations and delayed shipment calculation.
- [x] Consistent RFC 7807 `ProblemDetails` error handling via `IExceptionHandler` with no stack trace leaks.
- [x] FluentValidation + Domain invariants kept completely outside controllers.
- [x] 16 automated xUnit tests covering domain workflow, service validation/conflicts, DB-level search/paging, status-history persistence, and summary/delayed counts.
- [x] Swagger/OpenAPI UI + `ShippingErp.http` sample requests.
- [x] `ARCHITECTURE.md` answering all 8 architecture & leadership questions.

### Intentionally Out of Scope (Explained in `ARCHITECTURE.md`)
- [ ] Authentication / Authorization & branch-level query filters
- [ ] Full user-management module
- [ ] Message brokers / Outbox worker
- [ ] Redis / distributed caching
- [ ] Microservices decomposition

---

## AI Tools & Reused Code Disclosure
This solution was designed and scaffolded with assistance from **Google Antigravity (AI coding assistant)** under candidate review and direction. All architectural decisions, business rules, EF Core configurations, tests, and documentation were structured and verified against the assessment requirements.
