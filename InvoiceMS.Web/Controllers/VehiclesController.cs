using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.Vehicle;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class VehiclesController : Controller
{
    private readonly IVehicleService _vehicleService;
    private readonly ICarrierService _carrierService;
    private readonly IAuditService   _audit;

    public VehiclesController(IVehicleService vehicleService, ICarrierService carrierService, IAuditService audit)
    {
        _vehicleService = vehicleService;
        _carrierService = carrierService;
        _audit = audit;
    }

    public async Task<IActionResult> Index(string? search, string? sort)
    {
        if (!User.HasPermission(Permissions.Vehicles.View)) return Forbid();
        var vehicles = await _vehicleService.GetAllAsync(search, sort);
        ViewBag.Search = search;
        ViewBag.Sort = sort;
        return View(vehicles);
    }

    public async Task<IActionResult> Create()
    {
        if (!User.HasPermission(Permissions.Vehicles.Add)) return Forbid();
        await PopulateCarriersAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateVehicleDto dto)
    {
        if (!User.HasPermission(Permissions.Vehicles.Add)) return Forbid();
        if (!ModelState.IsValid)
        {
            await PopulateCarriersAsync();
            return View(dto);
        }

        await _vehicleService.CreateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Created", "Vehicle", "", dto.PlateNumber);
        TempData["Success"] = "Vehicle added successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        if (!User.HasPermission(Permissions.Vehicles.Edit)) return Forbid();
        var vehicle = await _vehicleService.GetByIdAsync(id);
        if (vehicle == null) return NotFound();

        var dto = new EditVehicleDto
        {
            Id = vehicle.Id,
            PlateNumber = vehicle.PlateNumber,
            Notes = vehicle.Notes,
            CarrierId = vehicle.CarrierId
        };

        await PopulateCarriersAsync();
        return View(dto);
    }
    [HttpGet]
    public async Task<IActionResult> SearchPlate(string term)
    {
        if (!User.HasPermission(Permissions.Vehicles.View)) return Forbid();
        var vehicles = await _vehicleService.GetAllAsync(term);
        return Json(vehicles.Select(v => new
        {
            id = v.Id,
            plateNumber = v.PlateNumber,
            carrierId = v.CarrierId,
            carrierName = v.CarrierName
        }));
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditVehicleDto dto)
    {
        if (!User.HasPermission(Permissions.Vehicles.Edit)) return Forbid();
        if (!ModelState.IsValid)
        {
            await PopulateCarriersAsync();
            return View(dto);
        }

        await _vehicleService.UpdateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Updated", "Vehicle", dto.Id.ToString(), dto.PlateNumber);
        TempData["Success"] = "Vehicle updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid id)
    {
        if (!User.HasPermission(Permissions.Vehicles.Edit)) return Forbid();
        await _vehicleService.ToggleActiveAsync(id);
        TempData["Success"] = "Vehicle status updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!User.HasPermission(Permissions.Vehicles.Delete)) return Forbid();
        try
        {
            await _vehicleService.DeleteAsync(id);
            await _audit.LogAsync(
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
                User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
                "Deleted", "Vehicle", id.ToString(), id.ToString());
            TempData["Success"] = "Vehicle deleted successfully.";
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
            TempData["Error"] = isAr
                ? "لا يمكن حذف هذه المركبة لأنها مرتبطة بفواتير."
                : "Cannot delete this vehicle because it has linked invoices.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> CheckPlate(string plate, Guid? excludeId = null)
    {
        if (string.IsNullOrWhiteSpace(plate)) return Json(new { exists = false });
        var existing = await _vehicleService.GetByPlateAsync(plate.Trim());
        var exists = existing != null && (!excludeId.HasValue || existing.Id != excludeId.Value);
        return Json(new { exists });
    }

    // API endpoint for invoice form — returns carrier info for a plate
    [HttpGet]
    public async Task<IActionResult> GetByPlate(string plate)
    {
        if (!User.HasPermission(Permissions.Vehicles.View)) return Forbid();
        var vehicle = await _vehicleService.GetByPlateAsync(plate);
        if (vehicle == null)
            return Json(new { found = false });

        return Json(new
        {
            found = true,
            vehicleId = vehicle.Id,
            carrierId = vehicle.CarrierId,
            carrierName = vehicle.CarrierName,
            plateNumber = vehicle.PlateNumber
        });
    }

    // API endpoint — returns vehicles for a carrier
    [HttpGet]
    public async Task<IActionResult> GetByCarrier(Guid carrierId)
    {
        if (!User.HasPermission(Permissions.Vehicles.View)) return Forbid();
        var vehicles = await _vehicleService.GetByCarrierAsync(carrierId);
        return Json(vehicles.Select(v => new
        {
            id = v.Id,
            plateNumber = v.PlateNumber,
            carrierName = v.CarrierName
        }));
    }

    private async Task PopulateCarriersAsync()
    {
        ViewBag.Carriers = new SelectList(
            await _carrierService.GetAllAsync(), "Id", "Name");
    }
}
// This line intentionally left blank
