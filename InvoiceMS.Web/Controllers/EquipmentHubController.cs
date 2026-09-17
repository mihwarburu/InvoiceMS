using InvoiceMS.Application.Constants;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class EquipmentHubController : Controller
{
    private readonly IEquipmentCompanyService _companies;
    private readonly IEquipmentService _equipments;
    private readonly IEquipmentCardService _cards;
    private readonly ILocationService _locations;

    public EquipmentHubController(
        IEquipmentCompanyService companies,
        IEquipmentService equipments,
        IEquipmentCardService cards,
        ILocationService locations)
    {
        _companies  = companies;
        _equipments = equipments;
        _cards      = cards;
        _locations  = locations;
    }

    public async Task<IActionResult> Index()
    {
        var canSeeAny = User.HasPermission(Permissions.EquipmentCompanies.View)
                     || User.HasPermission(Permissions.Equipments.View)
                     || User.HasPermission(Permissions.EquipmentCards.View)
                     || User.HasPermission(Permissions.Locations.View);
        if (!canSeeAny) return Forbid();

        ViewBag.CompanyCount   = User.HasPermission(Permissions.EquipmentCompanies.View) ? (await _companies.GetAllAsync()).Count  : 0;
        ViewBag.EquipmentCount = User.HasPermission(Permissions.Equipments.View)         ? (await _equipments.GetAllAsync()).Count : 0;
        ViewBag.CardCount      = User.HasPermission(Permissions.EquipmentCards.View)     ? (await _cards.GetAllAsync()).Count      : 0;
        ViewBag.LocationCount  = User.HasPermission(Permissions.Locations.View)          ? (await _locations.GetAllAsync()).Count  : 0;

        return View();
    }
}
