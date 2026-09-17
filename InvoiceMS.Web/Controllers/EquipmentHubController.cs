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
        if (!User.HasPermission(Permissions.EquipmentCompanies.View)) return Forbid();

        ViewBag.CompanyCount  = (await _companies.GetAllAsync()).Count;
        ViewBag.EquipmentCount = (await _equipments.GetAllAsync()).Count;
        ViewBag.CardCount     = (await _cards.GetAllAsync()).Count;
        ViewBag.LocationCount = (await _locations.GetAllAsync()).Count;

        return View();
    }
}
