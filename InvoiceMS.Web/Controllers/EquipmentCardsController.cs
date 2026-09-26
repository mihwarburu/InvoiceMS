using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.EquipmentCard;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class EquipmentCardsController : Controller
{
    private readonly IEquipmentCardService _service;
    private readonly IEquipmentService _equipments;
    private readonly ILocationService _locations;
    private readonly IAuditService _audit;

    public EquipmentCardsController(IEquipmentCardService service, IEquipmentService equipments, ILocationService locations, IAuditService audit)
    {
        _service   = service;
        _equipments = equipments;
        _locations  = locations;
        _audit      = audit;
    }

    public async Task<IActionResult> Index(Guid? equipmentId)
    {
        if (!User.HasPermission(Permissions.EquipmentCards.View)) return Forbid();
        var cards = await _service.GetAllAsync(equipmentId);
        await PopulateEquipmentsAsync(equipmentId);
        ViewBag.EquipmentId = equipmentId;
        return View(cards);
    }

    public async Task<IActionResult> Create(Guid? equipmentId)
    {
        if (!User.HasPermission(Permissions.EquipmentCards.Add)) return Forbid();

        // One card per equipment — redirect to existing card
        if (equipmentId.HasValue)
        {
            var existing = await _service.GetCardIdForEquipmentAsync(equipmentId.Value);
            if (existing.HasValue)
                return RedirectToAction(nameof(Details), new { id = existing.Value });
        }

        await PopulateEquipmentsAsync(equipmentId);
        await PopulateLocationsAsync();
        return View(new SaveEquipmentCardDto { EquipmentId = equipmentId ?? Guid.Empty });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SaveEquipmentCardDto dto)
    {
        if (!User.HasPermission(Permissions.EquipmentCards.Add)) return Forbid();

        // Enforce one card per equipment
        var existing = await _service.GetCardIdForEquipmentAsync(dto.EquipmentId);
        if (existing.HasValue)
            return RedirectToAction(nameof(Details), new { id = existing.Value });

        if (dto.Days.Count == 0)
            ModelState.AddModelError("", "At least one day entry is required.");
        if (!ModelState.IsValid)
        {
            await PopulateEquipmentsAsync(dto.EquipmentId);
            await PopulateLocationsAsync();
            return View(dto);
        }
        var id = await _service.CreateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Create", "EquipmentCard", id.ToString(), $"Card for equipment {dto.EquipmentId}");
        TempData["Success"] = "Equipment card created.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Details(Guid id)
    {
        if (!User.HasPermission(Permissions.EquipmentCards.View)) return Forbid();
        var card = await _service.GetByIdAsync(id);
        if (card == null) return NotFound();
        return View(card);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        if (!User.HasPermission(Permissions.EquipmentCards.Edit)) return Forbid();
        var card = await _service.GetByIdAsync(id);
        if (card == null) return NotFound();
        await PopulateEquipmentsAsync(card.EquipmentId);
        await PopulateLocationsAsync();
        return View(new SaveEquipmentCardDto
        {
            Id          = card.Id,
            EquipmentId = card.EquipmentId,
            Note        = card.Note,
            Days        = card.Days.Select(d => new SaveEquipmentCardDayDto
            {
                Date         = d.Date,
                WorkingHours = d.WorkingHours,
                LocationId   = d.LocationId,
            }).ToList(),
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(SaveEquipmentCardDto dto)
    {
        if (!User.HasPermission(Permissions.EquipmentCards.Edit)) return Forbid();
        if (dto.Days.Count == 0)
            ModelState.AddModelError("", "At least one day entry is required.");
        if (!ModelState.IsValid)
        {
            await PopulateEquipmentsAsync(dto.EquipmentId);
            await PopulateLocationsAsync();
            return View(dto);
        }
        await _service.UpdateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Update", "EquipmentCard", dto.Id.ToString(), $"Card {dto.Id}");
        TempData["Success"] = "Equipment card updated.";
        return RedirectToAction(nameof(Details), new { id = dto.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!User.HasPermission(Permissions.EquipmentCards.Delete)) return Forbid();
        await _service.DeleteAsync(id);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Delete", "EquipmentCard", id.ToString(), id.ToString());
        TempData["Success"] = "Equipment card deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateEquipmentsAsync(Guid? selected = null)
    {
        var list = await _equipments.GetAllAsync();
        ViewBag.Equipments = new SelectList(list, "Id", "Name", selected);
        ViewBag.EquipmentData = list;
    }

    private async Task PopulateLocationsAsync()
    {
        var list = await _locations.GetAllAsync();
        ViewBag.Locations = new SelectList(list, "Id", "Name");
        ViewBag.LocationData = list;
    }
}
