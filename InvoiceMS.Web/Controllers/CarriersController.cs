using InvoiceMS.Application.DTOs.Carrier;
using InvoiceMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class CarriersController : Controller
{
    private readonly ICarrierService _carrierService;

    public CarriersController(ICarrierService carrierService)
    {
        _carrierService = carrierService;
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
        TempData["Success"] = "Carrier created successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var carrier = await _carrierService.GetByIdAsync(id);
        if (carrier == null) return NotFound();

        var dto = new EditCarrierDto
        {
            Id = carrier.Id,
            Name = carrier.Name,
            NationalId = carrier.NationalId,
            ContactInfo = carrier.ContactInfo
        };

        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditCarrierDto dto)
    {
        if (!ModelState.IsValid) return View(dto);
        await _carrierService.UpdateAsync(dto);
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
            TempData["Success"] = "Carrier deleted successfully.";
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            TempData["Error"] = "Cannot delete this carrier because it has linked invoices or vehicles.";
        }
        return RedirectToAction(nameof(Index));
    }
}
