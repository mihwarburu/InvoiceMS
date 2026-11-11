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
    private readonly IFixedAssetService _service;

    public FixedAssetsController(IFixedAssetService service) => _service = service;

    public async Task<IActionResult> Index()
    {
        if (!User.HasPermission(Permissions.FixedAssets.View)) return Forbid();
        var assets = await _service.GetAllAsync();
        return View(assets);
    }

    public IActionResult Create()
    {
        if (!User.HasPermission(Permissions.FixedAssets.Add)) return Forbid();
        return View(new SaveFixedAssetDto { PurchaseDate = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SaveFixedAssetDto dto)
    {
        if (!User.HasPermission(Permissions.FixedAssets.Add)) return Forbid();
        if (!ModelState.IsValid) return View(dto);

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

        var schedule = await _service.GetScheduleAsync(id);
        ViewBag.Schedule = schedule;
        return View(asset);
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
