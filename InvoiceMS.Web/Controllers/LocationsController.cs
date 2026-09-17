using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.Location;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class LocationsController : Controller
{
    private readonly ILocationService _service;
    private readonly IAuditService _audit;

    public LocationsController(ILocationService service, IAuditService audit)
    {
        _service = service;
        _audit   = audit;
    }

    public async Task<IActionResult> Index()
    {
        if (!User.HasPermission(Permissions.Locations.View)) return Forbid();
        return View(await _service.GetAllAsync());
    }

    public IActionResult Create()
    {
        if (!User.HasPermission(Permissions.Locations.Add)) return Forbid();
        return View(new SaveLocationDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SaveLocationDto dto)
    {
        if (!User.HasPermission(Permissions.Locations.Add)) return Forbid();
        if (!ModelState.IsValid) return View(dto);
        var id = await _service.CreateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Create", "Location", id.ToString(), dto.Name);
        TempData["Success"] = "Location added.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        if (!User.HasPermission(Permissions.Locations.Edit)) return Forbid();
        var loc = await _service.GetByIdAsync(id);
        if (loc == null) return NotFound();
        return View(new SaveLocationDto { Id = loc.Id, Name = loc.Name });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(SaveLocationDto dto)
    {
        if (!User.HasPermission(Permissions.Locations.Edit)) return Forbid();
        if (!ModelState.IsValid) return View(dto);
        await _service.UpdateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Update", "Location", dto.Id.ToString(), dto.Name);
        TempData["Success"] = "Location updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!User.HasPermission(Permissions.Locations.Delete)) return Forbid();
        await _service.DeleteAsync(id);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Delete", "Location", id.ToString(), id.ToString());
        TempData["Success"] = "Location deleted.";
        return RedirectToAction(nameof(Index));
    }
}
