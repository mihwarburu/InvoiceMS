using InvoiceMS.Application.Interfaces;
using InvoiceMS.Application.DTOs.Matching;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class MatchingController : Controller
{
    private readonly IMatchingService _matchingService;

    public MatchingController(IMatchingService matchingService)
    {
        _matchingService = matchingService;
    }

    // GET: /Matching/Match/id
    public async Task<IActionResult> Match(Guid id)
    {
        var dto = await _matchingService.GetForMatchingAsync(id);
        if (dto == null) return NotFound();
        return View(dto);
    }

    // POST: /Matching/Match/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Match(Guid id, MatchInvoiceDto dto)
    {
        // Always use the route id — never trust the hidden field
        dto.InvoiceId = id;

        if (!ModelState.IsValid)
        {
            var fresh = await _matchingService.GetForMatchingAsync(id);
            if (fresh != null)
            {
                dto.InvoiceImagePath = fresh.InvoiceImagePath;
                dto.VendorName = fresh.VendorName;
                dto.CarrierName = fresh.CarrierName;
                dto.CustomerName = fresh.CustomerName;
            }
            return View(dto);
        }

        await _matchingService.MatchAsync(dto);
        TempData["Success"] = "Invoice matched successfully.";
        return RedirectToAction("Details", "Invoices", new { id = dto.InvoiceId });
    }
}
