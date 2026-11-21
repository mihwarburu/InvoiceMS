using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.FixedAssets;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class FixedAssetsController : Controller
{
    private readonly IFixedAssetService  _service;
    private readonly IAccountingService  _accounting;

    public FixedAssetsController(IFixedAssetService service, IAccountingService accounting)
    {
        _service    = service;
        _accounting = accounting;
    }

    public async Task<IActionResult> Index()
    {
        if (!User.HasPermission(Permissions.FixedAssets.View)) return Forbid();
        return View(await _service.GetAllAsync());
    }

    public async Task<IActionResult> Create()
    {
        if (!User.HasPermission(Permissions.FixedAssets.Add)) return Forbid();
        await _accounting.SeedDefaultChartAsync();
        ViewBag.Accounts = (await _accounting.GetFlatAccountsAsync()).Where(a => a.IsLeaf).ToList();
        return View(new SaveFixedAssetDto { PurchaseDate = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SaveFixedAssetDto dto)
    {
        if (!User.HasPermission(Permissions.FixedAssets.Add)) return Forbid();
        if (!dto.CreditAccountId.HasValue)
            ModelState.AddModelError(nameof(dto.CreditAccountId), "يجب اختيار حساب دائن / Credit account is required");
        if (!ModelState.IsValid)
        {
            await _accounting.SeedDefaultChartAsync();
            ViewBag.Accounts = (await _accounting.GetFlatAccountsAsync()).Where(a => a.IsLeaf).ToList();
            return View(dto);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        await _service.CreateAsync(dto, userId);
        TempData["Success"] = "تم تسجيل الأصل الثابت بنجاح";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(Guid id)
    {
        if (!User.HasPermission(Permissions.FixedAssets.View)) return Forbid();
        var asset = await _service.GetAsync(id);
        if (asset == null) return NotFound();
        ViewBag.Schedule = await _service.GetScheduleAsync(id);
        return View(asset);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        if (!User.HasPermission(Permissions.FixedAssets.Edit)) return Forbid();
        var asset = await _service.GetAsync(id);
        if (asset == null) return NotFound();
        await _accounting.SeedDefaultChartAsync();
        ViewBag.Accounts = (await _accounting.GetFlatAccountsAsync()).Where(a => a.IsLeaf).ToList();
        ViewBag.HasRegistrationEntry = await _service.HasRegistrationEntryAsync(id);
        return View(new SaveFixedAssetDto
        {
            Name          = asset.Name,
            PurchasePrice = asset.PurchasePrice,
            PurchaseDate  = asset.PurchaseDate,
            Category      = asset.Category
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, SaveFixedAssetDto dto)
    {
        if (!User.HasPermission(Permissions.FixedAssets.Edit)) return Forbid();
        ModelState.Remove(nameof(dto.CreditAccountId));
        if (!ModelState.IsValid)
        {
            ViewBag.Accounts = (await _accounting.GetFlatAccountsAsync()).Where(a => a.IsLeaf).ToList();
            ViewBag.HasRegistrationEntry = await _service.HasRegistrationEntryAsync(id);
            return View(dto);
        }
        var userId = User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier) ?? "";
        await _service.UpdateAsync(id, dto, userId);
        TempData["Success"] = "تم تحديث الأصل الثابت بنجاح";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PostDepreciation(Guid id, int year, int month)
    {
        if (!User.HasPermission(Permissions.FixedAssets.Edit)) return Forbid();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        await _service.PostDepreciationAsync(id, year, month, userId);
        TempData["Success"] = $"تم ترحيل استهلاك {year}/{month:D2}";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!User.HasPermission(Permissions.FixedAssets.Delete)) return Forbid();
        await _service.DeleteAsync(id);
        TempData["Success"] = "تم حذف الأصل الثابت";
        return RedirectToAction(nameof(Index));
    }
}
