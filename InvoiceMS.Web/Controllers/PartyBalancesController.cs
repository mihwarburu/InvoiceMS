using ClosedXML.Excel;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class PartyBalancesController : Controller
{
    private readonly AppDbContext _db;

    public PartyBalancesController(AppDbContext db)
    {
        _db = db;
    }

    public IActionResult Index() => View(new PartyBalancesVm());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(IFormFile? file, string partyType)
    {
        var vm = new PartyBalancesVm { PartyType = partyType };

        if (file == null || file.Length == 0)
        {
            ModelState.AddModelError("", "الرجاء اختيار ملف Excel.");
            return View("Index", vm);
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext != ".xlsx" && ext != ".xls")
        {
            ModelState.AddModelError("", "يجب أن يكون الملف بصيغة Excel (.xlsx أو .xls).");
            return View("Index", vm);
        }

        try
        {
            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            using var wb = new XLWorkbook(stream);
            var ws = wb.Worksheets.First();

            int headerRow = -1;
            int partyCol  = -1;
            int amountCol = -1;

            for (int r = 1; r <= Math.Min(10, ws.LastRowUsed()?.RowNumber() ?? 1); r++)
            {
                for (int c = 1; c <= (ws.LastColumnUsed()?.ColumnNumber() ?? 1); c++)
                {
                    var cell = ws.Cell(r, c).GetString().Trim();
                    if (cell.Contains("الطرف"))  partyCol  = c;
                    if (cell.Contains("المبلغ")) amountCol = c;
                }
                if (partyCol > 0 && amountCol > 0) { headerRow = r; break; }
            }

            if (headerRow < 0)
            {
                ModelState.AddModelError("", "لم يتم العثور على أعمدة 'الطرف المعني' و'المبلغ المستحق' في الملف.");
                return View("Index", vm);
            }

            var lastRow = ws.LastRowUsed()?.RowNumber() ?? headerRow;
            for (int r = headerRow + 1; r <= lastRow; r++)
            {
                var party  = ws.Cell(r, partyCol).GetString().Trim();
                var rawAmt = ws.Cell(r, amountCol).GetString().Trim();

                if (string.IsNullOrEmpty(party)) continue;

                decimal.TryParse(rawAmt.Replace(",", ""), out var amount);
                vm.Rows.Add(new PartyBalanceRow { Party = party, Amount = amount });
            }

            vm.FileName = file.FileName;
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", $"خطأ في قراءة الملف: {ex.Message}");
        }

        return View("Index", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(string partyType, string? fileName, List<PartyBalanceRow> rows)
    {
        var now = DateTime.UtcNow;
        var file = fileName ?? string.Empty;

        // Replace all existing rows for this party type
        var existing = await _db.PartyImportedBalances
            .Where(p => p.PartyType == partyType)
            .ToListAsync();
        _db.PartyImportedBalances.RemoveRange(existing);

        _db.PartyImportedBalances.AddRange(rows.Select(r => new PartyImportedBalance
        {
            Id         = Guid.NewGuid(),
            PartyType  = partyType,
            PartyName  = r.Party,
            Amount     = r.Amount,
            ImportedAt = now,
            FileName   = file,
        }));

        await _db.SaveChangesAsync();

        var label = partyType == "Supplier" ? "الموردون" : "العملاء";
        TempData["Success"] = $"تم حفظ {rows.Count} صف لـ {label} بنجاح.";
        return RedirectToAction(nameof(Saved), new { partyType });
    }

    public async Task<IActionResult> Saved(string partyType = "Supplier")
    {
        var rows = await _db.PartyImportedBalances
            .Where(p => p.PartyType == partyType)
            .OrderBy(p => p.PartyName)
            .ToListAsync();

        var vm = new PartyBalancesVm
        {
            PartyType = partyType,
            FileName  = rows.FirstOrDefault()?.FileName,
            Rows      = rows.Select(r => new PartyBalanceRow { Party = r.PartyName, Amount = r.Amount }).ToList(),
            SavedAt   = rows.FirstOrDefault()?.ImportedAt,
        };
        return View("Index", vm);
    }
}

public class PartyBalancesVm
{
    public string              PartyType { get; set; } = "Supplier";
    public string?             FileName  { get; set; }
    public DateTime?           SavedAt   { get; set; }
    public bool                IsSaved   { get; set; }
    public List<PartyBalanceRow> Rows    { get; set; } = new();
    public decimal             Total     => Rows.Sum(r => r.Amount);
}

public class PartyBalanceRow
{
    public string  Party  { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
