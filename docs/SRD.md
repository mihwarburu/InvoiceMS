# InvoiceMS — Software/System Requirements & Design Document (SRD)

**Document type:** Architecture & Design Document
**Project:** InvoiceMS
**Date:** 2026-06-17

Companion documents: [SDLC-Roadmap.md](./SDLC-Roadmap.md) (development plan) · [SRS.md](./SRS.md) (functional/non-functional requirements)

---

## 1. Architecture Overview

InvoiceMS follows **Clean (Onion) Architecture**, split across four .NET projects with a strict
dependency direction: outer layers depend on inner layers, never the reverse.

```mermaid
graph TD
    Web["InvoiceMS.Web<br/>Controllers, Razor Views, Helpers (T.cs), Program.cs"]
    Infra["InvoiceMS.Infrastructure<br/>AppDbContext, EF Migrations, Service implementations"]
    App["InvoiceMS.Application<br/>DTOs, Service interfaces (contracts)"]
    Domain["InvoiceMS.Domain<br/>Entities, Enums — no dependencies"]

    Web --> App
    Web --> Infra
    Infra --> App
    Infra --> Domain
    App --> Domain
```

- **Domain**: pure entities (`Vendor`, `Carrier`, `Vehicle`, `Customer`, `Invoice`, `MatchingLog`) and
  enums (`InvoiceStatus`, `InvoiceType`, `MaterialType`). Zero external dependencies — no EF, no ASP.NET.
- **Application**: DTOs (per-entity Create/Edit/List shapes) and service **interfaces**
  (`IVendorService`, `ICarrierService`, `ICustomerService`, `IVehicleService`, `IInvoiceService`,
  `IMatchingService`, `IReportService`). Contains no implementation — only contracts and data shapes.
- **Infrastructure**: `AppDbContext` (EF Core, also hosts ASP.NET Identity tables via
  `IdentityDbContext<IdentityUser>`), EF migrations, and the concrete service implementations that
  contain all business logic (pricing calculation, auto carrier-invoice generation, matching,
  reporting aggregation).
- **Web**: the composition root. `Program.cs` wires up DI, the middleware pipeline, localization,
  Identity, and runs DB migration + admin seeding at startup. Controllers are thin — they call into
  `Application` interfaces and translate results to views; they contain no business rules other than
  file-upload handling and dropdown population.

