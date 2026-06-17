# InvoiceMS — 30-Day Development Action Plan

**Document type:** Project Schedule / Development Action Plan
**Project:** InvoiceMS
**Date:** 2026-06-17
**Scope:** A day-by-day plan covering every SDLC stage needed to build InvoiceMS from zero to the
system described in [SRS.md](./SRS.md) and [SRD.md](./SRD.md), compressed into one calendar month (30 days).

This plan assumes one full-time developer. Each stage is sized to the actual complexity of the
corresponding module in the real codebase (e.g., Invoice Management gets 5 days because it carries the
core pricing/auto-generation business logic; Dashboard gets 1 day because it is a read-only aggregation
view). It is meant to be used as a literal schedule, a status tracker, or a documentation artifact
alongside the SRS/SRD/Roadmap.

---

## 1. Schedule at a Glance

| Stage | Days | Day range | Key deliverable |
|---|---|---|---|
| 1. Requirements & Planning | 2 | Day 1–2 | Signed-off scope & SRS skeleton |
| 2. Architecture & Environment Setup | 2 | Day 3–4 | Clean Architecture solution scaffold, DB/Identity/Docker wired |
| 3. Domain Modeling & Database Design | 2 | Day 5–6 | Entities, enums, `AppDbContext`, first migration |
| 4. Authentication & User Management | 2 | Day 7–8 | Register/Login/Logout + Admin user console |
| 5. Master Data Modules | 3 | Day 9–11 | Vendor, Carrier, Customer, Vehicle CRUD |
| 6. Invoice Management Core | 5 | Day 12–16 | 3 invoice types, pricing calc, auto Carrier-invoice generation |
| 7. Matching Workflow | 2 | Day 17–18 | Scan-vs-data matching + `MatchingLog` audit |
| 8. Reporting & Export | 4 | Day 19–22 | General, Material, Entity reports + Excel/PDF export |
| 9. Dashboard | 1 | Day 23 | KPI landing page |
| 10. Localization & UI Polish | 2 | Day 24–25 | Arabic/English + RTL across all views |
| 11. Testing & QA | 2 | Day 26–27 | Golden-path + edge-case verification, bug fixes |
| 12. Deployment Prep & Docker | 2 | Day 28–29 | Containerized build, deployed & smoke-tested |
| 13. Final Documentation & Handover | 1 | Day 30 | SRS/SRD/Roadmap finalized, user guide, demo |
| **Total** | **30** | | |

```mermaid
gantt
    title InvoiceMS — 30-Day Build Plan
    dateFormat YYYY-MM-DD
    axisFormat %d %b

    section Requirements & Planning
    Requirements & Planning      :s1, 2026-06-18, 2d
    section Architecture & Setup
    Architecture & Environment   :s2, after s1, 2d
    section Domain & Database
    Domain Modeling & DB Design  :s3, after s2, 2d
    section Auth
    Authentication & User Mgmt   :s4, after s3, 2d
    section Master Data
    Master Data Modules          :s5, after s4, 3d
    section Invoices
    Invoice Management Core      :s6, after s5, 5d
    section Matching
    Matching Workflow            :s7, after s6, 2d
    section Reporting
    Reporting & Export           :s8, after s7, 4d
    section Dashboard
    Dashboard                    :s9, after s8, 1d
    section Localization
    Localization & UI Polish     :s10, after s9, 2d
    section QA
    Testing & QA                 :s11, after s10, 2d
    section Deployment
    Deployment Prep & Docker     :s12, after s11, 2d
    section Wrap-up
    Final Docs & Handover        :s13, after s12, 1d
```

---

## 2. Stage Detail

### Stage 1 — Requirements & Planning (Day 1–2)

**Day 1**
- Gather/define business workflow: Vendor → material → Carrier/Vehicle transport → Customer sale
- Decide invoice taxonomy (Vendor / Customer / Carrier) and the rule that a Customer sale always
  implies a transport cost
- Define material grading (3/8, 4/8, 1/8) and the fixed 15% tax rule
- Draft the SRS skeleton (sections, user classes: Admin vs. User)

**Day 2**
- Finalize functional requirements per module (Auth, Master Data, Invoices, Matching, Reports, Dashboard)
- Finalize non-functional requirements (bilingual ar/en + RTL, Docker portability, security baseline)
- Stakeholder sign-off on scope — lock what is **in** scope (no payments, no ERP integration, no multi-tenant)

**Exit criteria:** SRS draft complete enough to start architecture work without major unknowns.

---

