# InvoiceMS — Software Requirements Specification (SRS)

**Document type:** Software Requirements Specification (IEEE 830–style)
**Project:** InvoiceMS
**Date:** 2026-06-17
**Status:** Reflects the system as implemented; gaps from the intended behavior are called out explicitly where found.

Companion documents: [SDLC-Roadmap.md](./SDLC-Roadmap.md) (how this gets built/improved) · [SRD.md](./SRD.md) (architecture & design)

---

## 1. Introduction

### 1.1 Purpose
This SRS specifies the functional and non-functional requirements of InvoiceMS, a web application for
managing purchase, sales, and transport invoices for a bulk-material trading business, including a
document-matching workflow and bilingual (Arabic/English) reporting.

### 1.2 Scope
InvoiceMS covers:
- Master data management for Vendors, Carriers, Vehicles, and Customers
- Creation, editing, viewing, and printing of three invoice types: **Vendor**, **Customer**, **Carrier**
- Automatic generation of a Carrier invoice whenever a Customer invoice is created
- A scanned-image-vs-paper-original **matching** workflow with audit logging
- Dashboard KPIs and three report types (General, Material, Entity) with Excel/PDF export
- User authentication, registration, and Admin-only user management (roles: Admin, User)
- Bilingual UI (Arabic default, English) with RTL layout support

Out of scope (not present in the system today): payment processing, external accounting/ERP
integration, email/SMS notifications, multi-tenant/multi-company support, mobile apps, public APIs.

### 1.3 Definitions, Acronyms, and Abbreviations

| Term | Meaning |
|---|---|
| Vendor | Supplier the business buys material from |
| Customer | Buyer the business sells material to |
| Carrier | Transport company that moves material; owns one or more Vehicles |
| Vehicle | A truck identified by a unique plate number, belonging to one Carrier |
| Material Type | Size grade of the traded material: `3/8`, `4/8`, `1/8` (stored as `ThreeEighths`/`FourEighths`/`OneEighth`) |
| Invoice Type | `Vendor`, `Customer`, or `Carrier` — which party the invoice is billed to/from |
| Invoice Status | `AwaitingOriginal` (default) → `Matched` (after the matching workflow completes) |
| Matching | The workflow of comparing a scanned invoice image against system data and confirming/correcting it, producing a `MatchingLog` entry |
| Parent/Carrier Invoice link | A Customer invoice's auto-generated Carrier invoice is linked via `ParentInvoiceId` |
| RTL | Right-to-left text layout, used for Arabic |
| DTO | Data Transfer Object |
| VAT | Value-Added Tax — fixed at 15% in this system |

### 1.4 References
No external standards documents are referenced. This SRS is derived directly from the implemented
codebase (`InvoiceMS.Domain`, `InvoiceMS.Application`, `InvoiceMS.Infrastructure`, `InvoiceMS.Web`).

### 1.5 Overview
Section 2 describes the product at a high level. Section 3 lists functional requirements by module.
Section 4 lists non-functional requirements. Section 5 covers external interfaces. Section 6 is the
data dictionary. Section 7 summarizes key use cases.

---

## 2. Overall Description

### 2.1 Product Perspective
InvoiceMS is a standalone, server-rendered ASP.NET Core MVC web application. It is not part of a
larger product suite and has no external system integrations. It persists to a single SQLite database
file and stores uploaded invoice images on local disk under `wwwroot/uploads`.

### 2.2 Product Functions (summary)
- Manage master data: Vendors, Carriers, Vehicles, Customers
- Create/edit/view/print invoices of 3 types with automatic price and tax calculation
- Auto-create a Carrier invoice from a Customer invoice
- Match scanned invoices against system data and log the outcome
- Filter and browse invoices; view dashboard KPIs
- Generate and export (Excel/PDF) General, Material, and Entity reports
- Authenticate users; allow self-registration; manage user accounts and roles (Admin)
- Switch UI language between Arabic (default, RTL) and English

### 2.3 User Classes and Characteristics

| User class | Description | Access |
|---|---|---|
| **User** (default role on registration) | Any authenticated staff member entering/managing invoices, master data, matching, and reports | All controllers/actions marked `[Authorize]` — i.e., **every business feature except User Management** |
| **Admin** | Elevated role for user administration | Everything a User can do, **plus** `/Admin/*` (list/edit/activate-deactivate/delete users, grant/revoke Admin role) |

