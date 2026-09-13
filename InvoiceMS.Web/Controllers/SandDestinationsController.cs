using InvoiceMS.Application.Constants;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class SandDestinationsController : Controller
{
    private readonly AppDbContext _db;

    public SandDestinationsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickCreate(string name)
    {
        if (!User.HasPermission(Permissions.Invoices.Add))
            return Json(new { success = false, error = "غير مصرح." });

        name = name?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(name))
            return Json(new { success = false, error = "الاسم مطلوب." });

        var existing = await _db.SandDestinations
            .FirstOrDefaultAsync(d => d.Name == name);
        if (existing != null)
            return Json(new { success = true, id = existing.Id, name = existing.Name });

        var dest = new SandDestination { Id = Guid.NewGuid(), Name = name };
        _db.SandDestinations.Add(dest);
        await _db.SaveChangesAsync();

        return Json(new { success = true, id = dest.Id, name = dest.Name });
    }
}
