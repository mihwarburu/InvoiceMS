using InvoiceMS.Application.DTOs.Bank;
using InvoiceMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class BanksController : Controller
{
    private readonly IBankService       _banks;
    private readonly IAccountingService _accounting;

    public BanksController(IBankService banks, IAccountingService accounting)
    {
        _banks      = banks;
        _accounting = accounting;
    }

    public async Task<IActionResult> Index()
    {
        Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
        var list     = await _banks.GetAllAsync();
        var accounts = await _accounting.GetFlatAccountsAsync();
        ViewBag.LeafAccounts = accounts.Where(a => a.IsLeaf).OrderBy(a => a.Code).ToList();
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
