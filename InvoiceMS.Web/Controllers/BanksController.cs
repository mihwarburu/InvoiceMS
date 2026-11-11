using InvoiceMS.Application.DTOs.Bank;
using InvoiceMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class BanksController : Controller
{
    private readonly IBankService _banks;
    public BanksController(IBankService banks) => _banks = banks;

    public async Task<IActionResult> Index()
    {
        Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
        var list = await _banks.GetAllAsync();
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save([FromBody] SaveBankDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.NameAr))
            return BadRequest("الاسم بالعربي مطلوب");
        var id = await _banks.SaveAsync(dto);
        return Ok(new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _banks.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }
}
