# Architecture & Leadership Note

## 1. Solution Structure & Business Logic Placement
This API follows a **pragmatic Clean Architecture** with four focused projects:
- **`ShippingErp.Domain`**: Pure C# entities (`Shipment`, `ShipmentStatusHistory`), enums, and domain exceptions. Core business invariants—date ordering, non-negative financials, workflow state transitions (`AllowedTransitions`), profit calculation (`EstimatedProfit`), and delay detection (`IsDelayed`)—live directly inside `Shipment`.
- **`ShippingErp.Application`**: Use-case orchestration (`Services/ShipmentService`), abstractions (`Interfaces/`), DTOs, and input validation (`Validators/` using FluentValidation). No EF Core or ASP.NET Core dependencies.
- **`ShippingErp.Infrastructure`**: EF Core `ShippingErpDbContext` for SQL Server, Fluent API configurations (indexes, check constraints, decimal precision, `RowVersion`), `ShipmentRepository` (database-level `IQueryable` filtering/sorting/paging/aggregation), and `ShipmentNumberGenerator`.
- **`ShippingErp.API`**: Thin `Controllers/ShipmentsController` (zero business logic), global `IExceptionHandler` returning RFC 7807 `ProblemDetails`, Swagger/OpenAPI, and DI composition root (`Program.cs`).

**Why this structure?** Every layer has one clear reason to change, the domain rules can be unit-tested without a database, and junior/mid engineers can immediately find where to put new validation, endpoints, or queries.

## 2. Modular Monolith vs. Microservices
I would **start as a Modular Monolith** with strict module boundaries (e.g., `Shipments`, `Crm`, `Billing`, `Payments`, `Customs`, `Reporting`), each owning its own DbContext schema and internal services while communicating via in-process interfaces or domain events.

- **Why:** Early-stage ERP teams lose huge velocity to distributed transactions, network latency, deployment complexity, and duplicated boilerplate. A modular monolith delivers clean boundaries, simple debugging, and ACID transactions on day one.
- **Triggers to extract a microservice:**
  1. Independent scaling bottlenecks (e.g., heavy document processing, tracking webhook ingestion, or reporting analytics).
  2. Different deployment cadence or regulatory isolation (e.g., payment gateway/PCI scope).
  3. Multiple teams stepping on each other's releases despite clear module ownership.

## 3. Data Consistency Across Shipment, Billing & Payment Modules
Within a modular monolith, modules share a single SQL Server instance (separate schemas) and can wrap critical operations in a transaction when truly required. As modules decouple, I would **avoid distributed 2PC transactions** and use:
- **Transactional Outbox Pattern:** When a shipment transitions to `Delivered` or `Closed`, write the status change and an integration event (`ShipmentDeliveredEvent`) into an `OutboxMessages` table in the same local transaction.
- **Background dispatcher + Idempotent consumers:** A worker publishes outbox events to a message broker (Azure Service Bus / RabbitMQ). Billing consumes the event and generates an invoice idempotently using `ShipmentId` as a unique correlation key.
- **Compensating actions / Saga:** If downstream payment capture or invoicing fails, emit a compensating event and surface the exception on an operations queue rather than rolling back a physical shipment delivery.

## 4. Preventing Duplicate Requests & Concurrent Updates
- **Duplicate creation requests (Idempotency):**
  - Database-level **unique index** on `ShipmentNumber` (implemented here, catching SQL errors `2601`/`2627` as `409 Conflict`).
  - In production, add an **`Idempotency-Key` HTTP header** stored in an `IdempotencyRecords` table (unique key + request hash + cached response) with a TTL (e.g., 24 hours), so retried `POST` requests safely return the original `201` response.
- **Concurrent updates by two users (Optimistic Concurrency):**
  - Implemented via SQL Server **`rowversion`** (`IsRowVersion()` on `Shipment.RowVersion`). EF Core includes it in the `UPDATE ... WHERE RowVersion = @orig` clause.
  - If two users update the same shipment simultaneously, the second write throws `DbUpdateConcurrencyException`, which `GlobalExceptionHandler` maps to `409 Conflict` with a clear retry message.