### Stage 2 — Architecture & Environment Setup (Day 3–4)

**Day 3**
- Choose the stack: .NET 8, ASP.NET Core MVC, EF Core 8, SQLite, ASP.NET Identity
- Scaffold the 4-project Clean Architecture solution: `InvoiceMS.Domain`, `InvoiceMS.Application`,
  `InvoiceMS.Infrastructure`, `InvoiceMS.Web`, with correct project references (Web→App/Infra,
  Infra→App/Domain, App→Domain)
- Initialize git repository, base `.gitignore`

**Day 4**
- Add EF Core + SQLite packages, configure `AppDbContext` skeleton, connection strings for
  Development vs. Production
- Add ASP.NET Identity (`IdentityUser`/`IdentityRole`) on top of the same `DbContext`
- Stand up the base Razor layout (Bootstrap, jQuery, jQuery Validation libs under `wwwroot/lib`)
- Configure the localization pipeline (supported cultures `ar`/`en`, default `ar`, cookie culture provider)
- Add a minimal Dockerfile skeleton (build now, refine in Stage 12)

**Exit criteria:** Solution builds, runs, serves an empty home page over HTTPS locally, with EF Core
and Identity wired but no business tables yet.

---

### Stage 3 — Domain Modeling & Database Design (Day 5–6)

**Day 5**
- Model entities in `InvoiceMS.Domain`: `Vendor`, `Carrier`, `Vehicle`, `Customer`, `Invoice`, `MatchingLog`
- Model enums: `InvoiceStatus` (AwaitingOriginal/Matched), `InvoiceType` (Vendor/Customer/Carrier),
  `MaterialType` (ThreeEighths/FourEighths/OneEighth)
- Draw the ER diagram (relationships: Carrier 1–* Vehicle/Invoice, Vendor 1–* Invoice, Customer 1–*
  Invoice, Vehicle 1–* Invoice, Invoice 1–1 MatchingLog, Invoice self-referencing Parent/Carrier link)

**Day 6**
- Configure `AppDbContext.OnModelCreating`: required fields & max lengths, unique index on
  `Invoice.InvoiceNumber`, unique index on `Vehicle.PlateNumber`, `Restrict` delete behavior on all
  master-data FKs, `Cascade` only on `MatchingLog → Invoice`, decimal column precision for money/weight fields
- Create and run the first EF Core migration; verify the SQLite schema matches the design

**Exit criteria:** Database schema exists and matches the data dictionary in SRS §6; migration is
checked into source control.

---

### Stage 4 — Authentication & User Management (Day 7–8)

**Day 7**
- Implement `AccountController`: Register (creates `IdentityUser`, stores full name as a claim, assigns
  `User` role, auto sign-in), Login (cookie auth, `returnUrl` support, "remember me"), Logout
- Configure password policy and cookie paths in `Program.cs`
- Seed `Admin`/`User` roles and a default Admin account on startup

**Day 8**
- Implement `AdminController` (Admin-role-gated): list users, edit user (email, name claim, optional
  password reset), toggle active (Identity lockout), grant/revoke Admin role, delete user
- Add self-protection rules: an Admin cannot deactivate, demote, or delete their own account
- Manually test the full auth lifecycle: register → login → logout → admin edits another user → role change takes effect

**Exit criteria:** A new user can self-register and use the app as `User`; an Admin can fully manage accounts.

---

### Stage 5 — Master Data Modules (Day 9–11)

**Day 9**
- Vendor module: DTOs (`CreateVendorDto`/`EditVendorDto`/`VendorDto`), `IVendorService` +
  implementation, `VendorsController` (Index with search, Create, Edit, ToggleActive), views
- Carrier module: same pattern as Vendor

**Day 10**
- Customer module: same pattern as Vendor/Carrier
- Vehicle module: DTOs, `IVehicleService`, `VehiclesController` — Vehicle belongs to a Carrier, plate
  number is required and globally unique

**Day 11**
- Add Vehicle plate-number support endpoints needed by the upcoming Invoice form: `SearchPlate`
  (autocomplete), `GetByPlate` (resolve Carrier from a typed plate), `GetByCarrier` (list a Carrier's
  vehicles)
- Polish: consistent soft-deactivate (`IsActive` toggle, no hard delete) across all four master-data
  modules; shared dropdown-population pattern for use by later controllers

**Exit criteria:** All four master-data entities are fully manageable (search/create/edit/deactivate)
and ready to be referenced from the Invoice module.

---

### Stage 6 — Invoice Management Core (Day 12–16)

