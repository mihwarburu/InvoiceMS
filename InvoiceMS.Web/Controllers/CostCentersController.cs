using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.CostCenter;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class CostCentersController : Controller
{
    private readonly ICostCenterService _service;
    private readonly IAuditService      _audit;

    public CostCentersController(ICostCenterService service, IAuditService audit)
    {
        _service = service;
        _audit   = audit;
    }

    public async Task<IActionResult> Index()
    {
        if (!User.HasPermission(Permissions.CostCenters.View)) return Forbid();
        return View(await _service.GetAllAsync());
    }

    public IActionResult Create()
    {
        if (!User.HasPermission(Permissions.CostCenters.Add)) return Forbid();
        return View(new SaveCostCenterDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SaveCostCenterDto dto)
    {
        if (!User.HasPermission(Permissions.CostCenters.Add)) return Forbid();
        if (!ModelState.IsValid) return View(dto);
        var id = await _service.CreateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Create", "CostCenter", id.ToString(), dto.Code);
        TempData["Success"] = "Cost center added.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        if (!User.HasPermission(Permissions.CostCenters.Edit)) return Forbid();
        var cc = await _service.GetByIdAsync(id);
        if (cc == null) return NotFound();
        return View(new SaveCostCenterDto
        {
            Id       = cc.Id,
            Code     = cc.Code,
            NameAr   = cc.NameAr,
            NameEn   = cc.NameEn,
            IsActive = cc.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(SaveCostCenterDto dto)
    {
        if (!User.HasPermission(Permissions.CostCenters.Edit)) return Forbid();
        if (!ModelState.IsValid) return View(dto);
        await _service.UpdateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Update", "CostCenter", dto.Id.ToString(), dto.Code);
        TempData["Success"] = "Cost center updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!User.HasPermission(Permissions.CostCenters.Delete)) return Forbid();
        await _service.DeleteAsync(id);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Delete", "CostCenter", id.ToString(), id.ToString());
        TempData["Success"] = "Cost center deleted.";
        return RedirectToAction(nameof(Index));
    }
}
