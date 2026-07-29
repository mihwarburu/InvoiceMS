using InvoiceMS.Application.Constants;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Domain.Enums;
using InvoiceMS.Infrastructure.Data;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class PackagesController : Controller
{
    private readonly AppDbContext _db;

    public PackagesController(AppDbContext db) => _db = db;

    // ── Index ──────────────────────────────────────────────────────────────

    public async Task<IActionResult> Index(string? status, string? search, int page = 1)
    {
        if (!User.HasPermission(Permissions.Packages.View)) return Forbid();

        const int pageSize = 15;
        var query = _db.LoadingOrderPackages
            .Include(p => p.LoadingOrders)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.PackageNumber.Contains(search) || (p.Notes != null && p.Notes.Contains(search)));

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<PackageStatus>(status, out var parsedStatus))
            query = query.Where(p => p.Status == parsedStatus);

        // Non-admins see only their own packages
        if (!User.IsInRole("Admin"))
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";
            query = query.Where(p => p.CreatedByUserId == userId);
        }

        var total = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        page = Math.Max(1, Math.Min(page, Math.Max(1, totalPages)));

        var packages = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();

        ViewBag.Status     = status;
        ViewBag.Search     = search;
        ViewBag.Page       = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        return View(packages);
    }

    // ── Create ─────────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        if (!User.HasPermission(Permissions.Packages.Add)) return Forbid();
        ViewBag.NextNumber = await NextPackageNumberAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string packageNumber, int totalOrders, string? notes)
    {
        if (!User.HasPermission(Permissions.Packages.Add)) return Forbid();

        if (string.IsNullOrWhiteSpace(packageNumber))
            ModelState.AddModelError("packageNumber", "رقم الحزمة مطلوب.");
        if (totalOrders < 1 || totalOrders > 100)
            ModelState.AddModelError("totalOrders", "يجب أن يكون عدد الأوامر بين 1 و 100.");
        if (await _db.LoadingOrderPackages.AnyAsync(p => p.PackageNumber == packageNumber.Trim()))
            ModelState.AddModelError("packageNumber", "رقم الحزمة مستخدم مسبقاً.");

        if (!ModelState.IsValid)
        {
            ViewBag.NextNumber = packageNumber;
            return View();
        }

        var userId   = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";
        var userName = User.Identity?.Name ?? "";

        var pkg = new LoadingOrderPackage
        {
            Id                = Guid.NewGuid(),
            PackageNumber     = packageNumber.Trim(),
            TotalOrders       = totalOrders,
            Notes             = notes?.Trim(),
            Status            = PackageStatus.Draft,
            CreatedByUserId   = userId,
            CreatedByUserName = userName,
            CreatedAt         = DateTime.UtcNow
        };

        _db.LoadingOrderPackages.Add(pkg);
        await _db.SaveChangesAsync();

        TempData["Success"] = "تم إنشاء الحزمة. أضف أوامر التحميل.";
        return RedirectToAction(nameof(Details), new { id = pkg.Id });
    }

    // ── Details ────────────────────────────────────────────────────────────

    public async Task<IActionResult> Details(Guid id)
    {
        if (!User.HasPermission(Permissions.Packages.View)) return Forbid();

        var pkg = await _db.LoadingOrderPackages
            .Include(p => p.LoadingOrders).ThenInclude(o => o.Items)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pkg == null) return NotFound();
        if (!User.IsInRole("Admin") && pkg.CreatedByUserId != CurrentUserId()) return Forbid();

        return View(pkg);
    }

    // ── Edit ───────────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        if (!User.HasPermission(Permissions.Packages.Edit)) return Forbid();

        var pkg = await _db.LoadingOrderPackages.FindAsync(id);
        if (pkg == null) return NotFound();
        if (!User.IsInRole("Admin") && pkg.CreatedByUserId != CurrentUserId()) return Forbid();
        if (pkg.Status != PackageStatus.Draft) { TempData["Error"] = "لا يمكن تعديل حزمة مُرسَلة."; return RedirectToAction(nameof(Details), new { id }); }

        return View(pkg);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, int totalOrders, string? notes)
    {
        if (!User.HasPermission(Permissions.Packages.Edit)) return Forbid();

        var pkg = await _db.LoadingOrderPackages.FindAsync(id);
        if (pkg == null) return NotFound();
        if (!User.IsInRole("Admin") && pkg.CreatedByUserId != CurrentUserId()) return Forbid();
        if (pkg.Status != PackageStatus.Draft) return BadRequest();

        if (totalOrders < 1 || totalOrders > 100)
            ModelState.AddModelError("totalOrders", "يجب أن يكون عدد الأوامر بين 1 و 100.");

        if (!ModelState.IsValid) return View(pkg);

        pkg.TotalOrders = totalOrders;
        pkg.Notes       = notes?.Trim();
        await _db.SaveChangesAsync();

        TempData["Success"] = "تم تحديث الحزمة.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ── Remove a loading order from package ────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveOrder(Guid id, Guid orderId)
    {
        if (!User.HasPermission(Permissions.Packages.Edit)) return Forbid();

        var pkg = await _db.LoadingOrderPackages.FindAsync(id);
        if (pkg == null) return NotFound();
        if (!User.IsInRole("Admin") && pkg.CreatedByUserId != CurrentUserId()) return Forbid();
        if (pkg.Status != PackageStatus.Draft) { TempData["Error"] = "لا يمكن تعديل حزمة مُرسَلة."; return RedirectToAction(nameof(Details), new { id }); }

        var order = await _db.LoadingOrders.FindAsync(orderId);
        if (order != null && order.PackageId == id)
        {
            order.PackageId = null;
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // ── Submit (Draft → Submitted) or Resubmit (Rejected → Submitted) ────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(Guid id)
    {
        if (!User.HasPermission(Permissions.Packages.Edit)) return Forbid();

        var pkg = await _db.LoadingOrderPackages
            .Include(p => p.LoadingOrders)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pkg == null) return NotFound();
        if (!User.IsInRole("Admin") && pkg.CreatedByUserId != CurrentUserId()) return Forbid();

        if (pkg.Status != PackageStatus.Draft && pkg.Status != PackageStatus.Rejected)
        {
            TempData["Error"] = "الحزمة مُرسَلة بالفعل.";
            return RedirectToAction(nameof(Details), new { id });
        }

        pkg.Status      = PackageStatus.Submitted;
        pkg.SubmittedAt = DateTime.UtcNow;
        pkg.ReviewedAt  = null;
        pkg.ReviewNote  = null;
        await _db.SaveChangesAsync();

        TempData["Success"] = "تم إرسال الحزمة للمراجعة.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ── Review: Approve / Reject (admin only) ──────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(Guid id, string decision, string? reviewNote)
    {
        if (!User.IsInRole("Admin")) return Forbid();

        var pkg = await _db.LoadingOrderPackages.FindAsync(id);
        if (pkg == null) return NotFound();
        if (pkg.Status != PackageStatus.Submitted) { TempData["Error"] = "يمكن مراجعة الحزم المُرسَلة فقط."; return RedirectToAction(nameof(Details), new { id }); }

        if (decision != "approve" && decision != "reject")
        {
            TempData["Error"] = "إجراء غير صالح. / Invalid action.";
            return RedirectToAction(nameof(Details), new { id });
        }

        pkg.Status     = decision == "approve" ? PackageStatus.Approved : PackageStatus.Rejected;
        pkg.ReviewedAt = DateTime.UtcNow;
        pkg.ReviewNote = reviewNote?.Trim();
        await _db.SaveChangesAsync();

        TempData["Success"] = decision == "approve" ? "تمت الموافقة على الحزمة." : "تم رفض الحزمة.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ── Delete ─────────────────────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!User.HasPermission(Permissions.Packages.Delete)) return Forbid();

        var pkg = await _db.LoadingOrderPackages
            .Include(p => p.LoadingOrders)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pkg == null) return NotFound();
        if (!User.IsInRole("Admin") && pkg.CreatedByUserId != CurrentUserId()) return Forbid();

        // Unlink orders instead of cascading delete
        foreach (var o in pkg.LoadingOrders) o.PackageId = null;
        _db.LoadingOrderPackages.Remove(pkg);
        await _db.SaveChangesAsync();

        TempData["Success"] = "تم حذف الحزمة.";
        return RedirectToAction(nameof(Index));
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private string CurrentUserId() =>
        User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";

    private async Task<string> NextPackageNumberAsync()
    {
        var last = await _db.LoadingOrderPackages
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => p.PackageNumber)
            .FirstOrDefaultAsync();

        if (last != null && int.TryParse(last, out int n)) return (n + 1).ToString();
        return (await _db.LoadingOrderPackages.CountAsync() + 1).ToString();
    }
}