> **Note on current behavior:** Role separation in this system today is binary and narrow — `Admin`
> only gates user-management screens. There is no distinction between, e.g., data-entry staff and
> matching/approval staff; any logged-in `User` can create, edit, and match any invoice, and manage all
> master data. If the business needs finer-grained separation, that is a Phase 3 backlog item (see
> [SDLC-Roadmap.md](./SDLC-Roadmap.md)), not current behavior.

A default Admin account is seeded on first startup (`admin@invoicems.com`); see SRD §6 for the
associated security note.

### 2.4 Operating Environment
- Server: .NET 8 runtime (ASP.NET Core), Linux or Windows container (Dockerfile targets
  `mcr.microsoft.com/dotnet/aspnet:8.0`)
- Database: SQLite (file-based)
- Client: any modern desktop browser (Bootstrap-based responsive UI; no dedicated mobile app)

### 2.5 Design and Implementation Constraints
- Tax rate is fixed at 15% in code (`InvoiceService.TaxRate = 0.15m`) — not configurable at runtime
- Invoice numbers must be globally unique (enforced by a unique DB index on `InvoiceNumber`)
- Vehicle plate numbers must be globally unique (enforced by a unique DB index on `PlateNumber`)
- UI text must exist in both `ar` and `en` in `T.cs` for any user-facing string
- Uploaded invoice files limited to `.jpg`, `.jpeg`, `.png`, `.pdf`
- Layering must follow Domain → Application → Infrastructure → Web (see SRD)

### 2.6 Assumptions and Dependencies
- Single organization/tenant — no multi-company data isolation exists or is assumed
- Users are trusted internal staff (no public self-service customer portal)
- Local/container disk is assumed available for the SQLite file and uploaded images unless a
  persistent volume or external storage is configured (see SDLC-Roadmap Risk R3)

---

## 3. Specific Requirements (Functional)

Each requirement below is traceable to the controller/service that implements it.

### 3.1 Authentication & Account Management (`AccountController`)

| ID | Requirement |
|---|---|
| FR-1.1 | A visitor can register with email, password, confirm-password, and an optional full name. The system creates an `IdentityUser`, stores the full name as a `GivenName` claim, assigns the `User` role, and signs the user in immediately. |
| FR-1.2 | A registered user can log in with email + password, optionally checking "Remember me," and is redirected to `returnUrl` if provided. |
| FR-1.3 | A logged-in user can log out, ending the session. |
| FR-1.4 | Password policy enforced at registration/reset: minimum 6 characters, must contain a digit; uppercase and special characters are **not** required. *(Note: the password-hint text shown to users states uppercase/number/symbol are required — this is inconsistent with the enforced policy; see Roadmap R9.)* |
| FR-1.5 | An already-authenticated user visiting Login/Register is redirected to the dashboard instead of seeing the form. |

### 3.2 User & Role Management — Admin only (`AdminController`)

| ID | Requirement |
|---|---|
| FR-2.1 | An Admin can view a list of all users with email, full name, Admin flag, and active/inactive status. |
| FR-2.2 | An Admin can edit a user's email, full name (claim), and optionally reset their password. |
| FR-2.3 | An Admin can toggle a user's active status (implemented as an indefinite Identity lockout when deactivated). |
| FR-2.4 | An Admin can grant or revoke the `Admin` role for another user. |
| FR-2.5 | An Admin can permanently delete another user account. |
| FR-2.6 | Self-protection: an Admin **cannot** deactivate, demote, or delete their own account through these screens. |

### 3.3 Master Data Management — Vendors, Carriers, Customers (`VendorsController`, `CarriersController`, `CustomersController`)

| ID | Requirement |
|---|---|
| FR-3.1 | An authenticated user can list, search (by name and, where applicable, tax/national ID), create, and edit Vendors, Carriers, and Customers. |
| FR-3.2 | Each of these entities has an `IsActive` flag, toggled via a dedicated action; there is **no hard delete** for Vendors, Carriers, or Customers. |
| FR-3.3 | Required fields: Name (max 200 chars). Tax ID / National ID are optional, max 50 chars. |
| FR-3.4 | **Known gap:** the active/inactive flag is not currently used to filter selection dropdowns when creating an invoice — a deactivated Vendor/Carrier/Customer remains selectable (see Roadmap R7). |

