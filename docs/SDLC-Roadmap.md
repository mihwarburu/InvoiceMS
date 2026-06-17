# InvoiceMS — SDLC Roadmap

**Document type:** Software Development Life Cycle Plan & Roadmap
**Project:** InvoiceMS — Invoice Management System for material trading & transport
**Date:** 2026-06-17
**Status:** Living document — update as phases complete

Companion documents: [SRS.md](./SRS.md) (what the system must do) · [SRD.md](./SRD.md) (how it is built)

---

## 1. Purpose

This document defines the development lifecycle for InvoiceMS: where the project stands today, the
model used to keep building it, the phases ahead, and the risks that need to be closed before the
system can be trusted with production data at scale. It is the roadmap a single developer (or a small
team) can follow to take InvoiceMS from "working MVP" to "production-grade business system."

## 2. Project Snapshot (as of 2026-06-17)

InvoiceMS digitizes the invoice cycle for a bulk-material trading business: a **Vendor** sells raw
material, a **Carrier** (operating **Vehicles**) transports it, and a **Customer** buys it. The system
records three invoice types (Vendor, Customer, Carrier), automatically derives a Carrier invoice from
every Customer invoice, tracks a scanned-image-vs-paper-original **matching** workflow, and produces
Excel/PDF reports. The UI is bilingual (Arabic default / English, RTL-aware).

| Aspect | Current state |
|---|---|
| Codebase age | 14 commits, single contributor, no branches/PRs in history |
| Architecture | Clean Architecture: `Domain` → `Application` → `Infrastructure` → `Web` (MVC) |
| Stack | .NET 8, ASP.NET Core MVC (Razor, server-rendered), EF Core 8, SQLite, ASP.NET Identity |
| Reporting | ClosedXML (Excel), QuestPDF Community (PDF) |
| Localization | Custom static dictionary (`T.cs`), cookie culture provider, ar/en, RTL |
| Deployment | Single-stage Dockerfile, no compose file, no declared volumes |
| Tests | **None** |
| CI/CD | **None** |
| Environments | Development (SQLite local file) and Production (`appsettings.Production.json` only) |

This is a real, working MVP — not a prototype. The gaps below are normal for this stage, not signs of
poor work; the roadmap exists to close them deliberately rather than under deadline pressure.

## 3. Recommended SDLC Model

A heavyweight Waterfall or full Scrum process is overkill for the current team size. Recommended model:

**Iterative & Incremental development on a Kanban flow**, where:
- The [SRS](./SRS.md) functional requirements list is the backlog source — each FR/NFR becomes a
  ticket when work begins on it.
- The [SRD](./SRD.md) architecture is the guardrail every increment must respect (layering, no
  business logic leaking into controllers, etc.).
- Each iteration is small (target: 1–2 weeks of effort) and ends with something demoable.
- A lightweight Definition of Done gate (§7) applies to every iteration regardless of phase.

If a second developer joins, layer in: short async standups, a shared issue tracker, and PR review
before merge to `main` (currently all commits land directly on `main`).

## 4. Phase Breakdown

### Phase 0 — Inception ✅ Complete
Initial commit, domain modeling (Vendor/Carrier/Customer/Vehicle/Invoice), base CRUD scaffolding.

### Phase 1 — MVP Core ✅ Complete
- Vendor / Carrier / Customer / Vehicle master data CRUD with soft-deactivate (`IsActive` toggle, no hard delete)
- Invoice CRUD for all 3 types, server-side price calculation (Total = UnitPrice × Weight, Tax = 15%, TotalAfterTax)
- Auto-generation of a linked Carrier invoice from every Customer invoice
- Scanned-image upload + Matching workflow (`MatchingLog`) with status transition `AwaitingOriginal → Matched`
- Reporting: general report, Material report (by period/material size), Entity drill-down report; Excel + PDF export
- Dashboard KPIs (`HomeController`)
- ASP.NET Identity auth, Admin/User roles, Admin user-management console
- Arabic/English localization with RTL, language switcher
- Dockerized build, DB auto-migration + admin seeding on startup

### Phase 2 — Stabilization & Quality Gate 🔜 Recommended next phase
This phase should happen **before** more features are added — every feature built on an untested,
hardcoded-credential foundation multiplies the cost of fixing it later.

| Item | Why |
|---|---|
| Remove hardcoded seed admin credentials (`admin@invoicems.com` / `Admin@123` in `Program.cs:91-92`) | Currently shipped in source control; anyone with the image/repo has admin access on first boot |
| Add automated tests: unit tests for `InvoiceService`/`MatchingService`/`ReportService` pricing & matching logic, integration tests for controllers | Zero test coverage today; pricing math (tax, auto carrier-invoice generation) is the core business logic and the highest-risk-to-regress code |
| Add CI pipeline (build + test on push) | No CI exists; regressions currently ship silently |
| Reconcile password policy vs. displayed hint | `Program.cs` enforces only digit + 6 chars, but the UI hint (`T.cs` "Password Hint") tells users uppercase/number/symbol are required — pick one and align both |
| Exclude inactive master data from invoice-creation dropdowns | `VendorService.GetAllAsync()` etc. return all rows regardless of `IsActive`; a deactivated Vendor/Carrier/Customer can still be selected on a new invoice |
| Harden file upload validation | Currently extension-only (`.jpg/.jpeg/.png/.pdf`); add content-type/magic-byte checks before trusting uploaded files |
| Define persistent storage strategy | SQLite file + `wwwroot/uploads` live inside the container with no declared volume — both are lost on container recreation |

