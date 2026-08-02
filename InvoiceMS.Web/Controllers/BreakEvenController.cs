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
            .Include(c => c.Vendor)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.CreatedAt)
            .ToListAsync();

        var rows = await BuildRowsAsync(configs, settings);

        ViewBag.Settings = settings;
        ViewBag.Vendors  = new SelectList(await _db.Vendors.OrderBy(v => v.Name).ToListAsync(), "Id", "Name");
        ViewBag.Materials = MaterialSelectList();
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
    public async Task<IActionResult> AddConfig(Guid vendorId, string materialType, decimal fixedCost)
    {
        if (!User.HasPermission(Permissions.BreakEven.Add)) return Forbid();

        if (!Enum.TryParse<MaterialType>(materialType, out var mt))
        {
            TempData["Error"] = "نوع المادة غير صالح / Invalid material type.";
            return RedirectToAction(nameof(Index));
        }

        if (await _db.BreakEvenConfigs.AnyAsync(c => c.VendorId == vendorId && c.MaterialType == mt))
        {
            TempData["Error"] = "هذا المورد والصنف مُضاف مسبقاً / This vendor + material already exists.";
            return RedirectToAction(nameof(Index));
        }

        var maxOrder = await _db.BreakEvenConfigs.MaxAsync(c => (int?)c.SortOrder) ?? 0;
        _db.BreakEvenConfigs.Add(new BreakEvenConfig
        {
            Id           = Guid.NewGuid(),
            VendorId     = vendorId,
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
        TempData["Success"] = "تم الحذف / Deleted.";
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
            .Include(c => c.Vendor)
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

        var vendorIds = configs.Select(c => c.VendorId).Distinct().ToList();
        var materials = configs.Select(c => c.MaterialType).Distinct().ToList();

        // Single query: aggregate invoice data by vendor + material + invoice type
        var invoiceAgg = await _db.Invoices
            .Where(i => vendorIds.Contains(i.VendorId)
                     && materials.Contains(i.MaterialType)
                     && !i.IsDeleted
                     && i.Weight > 0)
            .GroupBy(i => new { i.VendorId, i.MaterialType, i.InvoiceType })
            .Select(g => new
            {
                g.Key.VendorId,
                g.Key.MaterialType,
                g.Key.InvoiceType,
                TotalWeight    = g.Sum(i => i.Weight),
                TotalRevenue   = g.Sum(i => i.Total),
                TotalTransport = g.Sum(i => i.TransportPrice),
                AvgUnitPrice   = g.Average(i => i.UnitPrice)
            })
            .ToListAsync();

        // Daily tonnage from Customer invoices for the selected month (Analysis only)
        Dictionary<(Guid VendorId, MaterialType Mat, int Day), decimal> dailyMap = new();
        Dictionary<(Guid VendorId, MaterialType Mat, Guid? CustomerId), (string Name, decimal Tons, decimal Revenue)> clientMap = new();

        if (year.HasValue && month.HasValue)
        {
            var y = year.Value;
            var m = month.Value;

            var customerInvoices = await _db.Invoices
                .Where(i => vendorIds.Contains(i.VendorId)
                         && materials.Contains(i.MaterialType)
                         && i.InvoiceType == InvoiceType.Customer
                         && !i.IsDeleted
                         && i.Weight > 0
                         && i.InvoiceDate.Year  == y
                         && i.InvoiceDate.Month == m)
                .Select(i => new
                {
                    i.VendorId,
                    i.MaterialType,
                    Day        = i.InvoiceDate.Day,
                    i.Weight,
                    i.Total,
                    i.CustomerId,
                    CustomerName = i.Customer != null ? i.Customer.Name : ""
                })
                .ToListAsync();

            foreach (var inv in customerInvoices)
            {
                var dk = (inv.VendorId, inv.MaterialType, inv.Day);
                dailyMap[dk] = dailyMap.GetValueOrDefault(dk) + inv.Weight;

                var ck = (inv.VendorId, inv.MaterialType, inv.CustomerId);
                if (clientMap.TryGetValue(ck, out var existing))
                    clientMap[ck] = (existing.Name, existing.Tons + inv.Weight, existing.Revenue + inv.Total);
                else
                    clientMap[ck] = (inv.CustomerName, inv.Weight, inv.Total);
            }
        }

        var rows = new List<BreakEvenRowViewModel>();
        foreach (var cfg in configs)
        {
            var sale      = invoiceAgg.FirstOrDefault(x => x.VendorId == cfg.VendorId && x.MaterialType == cfg.MaterialType && x.InvoiceType == InvoiceType.Customer);
            var purchase  = invoiceAgg.FirstOrDefault(x => x.VendorId == cfg.VendorId && x.MaterialType == cfg.MaterialType && x.InvoiceType == InvoiceType.Vendor);
            var carrier   = invoiceAgg.FirstOrDefault(x => x.VendorId == cfg.VendorId && x.MaterialType == cfg.MaterialType && x.InvoiceType == InvoiceType.Carrier);

            var avgSale      = sale?.AvgUnitPrice ?? 0;
            var avgPurchase  = purchase?.AvgUnitPrice ?? 0;
            var avgTransport = (carrier != null && carrier.TotalWeight > 0)
                               ? carrier.TotalTransport / carrier.TotalWeight : 0;

            var row = new BreakEvenRowViewModel
            {
                ConfigId        = cfg.Id,
                VendorId        = cfg.VendorId,
                VendorName      = cfg.Vendor.Name,
                MaterialLabel   = MaterialLabel(cfg.MaterialType),
                FixedCost       = cfg.FixedCost,
                AvgSalePrice    = avgSale,
                AvgPurchasePrice = avgPurchase,
                AvgTransportTon = avgTransport,
                WorkingDays     = settings.WorkingDays,
                TruckCapacity   = settings.TruckCapacity
            };

            // Daily tons and client breakdown (analysis only)
            if (year.HasValue && month.HasValue)
            {
                int daysInMonth = DateTime.DaysInMonth(year.Value, month.Value);
                for (int d = 1; d <= daysInMonth; d++)
                {
                    var tons = dailyMap.GetValueOrDefault((cfg.VendorId, cfg.MaterialType, d));
                    if (tons > 0) row.DailyTons[d] = tons;
                }

                var totalForRow = row.TotalTons;
                row.ClientShares = clientMap
                    .Where(kv => kv.Key.VendorId == cfg.VendorId && kv.Key.Mat == cfg.MaterialType)
                    .Select(kv => new ClientShareViewModel
                    {
                        ClientName = string.IsNullOrEmpty(kv.Value.Name) ? "—" : kv.Value.Name,
                        Tons       = kv.Value.Tons,
                        Revenue    = kv.Value.Revenue,
                        Pct        = totalForRow > 0 ? kv.Value.Tons / totalForRow * 100 : 0
                    })
                    .OrderByDescending(x => x.Tons)
                    .ToList();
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

    private static SelectList MaterialSelectList() => new(
        new[]
        {
            new { Value = nameof(MaterialType.ThreeFourths),    Text = "3/4"  },
            new { Value = nameof(MaterialType.ThreeEighths),    Text = "3/8"  },
            new { Value = nameof(MaterialType.ThreeSixteenths), Text = "3/16" }
        },
        "Value", "Text");
}