### 3.4 Vehicle Management (`VehiclesController`)

| ID | Requirement |
|---|---|
| FR-3.5 | An authenticated user can list (with search), create, and edit Vehicles. Each Vehicle has a unique plate number, optional notes, and belongs to exactly one Carrier. |
| FR-3.6 | A Vehicle's active status can be toggled (soft-deactivate, same pattern as §3.3). |
| FR-3.7 | The system exposes plate-number lookup endpoints (`SearchPlate`, `GetByPlate`) used by the Invoice form to auto-fill the Carrier when a plate number is typed/selected, and `GetByCarrier` to list a Carrier's vehicles. |

### 3.5 Invoice Management (`InvoicesController`, `IInvoiceService`)

| ID | Requirement |
|---|---|
| FR-4.1 | A user can create an invoice of type Vendor, Customer, or Carrier, specifying: invoice number (required, unique, ≤100 chars), invoice date (required), material type (required: 3/8, 4/8, or 1/8), weight (required, > 0), unit price (required, > 0), description (optional), an optional scanned image (jpg/jpeg/png/pdf only), a Vendor, a Vehicle (required — determines the Carrier), and optionally a Customer. |
| FR-4.2 | The system computes, server-side (client-supplied values are ignored/recalculated): `Total = UnitPrice × Weight`; `Tax = round(Total × 15%, 2)`; `TotalAfterTax = Total + Tax`. |
| FR-4.3 | **Auto-generation rule:** when an invoice of type **Customer** is created, the system automatically creates a linked **Carrier** invoice in the same transaction: its invoice number is the customer invoice number + `"-T"`, its unit price is the Customer invoice's `TransportPrice`, and its Total/Tax/TotalAfterTax are computed the same way using `TransportPrice × Weight`. The new Carrier invoice's `ParentInvoiceId` points back to the Customer invoice. |
| FR-4.4 | A user can edit an existing invoice; pricing fields are recalculated the same way as creation. If the edited invoice is a Customer invoice with an auto-generated Carrier invoice, that linked Carrier invoice's mirrored fields (number, date, material, weight, transport price, totals, vendor/carrier/vehicle/customer, description, image) are updated to match. |
| FR-4.5 | A user can view full invoice Details, including (for Customer invoices) a link to its auto-generated Carrier invoice. |
| FR-4.6 | A user can open a print-formatted view of an invoice (`Print` action) showing prepared-by/approved-by lines and print date. |
| FR-4.7 | A user can list and filter invoices by invoice number (contains), Vendor, Carrier, Customer, Status, and date range. Results are ordered by invoice date, newest first. |
| FR-4.8 | Creating an invoice with a duplicate invoice number is rejected with a validation error (enforced at the application layer and backed by a unique database index). |

### 3.6 Matching Workflow (`MatchingController`, `IMatchingService`)

| ID | Requirement |
|---|---|
| FR-5.1 | A user can open the Matching screen for any invoice, which displays the scanned invoice image alongside editable fields (invoice number, date, description, total amount) and read-only context (Vendor/Carrier/Customer names). |
| FR-5.2 | Submitting a match: overwrites the invoice's number/date/description with the (possibly corrected) values entered on the matching screen, sets its Status to `Matched`, and records/updates a `MatchingLog` entry with timestamp (UTC), whether the paper original was received, free-text discrepancies, and free-text notes. |
| FR-5.3 | Re-running the matching workflow on an already-matched invoice updates the existing `MatchingLog` row rather than creating a duplicate. |
| FR-5.4 | The invoice ID used for matching is always taken from the URL route, never from a client-supplied hidden field, to prevent tampering with which invoice gets updated. |

### 3.7 Reporting (`ReportsController`, `IReportService`)

| ID | Requirement |
|---|---|
| FR-6.1 | **General Report:** filterable by date range and invoice type; returns invoices split into Pending (`AwaitingOriginal`) and Matched lists, plus summary groupings by Vendor, Carrier, and Customer (invoice count, total amount, total weight), sorted by total amount descending. |
| FR-6.2 | The General Report can be exported to Excel (5 sheets: Awaiting Original, Matched, By Vendor, By Carrier, By Customer) or to PDF (paginated A4 document with the same breakdowns). |
| FR-6.3 | **Material Report:** filterable by year+month, a named period (default: current month), or a custom date range, and optionally by material type, Customer, Vendor, or Carrier. Returns rows grouped by entity name showing weight and total per material size (3/8, 4/8, 1/8) plus combined totals. Defaults to the current month/year if no period is supplied. |
| FR-6.4 | The Material Report can be exported to Excel (3 sheets: By Customer, By Vendor, By Carrier). |
| FR-6.5 | **Entity Report:** for a single chosen entity (a specific Customer, Vendor, or Carrier) and date range, returns a breakdown by material size showing invoice count, weight, total, tax, and total-after-tax. |