### Phase 3 — Feature Expansion 📋 Backlog (prioritize with stakeholders)
- Pagination on Invoice/Reports lists (currently load full result sets — fine at low volume, will not scale)
- Audit trail for invoice edits (who changed what, when) — today only the *matching* event is logged
- Confirmation prompts before deactivating master data referenced by invoices
- Email-based password reset / email confirmation (currently `EmailConfirmed = true` is set unconditionally on registration)
- Account lockout after repeated failed logins (`lockoutOnFailure: false` today)
- Dashboard charts/trends (current dashboard is numeric KPIs only)
- Granular permissions beyond binary Admin/User if the business needs role separation between, e.g., data entry and matching/approval

### Phase 4 — Scale & Production Hardening 📋 Backlog
- Migrate from SQLite to PostgreSQL/SQL Server if concurrent multi-user write load grows (SQLite single-writer behavior is a real ceiling)
- Move uploaded invoice images to durable object storage (Azure Blob/S3) instead of local disk
- Structured logging (Serilog) + centralized log/metric collection
- Backup & restore runbook for the database and uploaded files
- Basic rate limiting on auth endpoints

### Phase 5 — Deployment & Operations 📋 Backlog
- CI/CD pipeline (build → test → publish image → deploy)
- Separate staging environment
- Secrets via environment variables / a secret manager — not committed `appsettings.Production.json` values
- Monitoring & alerting on errors/availability

### Phase 6 — Continuous Improvement
Ongoing: revisit the 15% tax rate if regulation changes (currently a hardcoded `const decimal TaxRate = 0.15m` in `InvoiceService.cs:13`), respond to user feedback, retire backlog items as priorities shift.

## 5. Risk Register

| # | Risk | Impact | Likelihood | Mitigation |
|---|---|---|---|---|
| R1 | Hardcoded admin credentials in source (`Program.cs`) | High — full system compromise | High if deployed as-is | Move to env-var driven seed; force password change on first login |
| R2 | No automated tests around pricing/matching logic | Medium-High — silent financial errors | Medium | Phase 2 test suite, prioritize `InvoiceService` math |
| R3 | SQLite + local file uploads with no declared persistent volume | High — data loss on redeploy | Medium | Define volume/storage strategy before next deploy |
| R4 | No backup strategy | High — unrecoverable data loss | Medium | Scheduled DB/file backups |
| R5 | File upload validated by extension only | Medium — malicious file upload | Low-Medium | Content-sniffing validation, isolate upload storage |
| R6 | No login rate limiting/lockout | Medium — brute force | Low-Medium | Enable Identity lockout policy |
| R7 | Inactive Vendors/Carriers/Customers still selectable on new invoices | Low-Medium — data quality | Medium | Filter `IsActive` in dropdown population |
| R8 | Two localization mechanisms configured (ASP.NET resx pipeline in `Program.cs` is wired up but unused; actual translation goes through the custom `T.cs` dictionary) | Low — maintainability/confusion | Certain | Consolidate to one approach in Phase 2 |
| R9 | Password policy enforced ≠ password policy displayed to users | Low — user confusion, support load | Certain | Align in Phase 2 |
| R10 | No pagination on list/report views | Medium (grows with data volume) | Will materialize as data grows | Add pagination before dataset is large |

## 6. Indicative Timeline (solo developer, part-time pace)

| Phase | Estimate |
|---|---|
| Phase 2 — Stabilization & Quality Gate | 2–3 weeks |
| Phase 3 — Feature Expansion | 4–8 weeks (depends on scope chosen) |
| Phase 4 — Scale & Production Hardening | 2–4 weeks |
| Phase 5 — Deployment & Operations | 1–2 weeks |

Treat these as planning inputs, not commitments — re-estimate once Phase 2 scope is locked.

## 7. Definition of Done (applies to every iteration)

- [ ] Code builds with no warnings introduced
- [ ] New/changed business logic has a corresponding test (once Phase 2 test suite exists)
- [ ] Both `ar` and `en` UI strings added for any new user-facing text (`T.cs`)
- [ ] No new hardcoded secrets/credentials
- [ ] Manually verified in the browser (golden path + at least one edge case)
- [ ] `IsActive`/soft-delete semantics respected for any new master-data-like entity

## 8. Roles

Even with one person, naming the roles clarifies what "done" means per hat worn:

| Role | Responsibility |
|---|---|
| Product Owner | Prioritizes the Phase 3+ backlog, owns the SRS |
| Developer | Implements against SRS/SRD, keeps architecture layering intact |
| QA | Verifies golden path + edge cases before calling a feature done |
| DevOps | Owns Docker/deployment, secrets, backups once Phase 4/5 begin
