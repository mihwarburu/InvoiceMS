using System.Security.Claims;
using ClosedXML.Excel;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.EquipmentCard;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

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

    public async Task<IActionResult> Index(Guid? equipmentId, int page = 1)
    {
        if (!User.HasPermission(Permissions.EquipmentCards.View)) return Forbid();
        var all = await _service.GetAllAsync(equipmentId);
        await PopulateEquipmentsAsync(equipmentId);
        ViewBag.EquipmentId = equipmentId;

        const int PageSize = 25;
        int totalCount = all.Count;
        int pageCount  = (int)Math.Ceiling(totalCount / (double)PageSize);
        page = Math.Clamp(page, 1, Math.Max(1, pageCount));
        ViewBag.Page       = page;
        ViewBag.PageCount  = pageCount;
        ViewBag.TotalCount = totalCount;

        return View(all.Skip((page - 1) * PageSize).Take(PageSize).ToList());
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
    public async Task<IActionResult> DeleteDay(Guid dayId, Guid cardId)
    {
        if (!User.HasPermission(Permissions.EquipmentCards.Delete)) return Forbid();
        await _service.DeleteDayAsync(dayId);
        TempData["Success"] = "Day removed.";
        return RedirectToAction(nameof(Details), new { id = cardId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDayHours(Guid dayId, Guid cardId, decimal workingHours)
    {
        if (!User.HasPermission(Permissions.EquipmentCards.Edit)) return Forbid();
        if (workingHours <= 0 || workingHours > 24) return BadRequest();
        await _service.UpdateDayHoursAsync(dayId, workingHours);
        return RedirectToAction(nameof(Details), new { id = cardId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDayHourPrice(Guid dayId, Guid cardId, decimal hourPrice)
    {
        if (!User.HasPermission(Permissions.EquipmentCards.Edit)) return Forbid();
        if (hourPrice <= 0) return BadRequest();
        await _service.UpdateDayHourPriceAsync(dayId, hourPrice);
        return RedirectToAction(nameof(Details), new { id = cardId });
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

    public async Task<IActionResult> ExportExcel(Guid id)
    {
        if (!User.HasPermission(Permissions.EquipmentCards.View)) return Forbid();
        var card = await _service.GetByIdAsync(id);
        if (card == null) return NotFound();

        var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        string L(string en, string ar) => isAr ? ar : en;

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(L("Equipment Card", "بطاقة معدة"));
        if (isAr) ws.RightToLeft = true;

        // Header block
        ws.Cell(1, 1).Value = $"{L("Card", "بطاقة")} #{card.CardNumber}";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(2, 1).Value = L("Equipment", "المعدة");      ws.Cell(2, 2).Value = card.EquipmentName;
        ws.Cell(3, 1).Value = L("Driver", "السائق");         ws.Cell(3, 2).Value = card.DriverName;
        ws.Cell(4, 1).Value = L("Plate", "اللوحة");          ws.Cell(4, 2).Value = card.PlateNumber;
        ws.Cell(5, 1).Value = L("Company", "الشركة");        ws.Cell(5, 2).Value = card.CompanyName;
        ws.Cell(6, 1).Value = L("Hour Price", "سعر الساعة"); ws.Cell(6, 2).Value = card.HourPrice;
        ws.Range(1, 1, 6, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#eff6ff");

        // Days table
        int r = 8;
        string[] headers = isAr
            ? new[] { "#", "التاريخ", "اليوم", "الموقع", "ساعات العمل" }
            : new[] { "#", "Date", "Day", "Location", "Working Hours" };
        for (int c = 0; c < headers.Length; c++) ws.Cell(r, c + 1).Value = headers[c];
        ws.Row(r).Style.Font.Bold = true;
        ws.Row(r).Style.Fill.BackgroundColor = XLColor.FromHtml("#1d4ed8");
        ws.Row(r).Style.Font.FontColor = XLColor.White;
        r++;

        int n = 1;
        foreach (var day in card.Days.OrderBy(d => d.Date))
        {
            ws.Cell(r, 1).Value = n++;
            ws.Cell(r, 2).Value = day.Date.ToString("yyyy-MM-dd");
            ws.Cell(r, 3).Value = day.DayName;
            ws.Cell(r, 4).Value = day.LocationName;
            ws.Cell(r, 5).Value = day.WorkingHours;
            r++;
        }

        // Totals row
        ws.Cell(r, 1).Value = L("Total", "الإجمالي");
        ws.Cell(r, 5).Value = card.Days.Sum(d => d.WorkingHours);
        ws.Row(r).Style.Font.Bold = true;
        ws.Row(r).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");

        // Summary below
        r += 2;
        ws.Cell(r, 1).Value = L("Total Hours", "إجمالي الساعات");  ws.Cell(r, 2).Value = card.TotalHours;
        ws.Cell(r, 1).Style.Font.Bold = true;
        r++;
        ws.Cell(r, 1).Value = L("Net Amount", "المبلغ الصافي");    ws.Cell(r, 2).Value = card.NetAmount;
        ws.Cell(r, 1).Style.Font.Bold = true;
        r++;
        ws.Cell(r, 1).Value = L("Tax (15%)", "الضريبة (15%)");     ws.Cell(r, 2).Value = card.TaxAmount;
        ws.Cell(r, 1).Style.Font.Bold = true;
        r++;
        ws.Cell(r, 1).Value = L("Total Due", "الإجمالي المستحق");  ws.Cell(r, 2).Value = card.TotalDue;
        ws.Cell(r, 1).Style.Font.Bold = true;
        ws.Cell(r, 2).Style.Font.Bold = true;
        ws.Cell(r, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#dbeafe");

        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"EquipmentCard_{card.CardNumber}_{DateTime.Today:yyyy-MM-dd}.xlsx");
    }

    public async Task<IActionResult> ExportPdf(Guid id)
    {
        if (!User.HasPermission(Permissions.EquipmentCards.View)) return Forbid();
        var card = await _service.GetByIdAsync(id);
        if (card == null) return NotFound();

        var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        string L(string en, string ar) => isAr ? ar : en;
        var days = card.Days.OrderBy(d => d.Date).ToList();

        var pdf = Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(24);
            page.DefaultTextStyle(s => s.FontFamily("Amiri").FontSize(9));

            page.Header().Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.RelativeItem()
                       .Text($"{L("Equipment Card", "بطاقة معدة")} — {card.CardNumber}")
                       .FontSize(16).Bold();
                    row.ConstantItem(120).AlignRight()
                       .Text(DateTime.Today.ToString("yyyy-MM-dd"))
                       .FontSize(9).FontColor(Colors.Grey.Medium);
                });
                col.Item().PaddingTop(4)
                   .Text($"{card.EquipmentName}  |  {card.DriverName}  |  {card.PlateNumber}  |  {card.CompanyName}")
                   .FontSize(8).FontColor(Colors.Grey.Darken1);
                col.Item().PaddingTop(2).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
            });

            page.Content().PaddingTop(8).Column(col =>
            {
                // Days table
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(24);   // #
                        c.ConstantColumn(80);   // Date
                        c.ConstantColumn(60);   // Day
                        c.RelativeColumn();     // Location
                        c.ConstantColumn(70);   // Hours
                    });

                    // Table header
                    string[] hdrs = isAr
                        ? new[] { "#", "التاريخ", "اليوم", "الموقع", "الساعات" }
                        : new[] { "#", "Date", "Day", "Location", "Hours" };
                    table.Header(h =>
                    {
                        foreach (var hdr in hdrs)
                            h.Cell().Background(Colors.Blue.Darken3).Padding(4)
                             .Text(hdr).FontColor(Colors.White).Bold().FontSize(8);
                    });

                    int n = 1;
                    foreach (var day in days)
                    {
                        string bg = n % 2 == 0 ? "#f8fafc" : Colors.White;
                        table.Cell().Background(bg).Padding(4).Text(n.ToString()).FontSize(8);
                        table.Cell().Background(bg).Padding(4).Text(day.Date.ToString("yyyy-MM-dd")).FontSize(8);
                        table.Cell().Background(bg).Padding(4).Text(day.DayName).FontSize(8);
                        table.Cell().Background(bg).Padding(4).Text(day.LocationName).FontSize(8);
                        table.Cell().Background(bg).Padding(4).AlignRight()
                             .Text(day.WorkingHours.ToString("N2")).FontSize(8).Bold();
                        n++;
                    }

                    // Total hours row
                    table.Cell().ColumnSpan(4).Background("#fef9c3").Padding(4)
                         .Text(L("Total", "الإجمالي")).Bold().FontSize(8);
                    table.Cell().Background("#fef9c3").Padding(4).AlignRight()
                         .Text(days.Sum(d => d.WorkingHours).ToString("N2")).Bold().FontSize(8);
                });

                // Financial summary
                col.Item().PaddingTop(16).Border(1).BorderColor(Colors.Blue.Lighten3)
                   .Background("#eff6ff").Padding(12).Column(summary =>
                {
                    void Row(string label, decimal value, bool highlight = false)
                    {
                        summary.Item().Row(row =>
                        {
                            var labelText = row.RelativeItem().Text(label).FontSize(9);
                            if (highlight) labelText.Bold().FontColor(Colors.Blue.Darken2);
                            else labelText.FontColor(Colors.Grey.Darken2);
                            var valText = row.ConstantItem(100).AlignRight()
                               .Text(value.ToString("N2")).FontSize(9);
                            if (highlight) valText.Bold().FontColor(Colors.Blue.Darken2);
                        });
                    }

                    Row(L("Hour Price", "سعر الساعة"), card.HourPrice);
                    Row(L("Total Hours", "إجمالي الساعات"), card.TotalHours);
                    Row(L("Net Amount", "المبلغ الصافي"), card.NetAmount);
                    Row(L("Tax (15%)", "الضريبة (15%)"), card.TaxAmount);
                    summary.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Blue.Lighten3);
                    Row(L("Total Due", "الإجمالي المستحق"), card.TotalDue, highlight: true);
                });
            });

            page.Footer().AlignCenter()
                .Text(t =>
                {
                    t.Span(L("Page ", "صفحة ")).FontSize(8).FontColor(Colors.Grey.Medium);
                    t.CurrentPageNumber().FontSize(8).FontColor(Colors.Grey.Medium);
                    t.Span(" / ").FontSize(8).FontColor(Colors.Grey.Medium);
                    t.TotalPages().FontSize(8).FontColor(Colors.Grey.Medium);
                });
        }));

        var bytes = pdf.GeneratePdf();
        return File(bytes, "application/pdf",
            $"EquipmentCard_{card.CardNumber}_{DateTime.Today:yyyy-MM-dd}.pdf");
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