### 3.8 Dashboard (`HomeController`)

| ID | Requirement |
|---|---|
| FR-7.1 | The landing page (for any authenticated user) shows: pending vs. matched invoice counts, total amount and weight across all invoices, counts of Vendors/Carriers/Customers, a breakdown of invoice count and total amount by invoice type (Vendor/Customer/Carrier), and the 5 most recent pending invoices. |

### 3.9 Localization (`LanguageController`, `T` helper)

| ID | Requirement |
|---|---|
| FR-8.1 | A user (authenticated or anonymous) can switch the UI language between Arabic (default) and English; the choice is persisted via a cookie and applied on subsequent requests. |
| FR-8.2 | When Arabic is active, the layout renders right-to-left. |
| FR-8.3 | All user-facing strings are resolved through a static translation lookup (`T.Get(key, culture)`), not the standard ASP.NET resource-file (`.resx`) pipeline, even though that pipeline is configured in `Program.cs`. |

---

## 4. Non-Functional Requirements

### 4.1 Performance
- No pagination exists on invoice lists or report result sets today; all matching rows load in one
  query. Acceptable at current data volumes; becomes a constraint as invoice volume grows (tracked in
  Roadmap R10).
- Report aggregation (sums/group-by) for the General and Material reports is performed in memory after
  materializing the filtered invoice set, not in the database.

### 4.2 Security
- All business-data controllers require an authenticated session (`[Authorize]`); user management
  additionally requires the `Admin` role (`[Authorize(Roles = "Admin")]`).
- All state-changing POST actions use anti-forgery tokens (`[ValidateAntiForgeryToken]`).
- Authentication is cookie-based (ASP.NET Identity), redirecting unauthenticated users to `/Account/Login`.
- HTTPS redirection and HSTS are enabled outside the Development environment.
- **Gaps (tracked in Roadmap):** no account lockout on repeated failed logins
  (`lockoutOnFailure: false`); uploaded files are validated by file extension only, not content
  sniffing; a default Admin account with a fixed, source-controlled password is seeded on first run.

### 4.3 Usability
- Bilingual UI (Arabic/English) with RTL layout support for Arabic.
- Responsive layout (Bootstrap) with client-side validation (`jquery-validation-unobtrusive`) mirroring
  server-side `DataAnnotations` rules, so users get immediate feedback before submitting.

### 4.4 Reliability & Availability
- Database schema is migrated automatically on application startup (`db.Database.Migrate()`).
- No documented backup/restore process exists for the SQLite database file or uploaded images.

### 4.5 Maintainability
- Clean Architecture layering (Domain/Application/Infrastructure/Web) keeps business rules out of
  controllers and behind service interfaces, easing future changes (see SRD for details).

### 4.6 Portability
- Ships as a Docker image (multi-stage build, .NET 8 SDK → ASP.NET runtime); connection string differs
  between `appsettings.json` (Development, local file) and `appsettings.Production.json`
  (`/app/data/invoicems.db`).

### 4.7 Compliance
- The 15% VAT rate is hardcoded to match current regulation at the time of writing; must be revisited
  if the applicable tax rate changes, since it is not an admin-configurable setting.
- No formal data-retention or privacy policy is implemented (uploaded ID/contact data such as Tax IDs
  and National IDs is stored indefinitely with no purge mechanism).

---

## 5. External Interface Requirements

| Interface | Description |
|---|---|
| User Interface | Server-rendered Razor views, Bootstrap 5 styling, jQuery + jQuery Validation on the client |
| Hardware | None beyond a standard server/container host and a client device with a modern browser |
| Software | .NET 8 runtime; no external software dependency beyond the NuGet packages listed in SRD §2 |
| Communication | HTTP/HTTPS only; no external API, payment gateway, email/SMS, or ERP integration exists today |
| File system | Uploaded invoice images are written to `wwwroot/uploads` on the host/container filesystem |

