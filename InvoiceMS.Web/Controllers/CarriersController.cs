using System.Security.Claims;
using InvoiceMS.Application.DTOs.Carrier;
using InvoiceMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class CarriersController : Controller
{
    private readonly ICarrierService _carrierService;
    private readonly IAuditService   _audit;

    public CarriersController(ICarrierService carrierService, IAuditService audit)
    {
        _carrierService = carrierService;
        _audit = audit;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var carriers = await _carrierService.GetAllAsync(search);
        ViewBag.Search = search;
        return View(carriers);
    }

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateCarrierDto dto)
    {
        if (!ModelState.IsValid) return View(dto);
        await _carrierService.CreateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Created", "Carrier", "", dto.Name);
        TempData["Success"] = "Carrier created successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var carrier = await _carrierService.GetByIdAsync(id);
        if (carrier == null) return NotFound();
        return View(new EditCarrierDto
        {
            Id = carrier.Id, Name = carrier.Name,
            NationalId = carrier.NationalId, ContactInfo = carrier.ContactInfo
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditCarrierDto dto)
    {
        if (!ModelState.IsValid) return View(dto);
        await _carrierService.UpdateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Updated", "Carrier", dto.Id.ToString(), dto.Name);
        TempData["Success"] = "Carrier updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid id)
    {
        await _carrierService.ToggleActiveAsync(id);
        TempData["Success"] = "Carrier status updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            await _carrierService.DeleteAsync(id);
            await _audit.LogAsync(
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
                User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
                "Deleted", "Carrier", id.ToString(), id.ToString());
            TempData["Success"] = "Carrier deleted successfully.";
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
            TempData["Error"] = isAr
                ? "لا يمكن حذف هذا الناقل لأنه مرتبط بفواتير أو مركبات."
                : "Cannot delete this carrier because it has linked invoices or vehicles.";
        }
        return RedirectToAction(nameof(Index));
    }
}
