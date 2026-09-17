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

    public async Task<IActionResult> Index(string? search, string? sort, int page = 1)
    {
        if (!User.HasPermission(Permissions.Vehicles.View)) return Forbid();
        var all = await _vehicleService.GetAllAsync(search, sort);
        const int pageSize = 20;
        var totalCount = all.Count;
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = Math.Max(1, Math.Min(page, Math.Max(1, totalPages)));
        var vehicles = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        ViewBag.Search     = search;
        ViewBag.Sort       = sort;
        ViewBag.Page       = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = totalCount;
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
    public async Task<IActionResult> GetCarriers()
    {
        if (!User.HasPermission(Permissions.Vehicles.View) &&
            !User.HasPermission(Permissions.LoadingOrders.Add) &&
            !User.HasPermission(Permissions.LoadingOrders.Edit))
            return Forbid();

        var carriers = await _carrierService.GetAllAsync();
        return Json(carriers.Select(c => new { id = c.Id, name = c.Name }));
    }

    [HttpGet]
    public async Task<IActionResult> SearchPlate(string term)
    {
        if (!User.HasPermission(Permissions.Vehicles.View) &&
            !User.HasPermission(Permissions.Invoices.View) &&
            !User.HasPermission(Permissions.Invoices.Edit) &&
            !User.HasPermission(Permissions.LoadingOrders.Add) &&
            !User.HasPermission(Permissions.LoadingOrders.Edit))
            return Forbid();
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
    public async Task<IActionResult> CheckPlate(string plate, Guid? carrierId = null, Guid? excludeId = null)
    {
        if (string.IsNullOrWhiteSpace(plate)) return Json(new { exists = false });

        // Without a carrier selected there is nothing to check — same plate is allowed for different carriers
        if (!carrierId.HasValue || carrierId.Value == Guid.Empty)
            return Json(new { exists = false });

        var existing = await _vehicleService.GetByPlateAndCarrierAsync(plate.Trim(), carrierId.Value);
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

    // Quick-create carrier + vehicle from invoice form (returns JSON).
    // Pass carrierId to use an existing carrier, or carrierName to create a new one.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickCreate(string plateNumber, Guid? carrierId, string? carrierName)
    {
        if (string.IsNullOrWhiteSpace(plateNumber))
            return Json(new { success = false, error = "رقم اللوحة مطلوب." });

        // Check if exact plate+carrier combo already exists
        Guid? preCheckCarrierId = carrierId.HasValue && carrierId.Value != Guid.Empty ? carrierId : null;
        if (preCheckCarrierId.HasValue)
        {
            var existing = await _vehicleService.GetByPlateAndCarrierAsync(plateNumber.Trim(), preCheckCarrierId.Value);
            if (existing != null)
                return Json(new
                {
                    success = true,
                    vehicleId = existing.Id,
                    carrierId = existing.CarrierId,
                    carrierName = existing.CarrierName,
                    plateNumber = existing.PlateNumber
                });
        }

        Guid resolvedCarrierId;
        string resolvedCarrierName;

        if (carrierId.HasValue && carrierId.Value != Guid.Empty)
        {
            var carrier = await _carrierService.GetByIdAsync(carrierId.Value);
            if (carrier == null)
                return Json(new { success = false, error = "الناقل المحدد غير موجود." });
            resolvedCarrierId   = carrierId.Value;
            resolvedCarrierName = carrier.Name;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(carrierName))
                return Json(new { success = false, error = "يرجى اختيار ناقل أو إدخال اسم ناقل جديد." });
            resolvedCarrierId = await _carrierService.CreateAsync(new InvoiceMS.Application.DTOs.Carrier.CreateCarrierDto
            {
                Name = carrierName.Trim()
            });
            resolvedCarrierName = carrierName.Trim();
        }

        await _vehicleService.CreateAsync(new CreateVehicleDto
        {
            PlateNumber = plateNumber.Trim(),
            CarrierId   = resolvedCarrierId,
            Notes       = string.Empty
        });
        var vehicle = await _vehicleService.GetByPlateAndCarrierAsync(plateNumber.Trim(), resolvedCarrierId);

        return Json(new
        {
            success     = true,
            vehicleId   = vehicle!.Id,
            carrierId   = resolvedCarrierId,
            carrierName = resolvedCarrierName,
            plateNumber = plateNumber.Trim()
        });
    }

    private async Task PopulateCarriersAsync()
    {
        ViewBag.Carriers = new SelectList(
            await _carrierService.GetAllAsync(), "Id", "Name");
    }
}
// This line intentionally left blank