This is the most complex module — it carries the core business logic of the entire system.

**Day 12**
- Define Invoice DTOs: `CreateInvoiceDto`, `EditInvoiceDto`, `InvoiceDto`, `InvoiceFilterDto` with
  `DataAnnotations` validation (required fields, `Range(0.01, ...)` on weight/price)
- Build the Create/Edit views: type selector (Vendor/Customer/Carrier), material type dropdown, vendor/
  carrier/customer dropdowns, plate-number input wired to `GetByPlate`/`GetByCarrier` via JS for
  cascading Carrier auto-fill, file input for the scanned image

**Day 13**
- Implement `IInvoiceService.CreateAsync`: invoice-number uniqueness check, server-side pricing
  calculation (`Total = UnitPrice × Weight`, `Tax = round(Total × 15%, 2)`, `TotalAfterTax = Total + Tax`)
  — server always recalculates, never trusts client-submitted totals
- Implement file upload handling in `InvoicesController`: extension allow-list (`.jpg/.jpeg/.png/.pdf`),
  GUID-renamed storage under `wwwroot/uploads`

**Day 14**
- Implement the auto-generation rule: when `InvoiceType == Customer`, automatically create a linked
  Carrier invoice in the same request (`InvoiceNumber = "<original>-T"`, priced off
  `TransportPrice × Weight`, `ParentInvoiceId` set back to the source invoice)
- Decide and implement transactional safety around the two `SaveChangesAsync` calls

**Day 15**
- Implement `UpdateAsync`: recalculate pricing on edit; if the invoice is a Customer invoice with a
  generated Carrier invoice, cascade the relevant field updates to it
- Build Details view (shows the linked Carrier invoice for Customer invoices) and the Print view
  (prepared-by/approved-by lines, print date)

**Day 16**
- Implement Invoice listing/filtering: by invoice number (contains), Vendor, Carrier, Customer,
  Status, date range; sorted newest-first
- End-to-end manual test: create a Vendor invoice, create a Customer invoice and verify the Carrier
  invoice appears correctly priced and linked, edit both and verify the cascade still holds

**Exit criteria:** All three invoice types can be created/edited/viewed/printed/filtered, and the
Customer→Carrier auto-generation rule is verified correct (this is the rule most likely to have a
subtle bug, so it gets explicit verification time here rather than being deferred entirely to Stage 11).

---

### Stage 7 — Matching Workflow (Day 17–18)

**Day 17**
- Build `MatchingController.Match` (GET): load the invoice, its scanned image, and read-only vendor/
  carrier/customer context via `IMatchingService.GetForMatchingAsync`
- Build the Match view: image alongside editable number/date/description/amount fields, discrepancies/
  notes text areas, "original received" checkbox

**Day 18**
- Implement `MatchAsync`: apply corrected fields to the Invoice, set `Status = Matched`, upsert the
  `MatchingLog` row (insert on first match, update on re-match) with a UTC timestamp
- Security check: always take the invoice ID from the route, never from a posted hidden field
- Test idempotency: matching the same invoice twice updates the log instead of duplicating it

**Exit criteria:** Any `AwaitingOriginal` invoice can be matched, its status flips to `Matched`, and a
`MatchingLog` audit row exists and is reusable on re-match.

---

### Stage 8 — Reporting & Export (Day 19–22)

**Day 19**
- Build the General Report: filter by date range/invoice type, split results into Pending/Matched,
  and group by Vendor/Carrier/Customer (count, total amount, total weight)

**Day 20**
- Add Excel export for the General Report (ClosedXML — 5 sheets: Awaiting Original, Matched, By
  Vendor, By Carrier, By Customer)
- Add PDF export for the General Report (QuestPDF — paginated A4 with the same breakdowns)

**Day 21**
- Build the Material Report: period selection (month/year, named period, or custom range — default
  current month), optional filters (material type/customer/vendor/carrier), grouped rows showing
  weight/total per material size
- Add Excel export for the Material Report (3 sheets: By Customer/Vendor/Carrier)

**Day 22**
- Build the Entity Report: single-entity drill-down (one Customer, Vendor, or Carrier) over a date
  range, broken down by material size with count/weight/total/tax/total-after-tax
- Polish shared report dropdowns and date-range UX across all three report screens

**Exit criteria:** All three report types render correctly against real seeded data and both export
formats produce valid, openable files.

---

### Stage 9 — Dashboard (Day 23)

- Implement `HomeController.Index`: pending/matched counts, total amount/weight, Vendor/Carrier/
  Customer counts, invoice count & total by invoice type, 5 most recent pending invoices