---

## 6. Data Dictionary

### Vendor
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| Name | string(200) | Required |
| TaxId | string(50) | Optional |
| ContactInfo | string | Optional |
| Address | string | Optional |
| IsActive | bool | Default true; soft-delete flag |

### Carrier
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| Name | string(200) | Required |
| NationalId | string(50) | Optional |
| ContactInfo | string | Optional |
| IsActive | bool | Default true |

### Vehicle
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| PlateNumber | string(50) | Required, **globally unique** |
| Notes | string | Optional |
| IsActive | bool | Default true |
| CarrierId | Guid | FK → Carrier (required, restrict on delete) |

### Customer
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| Name | string(200) | Required |
| TaxId | string(50) | Optional |
| ContactInfo | string | Optional |
| Address | string | Optional |
| IsActive | bool | Default true |

### Invoice
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| InvoiceNumber | string(100) | Required, **globally unique** |
| InvoiceDate | DateTime | Required |
| InvoiceType | enum | Vendor / Customer / Carrier |
| MaterialType | enum | ThreeEighths / FourEighths / OneEighth |
| ImagePath | string | Path under `/uploads`, optional |
| Status | enum | AwaitingOriginal (default) / Matched |
| Description | string | Optional |
| Weight | decimal(18,3) | Required, > 0 |
| UnitPrice | decimal(18,2) | Required, > 0 |
| Total | decimal(18,2) | Computed: UnitPrice × Weight |
| Tax | decimal(18,2) | Computed: Total × 15%, rounded to 2dp |
| TotalAfterTax | decimal(18,2) | Computed: Total + Tax |
| TransportPrice | decimal(18,2) | Used as UnitPrice basis for the auto-generated Carrier invoice |
| VendorId | Guid | FK → Vendor (required, restrict) |
| CarrierId | Guid | FK → Carrier (restrict) |
| VehicleId | Guid | FK → Vehicle (required, restrict) |
| CustomerId | Guid? | FK → Customer (optional, restrict) |
| ParentInvoiceId | Guid? | Self-referencing FK; set on an auto-generated Carrier invoice, pointing to its source Customer invoice |

### MatchingLog
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| InvoiceId | Guid | FK → Invoice, one-to-one, cascade delete |
| MatchedAt | DateTime | UTC timestamp of last match action |
| OriginalReceived | bool | Whether the paper original was physically received |
| Discrepancies | string | Free text |
| Notes | string | Free text |

### Enumerations
| Enum | Values |
|---|---|
| InvoiceStatus | `AwaitingOriginal`, `Matched` |
| InvoiceType | `Vendor`, `Customer`, `Carrier` |
| MaterialType | `ThreeEighths` (3/8), `FourEighths` (4/8), `OneEighth` (1/8) |

---

## 7. Key Use Case Summaries

### UC-1: Record a sale and its transport cost in one step
**Actor:** User. **Trigger:** Creating an invoice with type = Customer.
**Flow:** User fills in customer, vendor, vehicle (which implies carrier), material, weight, unit
price, and transport price → system saves the Customer invoice → system automatically derives and
saves a linked Carrier invoice (`<number>-T`) priced off the transport price → both invoices start as
`AwaitingOriginal`.
**Why it matters:** this is the system's central automation — it removes a manual, error-prone step
(separately calculating and entering the transport invoice) from the daily workflow.

### UC-2: Reconcile a scanned invoice against the paper original
**Actor:** User. **Trigger:** Opening Matching for an invoice.
**Flow:** User compares the uploaded scan to the system's recorded number/date/description/amount,
corrects any field that doesn't match, optionally records discrepancies/notes and whether the physical
original was received, and confirms → invoice status becomes `Matched`, and a `MatchingLog` audit row
is written or updated.

### UC-3: Produce a monthly material breakdown for the business
**Actor:** User. **Trigger:** Opening the Material Report (defaults to current month).
**Flow:** System groups all matching invoices by entity (customer/vendor/carrier) and material size,
totals weight and amount per size, and renders the result; user can export to Excel for offline use.

### UC-4: Administer user access
**Actor:** Admin. **Trigger:** Opening `/Admin/Users`.
**Flow:** Admin reviews the user list, edits an account (email, name, optional password reset),
toggles active status, or grants/revokes Admin — except on their own account, which is protected from
self-lockout/self-demotion/self-deletion.
