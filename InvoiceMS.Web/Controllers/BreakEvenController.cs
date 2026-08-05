using InvoiceMS.Application.Constants;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Domain.Enums;
using InvoiceMS.Infrastructure.Data;
using InvoiceMS.Web.Extensions;
using InvoiceMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class BreakEvenController : Controller
{
    private readonly AppDbContext _db;

    public BreakEvenController(AppDbContext db) => _db = db;

    // ── Setup ──────────────────────────────────────────────────────────────

    public async Task<IActionResult> Index()
    {
        if (!User.HasPermission(Permissions.BreakEven.View)) return Forbid();

        var settings = await GetOrCreateSettingsAsync();
        var configs  = await _db.BreakEvenConfigs
            .Include(c => c.Customer)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.CreatedAt)
            .ToListAsync();

        var rows       = await BuildRowsAsync(configs, settings);
        var autoSuggest = await BuildAutoSuggestAsync(configs);

        ViewBag.Settings    = settings;
        ViewBag.Customers   = new SelectList(await _db.Customers.OrderBy(v => v.Name).ToListAsync(), "Id", "Name");
        ViewBag.Materials   = MaterialSelectList();
        ViewBag.AutoSuggest = autoSuggest;
        return View(rows);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSettings(decimal truckCapacity, int workingDays)
    {
        if (!User.HasPermission(Permissions.BreakEven.Edit)) return Forbid();
        var s = await GetOrCreateSettingsAsync();
        s.TruckCapacity = truckCapacity;
        s.WorkingDays   = workingDays;
        await _db.SaveChangesAsync();
        TempData["Success"] = "تم حفظ الإعدادات / Settings saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddConfig(Guid customerId, string materialType, decimal fixedCost)
    {
        if (!User.HasPermission(Permissions.BreakEven.Add)) return Forbid();

        if (!Enum.TryParse<MaterialType>(materialType, out var mt))
        {
            TempData["Error"] = "نوع المادة غير صالح / Invalid material type.";
            return RedirectToAction(nameof(Index));
        }

        if (await _db.BreakEvenConfigs.AnyAsync(c => c.CustomerId == customerId && c.MaterialType == mt))
        {
            TempData["Error"] = "هذا العميل والصنف مُضافان مسبقاً / This client + material already exists.";
            return RedirectToAction(nameof(Index));
        }

        var maxOrder = await _db.BreakEvenConfigs.MaxAsync(c => (int?)c.SortOrder) ?? 0;
        _db.BreakEvenConfigs.Add(new BreakEvenConfig
        {
            Id           = Guid.NewGuid(),
            CustomerId   = customerId,
            MaterialType = mt,
            FixedCost    = fixedCost,
            SortOrder    = maxOrder + 1,
            CreatedAt    = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "تمت الإضافة / Row added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateTotalFixedCost(decimal newTotal)
    {
        if (!User.HasPermission(Permissions.BreakEven.Edit)) return Forbid();

        var settings = await GetOrCreateSettingsAsync();
        var oldTotal = settings.TotalFixedCost;

        if (oldTotal > 0 && newTotal > 0)
        {
            var configs = await _db.BreakEvenConfigs.ToListAsync();
            var scale   = newTotal / oldTotal;
            foreach (var cfg in configs)
                cfg.FixedCost = Math.Round(cfg.FixedCost * scale, 2);
        }

        settings.TotalFixedCost = Math.Round(newTotal, 2);
        await _db.SaveChangesAsync();

        TempData["Success"] = isAr()
            ? $"تم تحديث الإجمالي إلى {newTotal:N2} ريال وإعادة توزيع التكاليف على جميع الصفوف"
            : $"Total updated to {newTotal:N2} SAR — all rows rescaled proportionally.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditFixedCost(Guid id, decimal fixedCost)
    {
        if (!User.HasPermission(Permissions.BreakEven.Edit)) return Forbid();
        var cfg = await _db.BreakEvenConfigs.FindAsync(id);
        if (cfg == null) return NotFound();
        cfg.FixedCost = fixedCost;
        await _db.SaveChangesAsync();
        TempData["Success"] = "تم التحديث / Updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfig(Guid id)
    {
        if (!User.HasPermission(Permissions.BreakEven.Delete)) return Forbid();
        var cfg = await _db.BreakEvenConfigs.FindAsync(id);
        if (cfg != null) { _db.BreakEvenConfigs.Remove(cfg); await _db.SaveChangesAsync(); }

        // Rescale remaining rows so they still sum to TotalFixedCost
        var settings  = await GetOrCreateSettingsAsync();
        var remaining = await _db.BreakEvenConfigs.ToListAsync();
        if (settings.TotalFixedCost > 0 && remaining.Count > 0)
        {
            var currentSum = remaining.Sum(c => c.FixedCost);
            if (currentSum > 0)
            {
                var scale = settings.TotalFixedCost / currentSum;
                foreach (var r in remaining)
                    r.FixedCost = Math.Round(r.FixedCost * scale, 2);
                await _db.SaveChangesAsync();
            }
        }

        TempData["Success"] = isAr()
            ? "تم الحذف وإعادة توزيع التكاليف على الصفوف المتبقية"
            : "Row deleted — fixed costs redistributed across remaining rows.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetAll()
    {
        if (!User.HasPermission(Permissions.BreakEven.Delete)) return Forbid();
        var all = await _db.BreakEvenConfigs.ToListAsync();
        _db.BreakEvenConfigs.RemoveRange(all);
        var settings = await GetOrCreateSettingsAsync();
        settings.TotalFixedCost = 0;
        await _db.SaveChangesAsync();
        TempData["Success"] = "تم مسح جميع الصفوف — أدخل التكاليف الثابتة الجديدة / All rows cleared — enter new fixed costs.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyAutoSuggest(decimal totalFixedCost)
    {
        if (!User.HasPermission(Permissions.BreakEven.Add)) return Forbid();

        // Top 3 clients × all 3 material types — per (client, material) tonnage from Customer invoices
        var topClientIds = await _db.Invoices
            .Where(i => i.InvoiceType == InvoiceType.Customer && !i.IsDeleted && i.Weight > 0 && i.CustomerId != null)
            .GroupBy(i => i.CustomerId)
            .Select(g => new { CustomerId = g.Key, TotalTons = g.Sum(i => i.Weight) })
            .OrderByDescending(x => x.TotalTons)
            .Take(3)
            .Select(x => x.CustomerId)
            .ToListAsync();

        if (!topClientIds.Any())
        {
            TempData["Error"] = isAr()
                ? "لا توجد فواتير مبيعات كافية"
                : "No sales invoices found.";
            return RedirectToAction(nameof(Index));
        }

        // Per (client, material) tonnage breakdown
        var pairs = await _db.Invoices
            .Where(i => i.InvoiceType == InvoiceType.Customer
                     && !i.IsDeleted && i.Weight > 0
                     && i.CustomerId != null
                     && topClientIds.Contains(i.CustomerId))
            .GroupBy(i => new { i.CustomerId, i.MaterialType })
            .Select(g => new
            {
                CustomerId   = g.Key.CustomerId,
                MaterialType = g.Key.MaterialType,
                Tons         = g.Sum(i => i.Weight)
            })
            .ToListAsync();

        var grandTotal = pairs.Sum(p => p.Tons);
        if (grandTotal == 0)
        {
            TempData["Error"] = isAr() ? "لا توجد بيانات كافية" : "No data found.";
            return RedirectToAction(nameof(Index));
        }

        var allMaterials = Enum.GetValues<MaterialType>();
        var maxOrder = await _db.BreakEvenConfigs.MaxAsync(c => (int?)c.SortOrder) ?? 0;
        int added = 0;

        foreach (var cid in topClientIds)
        {
            foreach (var mt in allMaterials)
            {
                if (await _db.BreakEvenConfigs.AnyAsync(x => x.CustomerId == cid && x.MaterialType == mt))
                    continue;

                var tons  = pairs.FirstOrDefault(p => p.CustomerId == cid && p.MaterialType == mt)?.Tons ?? 0;
                var share = tons > 0 ? tons / grandTotal : 0;

                _db.BreakEvenConfigs.Add(new BreakEvenConfig
                {
                    Id           = Guid.NewGuid(),
                    CustomerId   = cid!.Value,
                    MaterialType = mt,
                    FixedCost    = Math.Round(totalFixedCost * share, 2),
                    SortOrder    = ++maxOrder,
                    CreatedAt    = DateTime.UtcNow
                });
                added++;
            }
        }

        var settings = await GetOrCreateSettingsAsync();
        settings.TotalFixedCost = Math.Round(totalFixedCost, 2);
        await _db.SaveChangesAsync();
        TempData["Success"] = isAr()
            ? $"تمت إضافة {added} صف تلقائياً بناءً على بيانات الفواتير"
            : $"{added} row(s) auto-added from invoice data.";
        return RedirectToAction(nameof(Index));
    }

    // ── Analysis ───────────────────────────────────────────────────────────

    public async Task<IActionResult> Analysis(int? year, int? month)
    {
        if (!User.HasPermission(Permissions.BreakEven.View)) return Forbid();

        var now = DateTime.Today;
        year  ??= now.Year;
        month ??= now.Month;

        var settings = await GetOrCreateSettingsAsync();
        var configs  = await _db.BreakEvenConfigs
            .Include(c => c.Customer)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.CreatedAt)
            .ToListAsync();

        var rows = await BuildRowsAsync(configs, settings, year.Value, month.Value);

        ViewBag.Year    = year.Value;
        ViewBag.Month   = month.Value;
        ViewBag.Settings = settings;
        ViewBag.Today   = now;
        return View(rows);
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private async Task<List<BreakEvenRowViewModel>> BuildRowsAsync(
        List<BreakEvenConfig> configs,
        BreakEvenSettings settings,
        int? year = null, int? month = null)
    {
        if (!configs.Any()) return [];

        var customerIds = configs.Select(c => c.CustomerId).Distinct().ToList();
        var materials   = configs.Select(c => c.MaterialType).Distinct().ToList();

        // Sale + transport: filtered by customer
        var clientAgg = await _db.Invoices
            .Where(i => customerIds.Contains(i.CustomerId!.Value)
                     && materials.Contains(i.MaterialType)
                     && !i.IsDeleted
                     && i.Weight > 0
                     && (i.InvoiceType == InvoiceType.Customer || i.InvoiceType == InvoiceType.Carrier))
            .GroupBy(i => new { i.CustomerId, i.MaterialType, i.InvoiceType })
            .Select(g => new
            {
                g.Key.CustomerId,
                g.Key.MaterialType,
                g.Key.InvoiceType,
                TotalWeight  = g.Sum(i => i.Weight),
                TotalRevenue = g.Sum(i => i.Total)
            })
            .ToListAsync();

        // Purchase: no client filter — average cost across all vendor invoices for each material
        var purchaseAgg = await _db.Invoices
            .Where(i => materials.Contains(i.MaterialType)
                     && i.InvoiceType == InvoiceType.Vendor
                     && !i.IsDeleted
                     && i.Weight > 0)
            .GroupBy(i => i.MaterialType)
            .Select(g => new
            {
                MaterialType = g.Key,
                TotalWeight  = g.Sum(i => i.Weight),
                TotalRevenue = g.Sum(i => i.Total)
            })
            .ToListAsync();

        // Daily tonnage from Customer invoices for the selected month (Analysis only)
        Dictionary<(Guid CustomerId, MaterialType Mat, int Day), decimal> dailyMap = new();

        if (year.HasValue && month.HasValue)
        {
            var y = year.Value;
            var m = month.Value;

            var monthInvoices = await _db.Invoices
                .Where(i => customerIds.Contains(i.CustomerId!.Value)
                         && materials.Contains(i.MaterialType)
                         && i.InvoiceType == InvoiceType.Customer
                         && !i.IsDeleted
                         && i.Weight > 0
                         && i.InvoiceDate.Year  == y
                         && i.InvoiceDate.Month == m)
                .Select(i => new { i.CustomerId, i.MaterialType, Day = i.InvoiceDate.Day, i.Weight })
                .ToListAsync();

            foreach (var inv in monthInvoices)
            {
                var dk = (inv.CustomerId!.Value, inv.MaterialType, inv.Day);
                dailyMap[dk] = dailyMap.GetValueOrDefault(dk) + inv.Weight;
            }
        }

        var rows = new List<BreakEvenRowViewModel>();
        foreach (var cfg in configs)
        {
            var sale     = clientAgg.FirstOrDefault(x => x.CustomerId == cfg.CustomerId && x.MaterialType == cfg.MaterialType && x.InvoiceType == InvoiceType.Customer);
            var carrier  = clientAgg.FirstOrDefault(x => x.CustomerId == cfg.CustomerId && x.MaterialType == cfg.MaterialType && x.InvoiceType == InvoiceType.Carrier);
            var purchase = purchaseAgg.FirstOrDefault(x => x.MaterialType == cfg.MaterialType);

            var avgSale      = (sale     != null && sale.TotalWeight     > 0) ? sale.TotalRevenue     / sale.TotalWeight     : 0;
            var avgPurchase  = (purchase != null && purchase.TotalWeight > 0) ? purchase.TotalRevenue / purchase.TotalWeight : 0;
            var avgTransport = (carrier  != null && carrier.TotalWeight  > 0) ? carrier.TotalRevenue  / carrier.TotalWeight  : 0;

            var row = new BreakEvenRowViewModel
            {
                ConfigId         = cfg.Id,
                CustomerId       = cfg.CustomerId,
                CustomerName     = cfg.Customer.Name,
                MaterialLabel    = MaterialLabel(cfg.MaterialType),
                FixedCost        = cfg.FixedCost,
                AvgSalePrice     = avgSale,
                AvgPurchasePrice = avgPurchase,
                AvgTransportTon  = avgTransport,
                WorkingDays      = settings.WorkingDays,
                TruckCapacity    = settings.TruckCapacity
            };

            if (year.HasValue && month.HasValue)
            {
                int daysInMonth = DateTime.DaysInMonth(year.Value, month.Value);
                for (int d = 1; d <= daysInMonth; d++)
                {
                    var tons = dailyMap.GetValueOrDefault((cfg.CustomerId, cfg.MaterialType, d));
                    if (tons > 0) row.DailyTons[d] = tons;
                }
            }

            rows.Add(row);
        }

        return rows;
    }

    private async Task<BreakEvenSettings> GetOrCreateSettingsAsync()
    {
        var s = await _db.BreakEvenSettings.FindAsync(1);
        if (s != null) return s;
        s = new BreakEvenSettings { Id = 1, TruckCapacity = 29, WorkingDays = 26 };
        _db.BreakEvenSettings.Add(s);
        await _db.SaveChangesAsync();
        return s;
    }

    private static string MaterialLabel(MaterialType mt) => mt switch
    {
        MaterialType.ThreeFourths    => "3/4",
        MaterialType.ThreeEighths    => "3/8",
        MaterialType.ThreeSixteenths => "3/16",
        _                            => mt.ToString()
    };

    private async Task<BreakEvenAutoSuggestViewModel> BuildAutoSuggestAsync(List<BreakEvenConfig> existingConfigs)
    {
        var vm = new BreakEvenAutoSuggestViewModel();

        // Top 3 clients by total tons sold
        var topRaw = await _db.Invoices
            .Where(i => i.InvoiceType == InvoiceType.Customer && !i.IsDeleted && i.Weight > 0 && i.CustomerId != null)
            .GroupBy(i => i.CustomerId)
            .Select(g => new { CustomerId = g.Key, TotalTons = g.Sum(i => i.Weight) })
            .OrderByDescending(x => x.TotalTons)
            .Take(3)
            .ToListAsync();

        if (!topRaw.Any()) return vm;

        var clientIds = topRaw.Select(x => x.CustomerId!.Value).ToList();
        var customers = await _db.Customers.Where(c => clientIds.Contains(c.Id)).ToListAsync();

        // Per (client, material) tonnage for those top clients
        var pairs = await _db.Invoices
            .Where(i => i.InvoiceType == InvoiceType.Customer
                     && !i.IsDeleted && i.Weight > 0
                     && i.CustomerId != null
                     && topRaw.Select(x => x.CustomerId).Contains(i.CustomerId))
            .GroupBy(i => new { i.CustomerId, i.MaterialType })
            .Select(g => new { CustomerId = g.Key.CustomerId, MaterialType = g.Key.MaterialType, Tons = g.Sum(i => i.Weight) })
            .ToListAsync();

        var grandTotal   = pairs.Sum(p => p.Tons);
        var allMaterials = Enum.GetValues<MaterialType>();

        vm.TopClients = topRaw.Select(x =>
        {
            var cid = x.CustomerId!.Value;
            return new SuggestedClientRow
            {
                CustomerId   = cid,
                CustomerName = customers.FirstOrDefault(c => c.Id == cid)?.Name ?? "—",
                TotalTons    = x.TotalTons,
                Pct          = grandTotal > 0 ? x.TotalTons / grandTotal * 100 : 0,
                Materials    = allMaterials.Select(mt => new SuggestedMaterialRow
                {
                    MaterialType      = mt,
                    Label             = MaterialLabel(mt),
                    Tons              = pairs.FirstOrDefault(p => p.CustomerId == cid && p.MaterialType == mt)?.Tons ?? 0,
                    SharePct          = grandTotal > 0
                                        ? (pairs.FirstOrDefault(p => p.CustomerId == cid && p.MaterialType == mt)?.Tons ?? 0) / grandTotal * 100
                                        : 0,
                    AlreadyConfigured = existingConfigs.Any(e => e.CustomerId == cid && e.MaterialType == mt)
                }).ToList()
            };
        }).ToList();

        return vm;
    }

    private bool isAr() =>
        System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");

    private static SelectList MaterialSelectList() => new(
        new[]
        {
            new { Value = nameof(MaterialType.ThreeFourths),    Text = "3/4"  },
            new { Value = nameof(MaterialType.ThreeEighths),    Text = "3/8"  },
            new { Value = nameof(MaterialType.ThreeSixteenths), Text = "3/16" }
        },
        "Value", "Text");
}