This separation means business rules (e.g., "a Customer invoice spawns a Carrier invoice," "tax is
15%") live in exactly one place — the `Infrastructure.Services` classes — and are reachable from any
future presentation layer (e.g., a Web API) without duplication.

## 2. Technology Stack

| Concern | Choice | Notes |
|---|---|---|
| Runtime | .NET 8 | `net8.0` target framework across all projects |
| Web framework | ASP.NET Core MVC | Server-rendered Razor views, no SPA/client framework |
| ORM | Entity Framework Core 8 | Code-first, migrations checked into `InvoiceMS.Infrastructure/Migrations` |
| Database | SQLite | File-based; `invoicems.db` in dev, `/app/data/invoicems.db` in the container |
| Auth | ASP.NET Core Identity | Cookie-based; `IdentityUser`/`IdentityRole`, stored in the same `AppDbContext` |
| Excel export | ClosedXML 0.105.0 | Used for General and Material report exports |
| PDF export | QuestPDF 2026.5.0 (Community license) | Used for General report PDF export |
| Client-side | Bootstrap, jQuery, jQuery Validation Unobtrusive | Bundled under `wwwroot/lib` |
| Localization | Custom static dictionary (`Helpers/T.cs`) + cookie culture provider | See §3.4 for the inconsistency with the configured resx pipeline |
| Containerization | Docker, multi-stage (`sdk:8.0` build → `aspnet:8.0` runtime) | No compose file; no declared volumes |

## 3. Component / Module Design

### 3.1 Domain layer
Entities are intentionally "dumb" — properties only, no behavior, no validation attributes (validation
lives on Application-layer DTOs via `DataAnnotations`). Relationships:
- `Carrier 1—* Vehicle`, `Carrier 1—* Invoice`
- `Vendor 1—* Invoice`
- `Customer 1—* Invoice` (optional — `CustomerId` is nullable since Vendor/Carrier invoices don't need one)
- `Vehicle 1—* Invoice`
- `Invoice 1—1 MatchingLog` (cascade delete: deleting an Invoice removes its MatchingLog)
- `Invoice 1—1 Invoice` (self-referencing `ParentInvoiceId`/`CarrierInvoice` — see §5)

### 3.2 Application layer
One DTO set per entity (`Create*Dto`, `Edit*Dto`, `*Dto` for read, plus `*FilterDto` for list/report
queries). DTOs carry `DataAnnotations` validation (`[Required]`, `[Range]`, `[MaxLength]`) that drives
both server-side `ModelState` validation and client-side `jquery-validation-unobtrusive`. Service
interfaces define the only contract `Web` is allowed to call into:

| Interface | Responsibility |
|---|---|
| `IVendorService` / `ICarrierService` / `ICustomerService` | Master data CRUD + soft activate/deactivate |
| `IVehicleService` | Vehicle CRUD + plate-number search/lookup used by the Invoice form |
| `IInvoiceService` | Invoice CRUD, pricing calculation, Customer→Carrier auto-generation |
| `IMatchingService` | Matching workflow read/write, `MatchingLog` upsert |
| `IReportService` | General/Material/Entity report aggregation |

### 3.3 Infrastructure layer
All interfaces above have a single EF-Core-backed implementation in `Infrastructure/Services`. Key
design points:
- Services take `AppDbContext` directly via constructor injection (no repository abstraction layer —
  EF Core's `DbContext` *is* the repository here, which is a reasonable simplification at this scale).
- Read-heavy queries (`ReportService`, `MatchingService.GetForMatchingAsync`) use `.AsNoTracking()` to
  avoid unnecessary EF change-tracking overhead.
- `MatchingService.MatchAsync` uses EF Core's `ExecuteUpdateAsync` (bulk update, bypasses change
  tracking) to apply the invoice field corrections and status change in one round trip.
- `InvoiceService` is the only service with multi-entity transactional behavior: creating a Customer
  invoice performs two `SaveChangesAsync` calls (first the Customer invoice, then the derived Carrier
  invoice) within the same request — both writes succeed or the request fails before the second write,
  but there is no explicit DB transaction wrapping both `SaveChangesAsync` calls today.

### 3.4 Web layer
- `Program.cs` is the single composition root: registers all `Application` interfaces against their
  `Infrastructure` implementations, configures EF Core (SQLite), ASP.NET Identity (password policy,
  cookie paths), and `RequestLocalizationOptions` (ar/en, default ar, cookie provider).
- **Design inconsistency to be aware of:** `Program.cs` configures the standard ASP.NET Core
  localization pipeline (`AddLocalization(ResourcesPath: "Resources")`, `RequestLocalizationOptions`)
  but no `.resx` resource files exist in the project. Actual string translation happens entirely
  through the static `Helpers/T.cs` dictionary called directly from Razor views (`T.Get(key, culture)`
  using the current `CultureInfo`). The configured pipeline only ends up being used for *culture
  detection* (via the cookie provider) — the resx-based `IStringLocalizer` mechanism it would normally
  enable is unused. This works but is a maintenance trap: a future contributor reasonably expecting
  `.resx`/`IStringLocalizer` to be "the" localization mechanism will not find any of the actual UI
  strings there.
- Controllers follow a consistent thin-controller pattern: populate dropdowns from master-data
  services, delegate all calculation/persistence to the relevant `Application` service, redirect with
  `TempData["Success"]` on success.
- Startup also runs `db.Database.Migrate()` and seeds the `Admin`/`User` roles plus a default Admin
  account (`admin@invoicems.com` / `Admin@123`) every time the app starts, if not already present.

## 4. Data Design — Entity Relationship Diagram

```mermaid
erDiagram
    Vendor ||--o{ Invoice : "supplies"
    Carrier ||--o{ Vehicle : "owns"
    Carrier ||--o{ Invoice : "transports"
    Vehicle ||--o{ Invoice : "used on"
    Customer ||--o{ Invoice : "buys"
    Invoice ||--o| MatchingLog : "has"
    Invoice ||--o| Invoice : "Customer invoice spawns Carrier invoice (ParentInvoiceId)"

    Vendor {
        Guid Id
        string Name
        string TaxId
        bool IsActive
    }
    Carrier {
        Guid Id
        string Name
        string NationalId
        bool IsActive
    }
    Vehicle {
        Guid Id
        string PlateNumber
        Guid CarrierId
        bool IsActive
    }
    Customer {
        Guid Id
        string Name
        string TaxId
        bool IsActive
    }
    Invoice {
        Guid Id
        string InvoiceNumber
        DateTime InvoiceDate
        string InvoiceType
        string MaterialType
        decimal Weight
        decimal UnitPrice
        decimal Total
        decimal Tax
        decimal TotalAfterTax
        decimal TransportPrice
        string Status
        Guid VendorId
        Guid CarrierId
        Guid VehicleId
        Guid CustomerId
        Guid ParentInvoiceId
    }
    MatchingLog {
        Guid Id
        Guid InvoiceId
        DateTime MatchedAt
        bool OriginalReceived
        string Discrepancies
        string Notes
    }
```

All foreign keys use `DeleteBehavior.Restrict` except `MatchingLog → Invoice`, which cascades — i.e.,
Vendors/Carriers/Vehicles/Customers cannot be hard-deleted while referenced by an Invoice (consistent
with the soft-delete-only design in SRS §3.3), but deleting an Invoice removes its MatchingLog.

## 5. Key Sequence — Customer Invoice with Auto-Generated Carrier Invoice

```mermaid
sequenceDiagram
    actor U as User
    participant C as InvoicesController
    participant S as InvoiceService
    participant DB as AppDbContext (SQLite)

    U->>C: POST /Invoices/Create (type=Customer, weight, unitPrice, transportPrice, vehicleId, ...)
    C->>S: CreateAsync(dto)
    S->>DB: Any invoice with this InvoiceNumber?
    DB-->>S: No
    S->>S: Total = UnitPrice * Weight; Tax = round(Total*0.15,2); TotalAfterTax = Total+Tax
    S->>DB: Insert Customer Invoice
    DB-->>S: Saved (Id = X)
    Note over S: InvoiceType == Customer triggers auto-generation
    S->>S: CarrierTotal = TransportPrice * Weight; CarrierTax = round(CarrierTotal*0.15,2)
    S->>DB: Insert Carrier Invoice (Number = "<orig>-T", ParentInvoiceId = X)
    DB-->>S: Saved
    S-->>C: Return Customer Invoice Id
    C-->>U: Redirect to Details (shows link to generated Carrier invoice)
```

## 6. Security Design

| Mechanism | Implementation |
|---|---|
| Authentication | ASP.NET Core Identity, cookie-based; login path `/Account/Login` |
| Authorization | `[Authorize]` on all business controllers; `[Authorize(Roles = "Admin")]` on `AdminController` only |
| CSRF protection | `[ValidateAntiForgeryToken]` on every state-changing POST action |
| Password policy | Min length 6, requires a digit; uppercase/special characters not required (`Program.cs`) |
| Transport security | `UseHttpsRedirection()` + `UseHsts()` outside Development |
| File upload validation | Extension allow-list only (`.jpg`, `.jpeg`, `.png`, `.pdf`); files renamed to a new GUID on disk, preventing path traversal via filename, but **not** validated by content/MIME sniffing |
| Self-protection | Admin cannot deactivate/demote/delete their own account |

**Known gaps** (tracked in [SDLC-Roadmap.md](./SDLC-Roadmap.md) Risk Register):
- A fixed default Admin account (`admin@invoicems.com` / `Admin@123`) is created in `Program.cs` on
  every startup if it doesn't already exist. This is convenient for first-run setup but is a real
  credential exposure if the source/image is accessible and the password is never changed in production.
- `PasswordSignInAsync(..., lockoutOnFailure: false)` — no automatic lockout after repeated failed
  login attempts, so there is no built-in brute-force throttling.
- The displayed password-hint text (uppercase/number/symbol) does not match the enforced policy
  (digit + 6 chars only) — see SRS FR-1.4.

## 7. Deployment Architecture

```
┌─────────────────────────────────────────────┐
│ Docker image (mcr.microsoft.com/dotnet/aspnet:8.0) │
│                                               │
│  InvoiceMS.Web.dll  (listens on :8080)        │
│  ├─ /app/data/invoicems.db   (SQLite)         │
│  └─ /app/wwwroot/uploads     (scanned images) │
└─────────────────────────────────────────────┘
```

- Single-stage runtime image built from a multi-stage Dockerfile (`sdk:8.0` build →`aspnet:8.0` run).
- The container creates `/app/data` and `/app/wwwroot/uploads` directories at build/runtime, but **no
  volume is declared** in the Dockerfile and **no compose file exists** in the repository — whoever
  deploys this image is responsible for mounting persistent storage at those two paths, or both the
  database and every uploaded invoice scan are lost on container recreation.
- The app is a single instance/process design: SQLite does not support multiple concurrent writers
  well, so this architecture does not horizontally scale past one running instance without first
  migrating to a server-based RDBMS (see Roadmap Phase 4).
- DB schema migration and admin/role seeding both run automatically at process startup
  (`Program.cs`), which is convenient for a single-instance deployment but would race if multiple
  instances started concurrently against the same database file.

## 8. Design Decisions & Rationale

| Decision | Rationale | Trade-off accepted |
|---|---|---|
| Clean Architecture with 4 projects | Keeps business rules (pricing, auto-generation, matching) out of controllers and reusable from any future presentation layer | More ceremony (DTOs + interfaces) than a single-project CRUD app needs at this scale |
| SQLite | Zero-config, file-based, trivial to develop against and to seed/reset locally | No good story for concurrent multi-writer scale or built-in replication/backup |
| No repository abstraction over EF Core | `DbContext` already is a reasonably-scoped unit-of-work/repository; an extra abstraction would add indirection without adding testability benefit, since EF Core is already mockable/in-memory-testable | Services are coupled to EF Core APIs directly (acceptable trade at this scale) |
| Soft-delete (`IsActive`) instead of hard delete for master data | Vendors/Carriers/Customers/Vehicles are referenced by historical invoices; hard-deleting them would orphan financial history | Requires deliberate filtering wherever "active only" is the intended meaning — currently **not** applied to invoice-creation dropdowns (tracked gap) |
| Custom static `T.cs` dictionary instead of `.resx` + `IStringLocalizer` | Fast to add new strings without regenerating designer files; works fine for a 2-language, view-driven app | Bypasses the localization pipeline already configured in `Program.cs`, creating the inconsistency noted in §3.4 |
| Auto-generate Carrier invoice from Customer invoice | Encodes a real business rule (every sale implies a transport cost) directly into the data model via `ParentInvoiceId`, ensuring the two invoices can never drift apart in identity | Adds a second `SaveChangesAsync` without an explicit wrapping transaction (tracked as a Phase 2 hardening item) |

## 9. Recommended Design Improvements (forward-looking)

These are architecture-level follow-ups to pair with the Roadmap's Phase 2+ items:
1. Wrap the Customer-invoice + auto-generated Carrier-invoice writes in an explicit EF Core transaction.
2. Decide and converge on one localization mechanism (most likely: keep `T.cs`, and remove the unused
   `AddLocalization`/resx wiring to avoid confusing future contributors — or migrate fully to
   `IStringLocalizer` if the team prefers the standard pipeline).
3. Introduce a thin integration-test harness using EF Core's SQLite in-memory provider to test
   `InvoiceService`/`MatchingService`/`ReportService` business logic without a real file-backed DB.
4. Add a configuration-driven tax rate (even a simple `appsettings.json` value) instead of the
   hardcoded `0.15m` constant, so a future rate change doesn't require a code deployment.
5. Add explicit `IsActive == true` filtering wherever master-data entities are offered as selectable
   options for new invoices.
