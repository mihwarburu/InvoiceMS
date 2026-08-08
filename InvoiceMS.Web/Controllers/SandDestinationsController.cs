using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Web.Controllers;

[Authorize(Roles = "Admin")]
public class SandDestinationsController : Controller
{
    private readonly AppDbContext _db;

    public SandDestinationsController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var destinations = await _db.SandDestinations
            .OrderBy(d => d.Name)
            .ToListAsync();
        return View(destinations);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Destination name is required.";
            return RedirectToAction(nameof(Index));
        }

        var exists = await _db.SandDestinations
            .AnyAsync(d => d.Name == name.Trim());

        if (exists)
        {
            TempData["Error"] = $"Destination '{name.Trim()}' already exists.";
            return RedirectToAction(nameof(Index));
        }

        _db.SandDestinations.Add(new SandDestination
        {
            Id   = Guid.NewGuid(),
            Name = name.Trim()
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Destination '{name.Trim()}' created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var dest = await _db.SandDestinations.FindAsync(id);
        if (dest != null)
        {
            _db.SandDestinations.Remove(dest);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Destination '{dest.Name}' deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    // API endpoint used by invoice form for inline creation
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickCreate([FromForm] string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Json(new { success = false, error = "Name is required." });

        var trimmed = name.Trim();
        var existing = await _db.SandDestinations
            .FirstOrDefaultAsync(d => d.Name == trimmed);

        if (existing != null)
            return Json(new { success = true, id = existing.Id, name = existing.Name });

        var dest = new SandDestination { Id = Guid.NewGuid(), Name = trimmed };
        _db.SandDestinations.Add(dest);
        await _db.SaveChangesAsync();

        return Json(new { success = true, id = dest.Id, name = dest.Name });
    }
}
