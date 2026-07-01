# InvoiceMS — Complete System Functionality Reference

> Quarry & aggregate trading + transport system with Saudi VAT compliance.
> Built on ASP.NET Core MVC, Entity Framework Core (SQLite), ASP.NET Core Identity.

---

## Table of Contents

1. [Architecture Overview](#1-architecture-overview)
2. [Authentication & User Management](#2-authentication--user-management)
3. [Carriers](#3-carriers)
4. [Vendors](#4-vendors)
5. [Customers](#5-customers)
6. [Vehicles](#6-vehicles)
7. [Invoices](#7-invoices)
8. [Invoice Matching](#8-invoice-matching)
9. [Reports](#9-reports)
10. [Dashboard (Home)](#10-dashboard-home)
11. [Data Model Reference](#11-data-model-reference)
12. [Business Rules & Calculations](#12-business-rules--calculations)
13. [URL / Route Reference](#13-url--route-reference)

---

## 1. Architecture Overview

```
InvoiceMS.sln
├── InvoiceMS.Domain          — Entities, Enums (no dependencies)
├── InvoiceMS.Application     — DTOs, Service Interfaces
├── InvoiceMS.Infrastructure  — EF Core DbContext, Service Implementations
└── InvoiceMS.Web             — ASP.NET Core MVC Controllers, Views, Startup
```

**Stack:**
- Runtime: ASP.NET Core (.NET 8)
- Database: SQLite via Entity Framework Core (auto-migrates on startup)
- Auth: ASP.NET Core Identity (roles: `Admin`, `User`)
- UI: Razor Views, Bootstrap, localization (Arabic default / English)
- Export: ClosedXML (Excel), QuestPDF (PDF)

**Startup behaviour (`Program.cs`):**
- Runs all pending EF migrations automatically.
- Seeds roles `Admin` and `User` if missing.
- Seeds a default admin account (`admin@invoicems.com` / `Admin@123`) if it does not exist.
- In production, creates `/app/data` directory for the SQLite file.

---

## 2. Authentication & User Management

### 2.1 Login (`/Account/Login`)

| Field | Notes |
|---|---|
| Email | Required |
| Password | Required |
| Remember me | Optional persistent cookie |

On success → redirects to `/` (or `returnUrl`).
On failure → shows "Invalid email or password."
Already-authenticated users are redirected away from the login page.

### 2.2 Register (`/Account/Register`)

| Field | Notes |
|---|---|
| Email | Required, becomes username |
| Full name | Optional, stored as `GivenName` claim |
| Password | Min 6 chars, must contain a digit |
| Confirm password | Must match |

New accounts are assigned role `User` and signed in immediately.

### 2.3 Logout (`POST /Account/Logout`)

Clears the authentication cookie, redirects to `/Account/Login`.

---

### 2.4 Admin — User Management (`/Admin/Users`) — Admin role required

The admin panel lists all registered users with their email, full name, role, and active status.

**Actions available per user:**

| Action | Route | Notes |
|---|---|---|
| Edit | `GET /Admin/Edit/{id}` | Change email, full name, password, admin status, active status |
| Toggle active | `POST /Admin/ToggleActive/{id}` | Locks/unlocks account via `LockoutEnd` |
| Delete | `POST /Admin/Delete/{id}` | Permanently removes the user |

**Safety rules:**
- Admins cannot lock out, demote, or delete their own account through these pages.
- Password reset is optional on the Edit form — leave blank to keep existing password.
- Active = `LockoutEnd` is null or in the past. Inactive = `LockoutEnd` set to `DateTimeOffset.MaxValue`.

---

## 3. Carriers

Carriers are the transport companies that move material from quarries to customers. Each carrier owns one or more vehicles.

### 3.1 Fields

| Field | Type | Required | Notes |
|---|---|---|---|
| Name | string | Yes | Display name |
| National ID | string | Yes | Carrier's national ID / CR number |
| Contact Info | string | No | Phone, email, etc. |
| Is Active | bool | — | Defaults to `true` on creation |

### 3.2 Operations

| Operation | Route | Method |
|---|---|---|
| List all carriers | `GET /Carriers` | GET |
| Search by name | `GET /Carriers?search=term` | GET |
| Create form | `GET /Carriers/Create` | GET |
| Save new carrier | `POST /Carriers/Create` | POST |
| Edit form | `GET /Carriers/Edit/{id}` | GET |
| Save edits | `POST /Carriers/Edit/{id}` | POST |
| Toggle active/inactive | `POST /Carriers/ToggleActive/{id}` | POST |

**List view features:**
- Search bar filters by carrier name (server-side, case-insensitive contains match).
- Active/inactive badge on each row.
- Toggle button to activate or deactivate without opening the edit form.

**Validation:**
- Name and National ID are required.
- Model validation runs server-side; the form re-renders with errors on failure.

---

## 4. Vendors

Vendors are the quarry owners / material suppliers who issue invoices for materials loaded onto carrier vehicles.

### 4.1 Fields

| Field | Type | Required | Notes |
|---|---|---|---|
| Name | string | Yes | Display name |
| Tax ID | string | Yes | VAT registration number |
| Contact Info | string | No | |
| Address | string | No | |
| Is Active | bool | — | Defaults to `true` |

### 4.2 Operations

| Operation | Route | Method |
|---|---|---|
| List / search | `GET /Vendors?search=term` | GET |
| Create form | `GET /Vendors/Create` | GET |
| Save new vendor | `POST /Vendors/Create` | POST |
| Edit form | `GET /Vendors/Edit/{id}` | GET |
| Save edits | `POST /Vendors/Edit/{id}` | POST |
| Toggle active | `POST /Vendors/ToggleActive/{id}` | POST |

Behaviour is identical to Carriers (search, toggle, validation).

---

## 5. Customers

Customers purchase material from the business and are billed via Customer-type invoices.

### 5.1 Fields

| Field | Type | Required | Notes |
|---|---|---|---|
| Name | string | Yes | |
| Tax ID | string | Yes | VAT registration number |
| Contact Info | string | No | |
| Address | string | No | |
| Is Active | bool | — | Defaults to `true` |

### 5.2 Operations

| Operation | Route | Method |
|---|---|---|
| List / search | `GET /Customers?search=term` | GET |
| Create form | `GET /Customers/Create` | GET |
| Save new customer | `POST /Customers/Create` | POST |
| Edit form | `GET /Customers/Edit/{id}` | GET |
| Save edits | `POST /Customers/Edit/{id}` | POST |
| Toggle active | `POST /Customers/ToggleActive/{id}` | POST |

Customer invoices link to a Customer record; vendor and carrier invoices treat Customer as optional.

---

## 6. Vehicles

Vehicles belong to carriers and are used to transport material. A vehicle must be assigned to exactly one carrier.

### 6.1 Fields

| Field | Type | Required | Notes |
|---|---|---|---|
| Plate Number | string | Yes | Unique per carrier |
| Notes | string | No | |
| Carrier | FK → Carrier | Yes | |
| Is Active | bool | — | Defaults to `true` |

### 6.2 Operations

| Operation | Route | Method |
|---|---|---|
| List / search / sort | `GET /Vehicles?search=&sort=` | GET |
| Create form | `GET /Vehicles/Create` | GET |
| Save new vehicle | `POST /Vehicles/Create` | POST |
| Edit form | `GET /Vehicles/Edit/{id}` | GET |
| Save edits | `POST /Vehicles/Edit/{id}` | POST |
| Toggle active | `POST /Vehicles/ToggleActive/{id}` | POST |

**API endpoints (used by invoice form JS):**

| Endpoint | Returns |
|---|---|
| `GET /Vehicles/GetByPlate?plate=XX` | `{ found, vehicleId, carrierId, carrierName, plateNumber }` |
| `GET /Vehicles/GetByCarrier?carrierId=XX` | `[{ id, plateNumber, carrierName }]` |
| `GET /Vehicles/SearchPlate?term=XX` | `[{ id, plateNumber, carrierId, carrierName }]` |

**Invoice form integration:** When a user types a plate number in the invoice form, a live lookup fires `GetByPlate`. If found, it auto-populates the Carrier dropdown and the hidden VehicleId field, preventing mismatches.

---

## 7. Invoices

Invoices are the core business document. There are three invoice types in the system:

| Type | Description |
|---|---|
| `Vendor` | Issued by a vendor for material supplied |
| `Customer` | Issued to a customer for material sold |
| `Carrier` | Issued to a carrier for transport service |

### 7.1 Invoice Fields

| Field | Type | Required | Notes |
|---|---|---|---|
| Invoice Number | string | Yes | Must be unique across all invoices |
| Invoice Date | date | Yes | |
| Invoice Type | enum | Yes | Vendor / Customer / Carrier |
| Material Type | enum | Yes | 3/8 · 4/8 · 1/8 |
| Weight | decimal | Yes | In tons (> 0) |
| Unit Price | decimal | Yes | Price per ton (> 0) |
| Transport Price | decimal | No | Per-ton transport rate (used for Carrier invoice calc) |
| Description | string | No | Free text |
| Image / PDF | file | No | JPG, JPEG, PNG, or PDF; stored in `/wwwroot/uploads/` |
| Vendor | FK | Yes | |
| Vehicle | FK | Yes | Drives carrier assignment |
| Carrier | FK | Yes | Auto-set from vehicle lookup |
| Customer | FK | No | Required for Customer invoices |
| Status | enum | — | `AwaitingOriginal` (default) or `Matched` |

**Calculated fields (server-side only — never trusted from the form):**

| Field | Formula |
|---|---|
| Total | `UnitPrice × Weight` |
| Tax | `round(Total × 0.15, 2)` — 15% Saudi VAT |
| Total After Tax | `Total + Tax` |

### 7.2 Operations

| Operation | Route |
|---|---|
| List with filters | `GET /Invoices` |
| Create form (type preset) | `GET /Invoices/Create?type=Vendor\|Customer\|Carrier` |
| Save new invoice | `POST /Invoices/Create` |
| View details | `GET /Invoices/Details/{id}` |
| Edit form | `GET /Invoices/Edit/{id}` |
| Save edits | `POST /Invoices/Edit/{id}` |
| Print view | `GET /Invoices/Print/{id}` |

### 7.3 Invoice List Filters

The list page supports all filters simultaneously:

| Filter | Behaviour |
|---|---|
| Invoice Number | Contains (partial match) |
| Vendor | Exact match by ID |
| Carrier | Exact match by ID |
| Customer | Exact match by ID |
| Status | Awaiting Original or Matched |
| Date From | Invoice date ≥ |
| Date To | Invoice date ≤ |

Results are ordered by date descending.

### 7.4 Image Upload

- Accepted formats: `.jpg`, `.jpeg`, `.png`, `.pdf`
- Stored as `{newGuid}{ext}` under `wwwroot/uploads/`
- The path is saved in `Invoice.ImagePath`
- On edit, if no new file is uploaded, the existing image path is preserved
- Accessible in the browser at `/uploads/{filename}`

### 7.5 Auto-Generated Carrier Invoice (Critical Business Rule)

When a **Customer** invoice is created, the system **automatically creates a matching Carrier invoice** in the same transaction:

- Carrier invoice number = original number + `-T` (e.g., `INV-001-T`)
- `InvoiceType` = `Carrier`
- `UnitPrice` = the Customer invoice's `TransportPrice`
- All weight, material type, date, vendor, carrier, vehicle, customer, and description fields are copied from the parent
- `ParentInvoiceId` links the carrier invoice back to its parent customer invoice

When a Customer invoice is **edited**, its linked Carrier invoice is also updated automatically (same sync logic).

This pair represents the two sides of a delivery: the sale to the customer and the cost paid to the carrier.

### 7.6 Details Page

Shows all invoice fields. For Customer invoices, the linked Carrier invoice is fetched and displayed as a sub-card.

### 7.7 Print View

A print-optimised Razor view (`/Invoices/Print/{id}`) renders the invoice for physical printing or browser-based PDF export. For Customer invoices, the linked Carrier invoice is shown on the same page.

---

## 8. Invoice Matching

Matching is the reconciliation step: when the physical original invoice arrives from the vendor or carrier, a user compares it against the digital record and marks it as `Matched`.

### 8.1 Workflow

1. Navigate to any invoice with status `AwaitingOriginal`.
2. Click "Match" → `GET /Matching/Match/{id}`.
3. The form pre-fills with the current invoice data and shows the attached image.
4. Verify or correct: Invoice Number, Invoice Date, Total Amount, Description.
5. Record whether the original document was physically received.
6. Record any discrepancies found between digital and physical.
7. Add notes if needed.
8. Submit → `POST /Matching/Match/{id}`.

### 8.2 What Happens on Submit

- The invoice record is updated: number, date, description, and **status → `Matched`**.
- A `MatchingLog` record is created (or updated if one already exists) with:
  - `MatchedAt`: current UTC timestamp
  - `OriginalReceived`: bool
  - `Discrepancies`: free text
  - `Notes`: free text

The `InvoiceId` in the POST is always taken from the route parameter, never from the form body, to prevent tampering.

### 8.3 Matching Log Fields

| Field | Type | Notes |
|---|---|---|
| Invoice | FK | Links to the matched invoice |
| Matched At | DateTime | UTC timestamp of match |
| Original Received | bool | Was the paper original physically received? |
| Discrepancies | string | Description of any differences found |
| Notes | string | Additional notes |

---

## 9. Reports

All report routes require authentication. Reports support Excel and PDF export.

### 9.1 General Invoice Report (`/Reports/Index`)

Displays a full overview of all invoices, optionally filtered by:

| Filter | Options |
|---|---|
| Date From | Date |
| Date To | Date |
| Invoice Type | Vendor / Customer / Carrier |

**Report sections:**

| Section | Content |
|---|---|
| Awaiting Original | All invoices with status `AwaitingOriginal` |
| Matched | All invoices with status `Matched` |
| By Vendor | Grouped totals: invoice count, total amount (inc. VAT), total weight |
| By Carrier | Same, grouped by carrier |
| By Customer | Same, grouped by customer (customer-linked invoices only) |

**Export options:**

- **Excel** (`GET /Reports/ExportExcel`) — 5-sheet workbook:
  - Sheet 1: Awaiting Original
  - Sheet 2: Matched
  - Sheet 3: By Vendor summary
  - Sheet 4: By Carrier summary
  - Sheet 5: By Customer summary
  - Filename: `InvoiceReport_YYYY-MM-DD.xlsx`

- **PDF** (`GET /Reports/ExportPdf`) — A4 document (QuestPDF) with:
  - Header, generation timestamp, pending/matched counts
  - Full table of pending invoices
  - Full table of matched invoices
  - Vendor summary table
  - Page numbers in footer
  - Filename: `InvoiceReport_YYYY-MM-DD.pdf`

---

### 9.2 Material Report (`/Reports/MaterialReport`)

Breaks down invoice totals by **material type** (3/8, 4/8, 1/8) across three dimensions: by Customer, by Vendor, by Carrier.

**Filter options:**

| Filter | Notes |
|---|---|
| Year + Month | Quick monthly selector (defaults to current month) |
| Date From / Date To | Manual range (used when no year/month set) |
| Material Type | Optional: 3/8, 4/8, or 1/8 |
| Customer | Optional filter |
| Vendor | Optional filter |
| Carrier | Optional filter |

**Each row shows:**

| Column | Source |
|---|---|
| Entity Name | Customer / Vendor / Carrier name |
| 3/8 Weight | Sum of weight for 3/8 invoices |
| 3/8 Total | Sum of TotalAfterTax for 3/8 invoices |
| 4/8 Weight | Sum of weight for 4/8 invoices |
| 4/8 Total | Sum of TotalAfterTax for 4/8 invoices |
| 1/8 Weight | Sum of weight for 1/8 invoices |
| 1/8 Total | Sum of TotalAfterTax for 1/8 invoices |
| Total Weight | Sum across all types |
| Total Amount | Sum across all types |

**Export:** `GET /Reports/ExportMaterialExcel` — 3-sheet workbook (By Customer, By Vendor, By Carrier).
Filename: `MaterialReport_YYYY-MM-DD_to_YYYY-MM-DD.xlsx`

---

### 9.3 Entity Report (`/Reports/EntityReport`)

A detailed statement for a single entity (one customer, one vendor, or one carrier) showing a breakdown by material type for a given period.

**Filter options:**

| Filter | Notes |
|---|---|
| Entity Type | Customer / Vendor / Carrier |
| Entity | Specific entity (dropdown) |
| Year + Month | Quick monthly selector |
| Date From / Date To | Manual range |

**Report rows — one row per material type:**

| Column | |
|---|---|
| Material | 3/8 / 4/8 / 1/8 |
| Invoice Count | Number of invoices |
| Weight (tons) | Total weight |
| Total (ex VAT) | Sum of `Total` field |
| Tax (15%) | Sum of `Tax` field |
| Total After Tax | Sum of `TotalAfterTax` |

**Footer row** totals all columns.

This report is useful for generating a statement to send to a specific vendor, customer, or carrier for a billing period.

---

## 10. Dashboard (Home)

`GET /` — requires authentication. Displays a real-time snapshot of the entire system.

**KPI cards:**

| Card | Value |
|---|---|
| Awaiting Original | Count of pending invoices |
| Matched | Count of matched invoices |
| Total Amount | Sum of all TotalAfterTax across all invoices |
| Total Weight | Sum of all weight across all invoices |
| Vendors | Total active vendor records |
| Carriers | Total active carrier records |
| Customers | Total active customer records |

**Invoice type breakdown:**

| | Count | Total Amount |
|---|---|---|
| Vendor Invoices | | |
| Customer Invoices | | |
| Carrier Invoices | | |

**Recent Pending panel:** Shows the 5 most recent invoices still awaiting the original document, with quick links to match them.

---

## 11. Data Model Reference

### Entities and Relationships

```
Carrier (1) ──< Vehicle (N)
Carrier (1) ──< Invoice (N)
Vendor  (1) ──< Invoice (N)
Customer (0..1) ──< Invoice (N)
Vehicle (1) ──< Invoice (N)
Invoice (1) ──> Invoice (0..1)   [ParentInvoiceId — Carrier invoice links to Customer invoice]
Invoice (1) ──> MatchingLog (0..1)
```

### Enums

**InvoiceType**
- `Vendor` — purchase from quarry
- `Customer` — sale to customer
- `Carrier` — transport charge

**MaterialType**
- `ThreeEighths` — 3/8 aggregate
- `FourEighths` — 4/8 aggregate
- `OneEighth` — 1/8 aggregate

**InvoiceStatus**
- `AwaitingOriginal` — digital record created, physical document not yet verified
- `Matched` — physical document received and reconciled

---

## 12. Business Rules & Calculations

### VAT Calculation (15% Saudi VAT)

```
Total          = UnitPrice × Weight
Tax            = round(Total × 0.15, 2)
TotalAfterTax  = Total + Tax
```

All three fields are computed **server-side** in `InvoiceService.CreateAsync` and `UpdateAsync`. Client-side preview values are for display only and are not trusted.

### Carrier Invoice Auto-Generation

When `InvoiceType == Customer`:
1. Parent (Customer) invoice saved first.
2. Carrier invoice created in same request with:
   - `InvoiceNumber` = parent number + `-T`
   - `UnitPrice` = parent's `TransportPrice`
   - Carrier total calculated using the same VAT formula
   - `ParentInvoiceId` = parent invoice ID

When the parent Customer invoice is edited, the system finds the linked Carrier invoice (`ParentInvoiceId == parent.Id AND InvoiceType == Carrier`) and syncs all fields.

### Invoice Number Uniqueness

`InvoiceNumber` must be unique across all invoices. An `InvalidOperationException` is thrown on duplicate, which surfaces as a field-level validation error in the form.

### Vehicle → Carrier Binding

A vehicle belongs to exactly one carrier. Selecting a vehicle on the invoice form auto-fills the carrier. The carrier field on the form is read-only after a vehicle is selected via the plate lookup.

### Active / Inactive Records

Carriers, vendors, customers, and vehicles can be toggled active/inactive. Inactive records are not deleted but may be excluded from dropdowns (depending on filter logic in the relevant service's `GetAllAsync`).

---

## 13. URL / Route Reference

All routes use the default ASP.NET Core MVC convention: `/{Controller}/{Action}/{id?}`

| Area | URL | Auth |
|---|---|---|
| Dashboard | `GET /` | User |
| Login | `GET /Account/Login` | Public |
| Register | `GET /Account/Register` | Public |
| Logout | `POST /Account/Logout` | User |
| **Carriers** | | |
| List | `GET /Carriers` | User |
| Create | `GET /Carriers/Create` | User |
| Save | `POST /Carriers/Create` | User |
| Edit | `GET /Carriers/Edit/{id}` | User |
| Save edit | `POST /Carriers/Edit/{id}` | User |
| Toggle | `POST /Carriers/ToggleActive/{id}` | User |
| **Vendors** | | |
| List | `GET /Vendors` | User |
| Create | `GET /Vendors/Create` | User |
| Save | `POST /Vendors/Create` | User |
| Edit | `GET /Vendors/Edit/{id}` | User |
| Save edit | `POST /Vendors/Edit/{id}` | User |
| Toggle | `POST /Vendors/ToggleActive/{id}` | User |
| **Customers** | | |
| List | `GET /Customers` | User |
| Create | `GET /Customers/Create` | User |
| Save | `POST /Customers/Create` | User |
| Edit | `GET /Customers/Edit/{id}` | User |
| Save edit | `POST /Customers/Edit/{id}` | User |
| Toggle | `POST /Customers/ToggleActive/{id}` | User |
| **Vehicles** | | |
| List | `GET /Vehicles` | User |
| Create | `GET /Vehicles/Create` | User |
| Save | `POST /Vehicles/Create` | User |
| Edit | `GET /Vehicles/Edit/{id}` | User |
| Save edit | `POST /Vehicles/Edit/{id}` | User |
| Toggle | `POST /Vehicles/ToggleActive/{id}` | User |
| Plate lookup (API) | `GET /Vehicles/GetByPlate?plate=` | User |
| By carrier (API) | `GET /Vehicles/GetByCarrier?carrierId=` | User |
| Plate search (API) | `GET /Vehicles/SearchPlate?term=` | User |
| **Invoices** | | |
| List + filter | `GET /Invoices` | User |
| Create form | `GET /Invoices/Create?type=` | User |
| Save | `POST /Invoices/Create` | User |
| Details | `GET /Invoices/Details/{id}` | User |
| Edit form | `GET /Invoices/Edit/{id}` | User |
| Save edit | `POST /Invoices/Edit/{id}` | User |
| Print | `GET /Invoices/Print/{id}` | User |
| **Matching** | | |
| Match form | `GET /Matching/Match/{id}` | User |
| Submit match | `POST /Matching/Match/{id}` | User |
| **Reports** | | |
| General report | `GET /Reports` | User |
| Export Excel | `GET /Reports/ExportExcel` | User |
| Export PDF | `GET /Reports/ExportPdf` | User |
| Material report | `GET /Reports/MaterialReport` | User |
| Export material Excel | `GET /Reports/ExportMaterialExcel` | User |
| Entity report | `GET /Reports/EntityReport` | User |
| **Admin** | | |
| User list | `GET /Admin/Users` | Admin |
| Edit user | `GET /Admin/Edit/{id}` | Admin |
| Save user edit | `POST /Admin/Edit/{id}` | Admin |
| Toggle user active | `POST /Admin/ToggleActive/{id}` | Admin |
| Delete user | `POST /Admin/Delete/{id}` | Admin |