- Build the dashboard view (KPI cards + recent-pending list)

**Exit criteria:** Logging in lands the user on a dashboard that accurately reflects current data.

---

### Stage 10 — Localization & UI Polish (Day 24–25)

**Day 24**
- Build out the `T.cs` static translation dictionary covering every UI string used so far (navigation,
  actions, statuses, field labels, alerts, print page, report labels)
- Implement `LanguageController` (anonymous-accessible language switch, cookie-persisted) and RTL CSS
  toggling for Arabic

**Day 25**
- Apply `T.Get(...)` consistently across every view built in Stages 4–9 (forms, lists, reports, print
  view, login/register)
- Cross-check: switch to English, click through every screen; switch to Arabic, confirm RTL layout
  holds up on forms/tables/print view; fix any leftover hardcoded English strings

**Exit criteria:** The entire application is usable end-to-end in both languages with no untranslated
strings and no broken RTL layout.

---

### Stage 11 — Testing & QA (Day 26–27)

**Day 26 — Golden path + edge cases, by module**
- Auth: register, login, wrong password, logout, admin self-protection rules
- Master data: create/edit/search/deactivate each entity; confirm deactivated entities are excluded
  from invoice-creation dropdowns *(if not yet implemented, log as a defect — see SRS §3.3 FR-3.4)*
- Invoices: duplicate invoice number rejected; zero/negative weight or price rejected; non-allowed file
  type rejected; Customer invoice correctly spawns a Carrier invoice; editing cascades correctly
- Matching: match, re-match, verify `MatchingLog` updates not duplicates
- Reports: each report and each export format with empty data, single-record data, and multi-record data
- Dashboard: figures match a manually-computed expectation for the seeded test data

**Day 27**
- Fix defects found on Day 26
- Run one more full regression pass over the golden paths above

**Exit criteria:** No known defect blocks any documented FR in the SRS; remaining known gaps are
explicitly logged (not silently shipped) — see the Risk Register in
[SDLC-Roadmap.md](./SDLC-Roadmap.md).

---

### Stage 12 — Deployment Prep & Docker (Day 28–29)

**Day 28**
- Write the multi-stage Dockerfile (`sdk:8.0` build → `aspnet:8.0` runtime), expose port 8080
- Configure `appsettings.Production.json` (production connection string pointing at a persistent path)
- Wire automatic `db.Database.Migrate()` + role/admin seeding at startup
- Build and run the container locally; verify the app behaves the same as in dev

**Day 29**
- Decide and configure the persistent-storage strategy for the database file and `wwwroot/uploads`
  (mounted volume or external storage) **before** first production run, so data survives a redeploy
- Deploy to the target host; smoke-test: login, create an invoice, upload a file, generate a report,
  confirm HTTPS/HSTS is active

**Exit criteria:** The containerized app runs in a production-like environment with data that survives
a container restart.

---

### Stage 13 — Final Documentation & Handover (Day 30)

- Finalize [SRS.md](./SRS.md), [SRD.md](./SRD.md), and [SDLC-Roadmap.md](./SDLC-Roadmap.md) to match
  what was actually built (note any deliberate scope cuts made during the month)
- Write a short user guide (how to log in, create an invoice, match it, run a report) — useful for
  onboarding a new staff member without re-reading the SRS
- Do a full walkthrough/demo of the system end-to-end
- Capture a retrospective: what shipped, what was deferred to the Roadmap's Phase 2+ backlog (tests,
  CI, security hardening, pagination, etc.)

**Exit criteria:** Documentation matches reality; anyone besides the original developer can pick up
the Roadmap's next phase from a cold start.

---

## 3. Notes on Using This Plan

- **Stages are sequential by design** (each builds on the data/services of the previous one), but
  within a stage, frontend (views) and backend (service logic) for the same day can be parallelized if
  a second person is available.
- This plan delivers the MVP described in the SRS — it deliberately does **not** include the
  hardening/testing-automation/CI items already identified in the Roadmap's Phase 2 (e.g., removing
  the hardcoded seed admin credentials, automated test suite, content-based file validation). Treat
  Day 26–27 here as **manual** QA only; automated testing is the first item of the *next* month's plan
  once this 30-day build is complete.
- If a stage overruns, the safest place to absorb the slip is Stage 8 (Reporting) by deferring PDF
  export or the Entity Report to the following sprint — both are additive and don't block any other
  stage, unlike the Invoice Core or Matching stages which everything else depends on.