## 5. Supporting Millions of Shipments & Heavy Reporting
- **Operational queries (OLTP):**
  - Enforce **keyset (cursor) pagination** (`WHERE (CreatedAt, Id) < (@lastDate, @lastId)`) instead of deep `OFFSET` once tables pass hundreds of thousands of rows.
  - Add targeted **covering composite indexes** matching real filter patterns (e.g., `(BranchId, Status, ExpectedArrivalDate)`), use `AsNoTracking()` for reads, and project directly to DTOs with `.Select(...)`.
  - **Table partitioning** by year/quarter on `CreatedAt` and archiving closed/cancelled shipments older than 2–3 years.
- **Management reports (OLAP):**
  - Route heavy summaries and exports to a **SQL Server read replica**.
  - Maintain **pre-aggregated summary tables / materialized views** updated incrementally (or via change feed / scheduled jobs) instead of scanning millions of rows per dashboard refresh.
  - Cache short-lived dashboard responses in Redis (e.g., 30–60s TTL) with event-driven invalidation where needed.
  - Use background jobs for large CSV/Excel exports and stream results to blob storage.

## 6. Security, Access Control, Audit, Secrets & Monitoring
- **Branch-level data access & roles:** Authenticate via OIDC/JWT (Entra ID / Auth0 / Duende IdentityServer). Carry `branch_ids` and role claims (`Operations`, `BranchManager`, `Finance`, `Admin`). Enforce **EF Core global query filters** (or mandatory specification predicates) scoped by the user's authorized branches so cross-branch leakage is prevented by default.
- **Audit history:** Append-only `ShipmentStatusHistories` (implemented here) plus a centralized `AuditLogs` table for field-level diffs (`Actor`, `Timestamp`, `Entity`, `OldValue`, `NewValue`, `CorrelationId`).
- **Secrets management:** Never commit secrets in `appsettings.json`. Use **Azure Key Vault / AWS Secrets Manager** with Managed Identity in production, and `dotnet user-secrets` locally.
- **Logging & monitoring:** Structured JSON logging (Serilog) enriched with `CorrelationId`/`TraceId`, exported with **OpenTelemetry** (traces, metrics, logs) to Application Insights / Grafana + Prometheus, with alerts on p95 latency, 5xx error spikes, dead-letter queues, and DB connection saturation.

## 7. Organising & Leading a Multi-Module ERP Team
- Organize squads around **vertical business capabilities** (Operations/Shipments, Finance/Billing & Payments, Master Data/CRM) rather than horizontal layers (DB team vs. API team).
- Define **module contracts** (API/DTOs/events) upfront before parallel sprint work so teams don't block each other.
- Run concise **Architecture Decision Records (ADRs)** for cross-cutting choices, weekly cross-team tech syncs, and pair reviews on tricky domain invariants.
- Establish clear **SLOs, on-call runbooks, and blameless post-mortems** so delivery stays sustainable as the ERP grows.

## 8. Coding Standards, PR Practices, Testing & Technical-Debt Controls
- **Standards:** Enforce `.editorconfig`, nullable reference types, `TreatWarningsAsErrors` in CI, Roslyn analyzers, and consistent REST/ProblemDetails conventions.
- **PR practices:** Small, focused PRs (<400 lines) with linked tickets, clear description, passing CI checks, and at least one senior review focusing on business correctness, query plans, and maintainability—not formatting nitpicks.
- **Testing pyramid:** Fast **unit tests** for domain rules and validators, **integration tests** for repositories/API endpoints (Testcontainers or SQLite in-memory), and a slim set of end-to-end smoke tests for critical flows.
- **Technical-debt controls:** Maintain a visible debt backlog with quantified cost/risk, allocate ~15–20% sprint capacity to debt/refactoring, automate dependency vulnerability scans, and track EF query performance regressions in staging.
