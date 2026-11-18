using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.Accounting;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class AccountingController : Controller
{
    private readonly IAccountingService  _accounting;
    private readonly ICustomerService    _customers;
    private readonly IVendorService      _vendors;
    private readonly ICarrierService     _carriers;
    private readonly IEmployeeService    _employees;
    private readonly ICostCenterService  _costCenters;

    public AccountingController(
        IAccountingService  accounting,
        ICustomerService    customers,
        IVendorService      vendors,
        ICarrierService     carriers,
        IEmployeeService    employees,
        ICostCenterService  costCenters)
    {
        _accounting   = accounting;
        _customers    = customers;
        _vendors      = vendors;
        _carriers     = carriers;
        _employees    = employees;
        _costCenters  = costCenters;
    }

    // ── Dashboard ─────────────────────────────────────────────────────────

    public IActionResult Dashboard()
    {
        if (!User.HasPermission(Permissions.Accounting.View)) return Forbid();
        return View();
    }

    // ── Chart of Accounts ─────────────────────────────────────────────────

    public async Task<IActionResult> ChartOfAccounts()
    {
        if (!User.HasPermission(Permissions.Accounting.View)) return Forbid();
        Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
        Response.Headers["Pragma"]        = "no-cache";
        await _accounting.SeedDefaultChartAsync();
        var tree = await _accounting.GetChartOfAccountsAsync();

        var flat = new List<(AccountNodeDto node, int depth)>();
        void Flatten(IEnumerable<AccountNodeDto> nodes, int d = 0)
        {
            foreach (var n in nodes) { flat.Add((n, d)); Flatten(n.Children, d + 1); }
        }
        Flatten(tree);
        ViewBag.FlatAccounts    = flat;
        ViewBag.HasJournalData  = await _accounting.HasJournalEntriesAsync();

        return View(tree);
    }

    [HttpPost]
    public async Task<IActionResult> SaveAccount([FromBody] SaveAccountNodeDto dto)
    {
        if (!User.HasPermission(Permissions.Accounting.Add) && !User.HasPermission(Permissions.Accounting.Edit))
            return Forbid();
        if (string.IsNullOrWhiteSpace(dto.Code) || string.IsNullOrWhiteSpace(dto.NameAr))
            return BadRequest("Code and Arabic name are required.");
        var id = await _accounting.SaveAccountAsync(dto);
        return Ok(new { id });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteAccount(Guid id)
    {
        if (!User.HasPermission(Permissions.Accounting.Delete)) return Forbid();
        await _accounting.DeleteAccountAsync(id);
        return RedirectToAction(nameof(ChartOfAccounts));
    }

    // ── Manual Journal Entry ──────────────────────────────────────────────

    private async Task PopulateManualEntryViewBag()
    {
        await _accounting.SeedDefaultChartAsync();
        var accounts = await _accounting.GetFlatAccountsAsync();
        ViewBag.Accounts      = accounts.Where(a => a.IsLeaf).ToList();
        ViewBag.CustomersJson = System.Text.Json.JsonSerializer.Serialize((await _customers.GetAllAsync()).Select(c => new { id = c.Id, name = c.Name }));
        ViewBag.VendorsJson   = System.Text.Json.JsonSerializer.Serialize((await _vendors.GetAllAsync()).Select(v => new { id = v.Id, name = v.Name }));
        ViewBag.CarriersJson  = System.Text.Json.JsonSerializer.Serialize((await _carriers.GetAllAsync()).Select(c => new { id = c.Id, name = c.Name }));
        ViewBag.EmployeesJson = System.Text.Json.JsonSerializer.Serialize((await _employees.GetAllAsync()).Select(e => new { id = e.Id, name = e.Name }));
        ViewBag.BanksJson    = "[{\"id\":\"\",\"name\":\"بنك الراجحي\"},{\"id\":\"\",\"name\":\"بنك إنما\"}]";
        ViewBag.CostCenters  = (await _costCenters.GetAllAsync()).Where(c => c.IsActive).ToList();
    }

    public async Task<IActionResult> ManualEntry()
    {
        if (!User.HasPermission(Permissions.Accounting.Add)) return Forbid();
        await PopulateManualEntryViewBag();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ManualEntry(SaveJournalEntryDto dto)
    {
        if (!User.HasPermission(Permissions.Accounting.Add)) return Forbid();
        if (!ModelState.IsValid)
        {
            await PopulateManualEntryViewBag();
            return View(dto);
        }

        var lines = dto.Lines.Where(l => l.Debit > 0 || l.Credit > 0).ToList();
        if (lines.Count < 2)
        {
            ModelState.AddModelError("", "يجب إدخال سطرين على الأقل / At least 2 lines required.");
            await PopulateManualEntryViewBag();
            return View(dto);
        }

        var totalDebit  = lines.Sum(l => l.Debit);
        var totalCredit = lines.Sum(l => l.Credit);
        if (Math.Abs(totalDebit - totalCredit) > 0.01m)
        {
            ModelState.AddModelError("", "مجموع المدين يجب أن يساوي مجموع الدائن / Debits must equal credits.");
            await PopulateManualEntryViewBag();
            return View(dto);
        }

        dto.Lines = lines;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var id = await _accounting.CreateJournalEntryAsync(dto, userId);
        var entry = await _accounting.GetJournalEntryAsync(id);
        TempData["Success"] = entry != null
            ? $"تم حفظ القيد {entry.EntryNumber} بنجاح ✓"
            : "تم حفظ القيد بنجاح";
        return RedirectToAction(nameof(ChartOfAccounts));
    }

    // ── Journal List ──────────────────────────────────────────────────────

    private const int JournalPageSize = 20;

    public async Task<IActionResult> JournalList(DateTime? from, DateTime? to, int page = 1)
    {
        if (!User.HasPermission(Permissions.Accounting.View)) return Forbid();
        var total      = await _accounting.CountJournalEntriesAsync(from, to);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)JournalPageSize));
        page           = Math.Clamp(page, 1, totalPages);
        var entries    = await _accounting.GetJournalEntriesPagedAsync(from, to, page, JournalPageSize);
        ViewBag.From       = from;
        ViewBag.To         = to;
        ViewBag.Page       = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalRows  = total;
        return View(entries);
    }

    public async Task<IActionResult> JournalDetails(Guid id)
    {
        if (!User.HasPermission(Permissions.Accounting.View)) return Forbid();
        var entry = await _accounting.GetJournalEntryAsync(id);
        if (entry == null) return NotFound();
        return View(entry);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteJournalEntry(Guid id)
    {
        if (!User.HasPermission(Permissions.Accounting.Delete)) return Forbid();
        await _accounting.DeleteJournalEntryAsync(id);
        TempData["Success"] = "تم حذف القيد";
        return RedirectToAction(nameof(JournalList));
    }

    // ── Backfill ──────────────────────────────────────────────────────────

    public IActionResult Backfill()
    {
        if (!User.HasPermission(Permissions.Accounting.Edit)) return Forbid();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Backfill(string confirm)
    {
        if (!User.HasPermission(Permissions.Accounting.Edit)) return Forbid();
        var userId  = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var created = await _accounting.BackfillAsync(userId);
        TempData["Success"] = $"تم ترحيل {created} قيد محاسبي من البيانات الموجودة";
        return RedirectToAction(nameof(JournalList));
    }

    // ── Account Ledger ────────────────────────────────────────────────────

    private const int LedgerPageSize = 20;

    public async Task<IActionResult> AccountLedger(Guid? accountId, DateTime? from, DateTime? to, string? party, int page = 1)
    {
        if (!User.HasPermission(Permissions.Accounting.View)) return Forbid();
        var accounts = await _accounting.GetFlatAccountsAsync();
        ViewBag.Accounts  = accounts.Where(a => a.IsLeaf
            && a.AccountType != InvoiceMS.Domain.Enums.AccountType.Equity
            && a.AccountType != InvoiceMS.Domain.Enums.AccountType.Expense).ToList();
        ViewBag.AccountId = accountId;
        ViewBag.From      = from;
        ViewBag.To        = to;
        ViewBag.Party     = party;

        if (accountId.HasValue)
        {
            var account = accounts.FirstOrDefault(a => a.Id == accountId);
            ViewBag.SelectedAccount = account;

            var parties = await _accounting.GetDistinctPartiesForAccountAsync(accountId.Value);
            ViewBag.Parties = parties;

            // Opening balance = account's static opening balance + all movements before `from`
            decimal openingBalance = account?.OpeningBalance ?? 0m;
            if (from.HasValue)
            {
                var preEntries = await _accounting.GetJournalEntriesAsync(null, from.Value.AddDays(-1));
                openingBalance += preEntries
                    .SelectMany(e => e.Lines.Where(l => l.AccountNodeId == accountId.Value
                                                     && (string.IsNullOrEmpty(party) || l.PartyName == party)))
                    .Sum(l => l.Debit - l.Credit);
            }

            var entries = await _accounting.GetJournalEntriesAsync(from, to);
            var allRows = entries
                .SelectMany(e => e.Lines
                    .Where(l => l.AccountNodeId == accountId.Value
                             && (string.IsNullOrEmpty(party) || l.PartyName == party))
                    .Select(l =>
                    {
                        var counter = e.Lines
                            .Where(x => x.AccountNodeId != accountId.Value)
                            .OrderByDescending(x => x.Debit + x.Credit)
                            .FirstOrDefault();
                        return new LedgerRowVm
                        {
                            EntryId              = e.Id,
                            Date                 = e.Date,
                            EntryNumber          = e.EntryNumber,
                            Source               = e.Source,
                            DescriptionAr        = e.DescriptionAr,
                            DescriptionEn        = e.DescriptionEn,
                            Debit                = l.Debit,
                            Credit               = l.Credit,
                            Notes                = l.Notes,
                            CounterAccountCode   = counter?.AccountCode   ?? "",
                            CounterAccountNameAr = counter?.AccountNameAr ?? "",
                            CounterAccountNameEn = counter?.AccountNameEn ?? "",
                            PartyName            = l.PartyName,
                            CostCenterCode       = l.CostCenterCode,
                            CostCenterNameAr     = l.CostCenterNameAr,
                            CostCenterNameEn     = l.CostCenterNameEn
                        };
                    }))
                .OrderBy(x => x.Date).ThenBy(x => x.EntryNumber)
                .ToList();

            int totalRows  = allRows.Count;
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalRows / (double)LedgerPageSize));
            page = Math.Clamp(page, 1, totalPages);

            // Opening balance for this page = global opening + all rows before this page
            decimal pageOpeningBalance = openingBalance
                + allRows.Take((page - 1) * LedgerPageSize).Sum(r => r.Debit - r.Credit);

            ViewBag.OpeningBalance = pageOpeningBalance;
            ViewBag.PeriodDebit    = allRows.Sum(r => r.Debit);
            ViewBag.PeriodCredit   = allRows.Sum(r => r.Credit);
            ViewBag.ClosingBalance = openingBalance + allRows.Sum(r => r.Debit - r.Credit);
            ViewBag.TotalRows      = totalRows;
            ViewBag.Page           = page;
            ViewBag.TotalPages     = totalPages;
            ViewBag.Ledger         = allRows.Skip((page - 1) * LedgerPageSize).Take(LedgerPageSize).ToList();
        }

        return View();
    }

    // ── Trial Balance ──────────────────────────────────────────────────────

    public async Task<IActionResult> TrialBalance(DateTime? from, DateTime? to)
    {
        if (!User.HasPermission(Permissions.Accounting.View)) return Forbid();
        var fromDate = from ?? new DateTime(DateTime.Today.Year, 1, 1);
        var toDate   = to   ?? DateTime.Today;
        var rows     = await _accounting.GetTrialBalanceAsync(fromDate, toDate);
        ViewBag.From = fromDate;
        ViewBag.To   = toDate;
        return View(rows);
    }
}

public class LedgerRowVm
{
    public Guid     EntryId              { get; set; }
    public DateTime Date                 { get; set; }
    public string   EntryNumber          { get; set; } = "";
    public string   Source               { get; set; } = "";
    public string   DescriptionAr        { get; set; } = "";
    public string   DescriptionEn        { get; set; } = "";
    public decimal  Debit                { get; set; }
    public decimal  Credit               { get; set; }
    public string?  Notes                { get; set; }
    public string   CounterAccountCode   { get; set; } = "";
    public string   CounterAccountNameAr { get; set; } = "";
    public string   CounterAccountNameEn { get; set; } = "";
    public string?  PartyName            { get; set; }
    public string?  CostCenterCode       { get; set; }
    public string?  CostCenterNameAr     { get; set; }
    public string?  CostCenterNameEn     { get; set; }
}
