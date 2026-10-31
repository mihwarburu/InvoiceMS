using System.Security.Claims;
using ClosedXML.Excel;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.EquipmentCompany;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class EquipmentCompaniesController : Controller
{
    private readonly IEquipmentCompanyService _service;
    private readonly IEquipmentService _equipments;
    private readonly IEquipmentCardService _cards;
    private readonly IEquipmentCompanyPaymentService _payments;
    private readonly IAuditService _audit;

    public EquipmentCompaniesController(IEquipmentCompanyService service, IEquipmentService equipments, IEquipmentCardService cards, IEquipmentCompanyPaymentService payments, IAuditService audit)
    {
        _service    = service;
        _equipments = equipments;
        _cards      = cards;
        _payments   = payments;
        _audit      = audit;
    }

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.View)) return Forbid();
        var all = await _service.GetAllAsync(search);
        ViewBag.Search = search;

        const int PageSize = 25;
        int totalCount = all.Count;
        int pageCount  = (int)Math.Ceiling(totalCount / (double)PageSize);
        page = Math.Clamp(page, 1, Math.Max(1, pageCount));
        ViewBag.Page       = page;
        ViewBag.PageCount  = pageCount;
        ViewBag.TotalCount = totalCount;

        return View(all.Skip((page - 1) * PageSize).Take(PageSize).ToList());
    }

    public IActionResult Create()
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.Add)) return Forbid();
        return View(new CreateEquipmentCompanyDto { ContractStartDate = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateEquipmentCompanyDto dto)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.Add)) return Forbid();
        if (!ModelState.IsValid) return View(dto);
        var id = await _service.CreateAsync(dto);
        await _audit.LogAsync(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Create", "EquipmentCompany", id.ToString(), dto.Name);
        TempData["Success"] = "Company created successfully.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Details(Guid id)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.View)) return Forbid();
        var company = await _service.GetByIdAsync(id);
        if (company == null) return NotFound();
        ViewBag.Equipments        = await _equipments.GetAllAsync(companyId: id);
        var (netAmount, totalDue) = await _cards.GetTotalsByCompanyAsync(id);
        ViewBag.BalanceBeforeTax  = netAmount;
        ViewBag.BalanceAfterTax   = totalDue;
        ViewBag.TotalPaid         = await _payments.SumAmountAsync(id);
        ViewBag.HoursByEquipment  = await _cards.GetTotalHoursByCompanyAsync(id);
        ViewBag.Locations         = await _cards.GetCompanyLocationsAsync(id);
        return View(company);
    }

    [HttpGet]
    public async Task<IActionResult> GetFilteredStats(Guid id, string? from, string? to, Guid? locationId)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.View)) return Forbid();
        // Parse with invariant culture so Arabic locale doesn't break date binding
        DateTime? fromDate = DateTime.TryParse(from, System.Globalization.CultureInfo.InvariantCulture,
                                System.Globalization.DateTimeStyles.None, out var fd) ? fd : null;
        DateTime? toDate   = DateTime.TryParse(to, System.Globalization.CultureInfo.InvariantCulture,
                                System.Globalization.DateTimeStyles.None, out var td) ? td : null;
        var (hours, beforeTax, afterTax) = await _cards.GetFilteredStatsAsync(id, fromDate, toDate, locationId);
        return Json(new { totalHours = hours, beforeTax, afterTax });
    }

    [HttpGet]
    public async Task<IActionResult> GetRate(Guid id)
    {
        var company = await _service.GetByIdAsync(id);
        if (company == null) return NotFound();
        return Json(new { hourlyRate = company.HourlyRate });
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.Edit)) return Forbid();
        var company = await _service.GetByIdAsync(id);
        if (company == null) return NotFound();
        return View(new EditEquipmentCompanyDto
        {
            Id                   = company.Id,
            Name                 = company.Name,
            TradeName            = company.TradeName,
            TaxId                = company.TaxId,
            MonthlyContractValue = company.MonthlyContractValue,
            MonthlyHours         = company.MonthlyHours,
            ContractStartDate    = company.ContractStartDate,
            PreviousBalance      = company.PreviousBalance,
            IsActive             = company.IsActive,
            Notes                = company.Notes,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditEquipmentCompanyDto dto)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.Edit)) return Forbid();
        if (!ModelState.IsValid) return View(dto);
        await _service.UpdateAsync(dto);
        await _audit.LogAsync(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Update", "EquipmentCompany", dto.Id.ToString(), dto.Name);
        TempData["Success"] = "Company updated successfully.";
        return RedirectToAction(nameof(Details), new { id = dto.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid id)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.Edit)) return Forbid();
        await _service.ToggleActiveAsync(id);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetTaxMode(Guid id, bool useAfterTax)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.Edit)) return Forbid();
        await _service.SetTaxModeAsync(id, useAfterTax);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.Delete)) return Forbid();
        try
        {
            var company = await _service.GetByIdAsync(id);
            var name = company?.Name ?? id.ToString();
            await _service.DeleteAsync(id);
            await _audit.LogAsync(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
                "Delete", "EquipmentCompany", id.ToString(), name);
            TempData["Success"] = "Company deleted successfully.";
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            TempData["Error"] = "Cannot delete this company because it has linked records.";
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> ExportExcel(Guid id)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.View)) return Forbid();
        var company = await _service.GetByIdAsync(id);
        if (company == null) return NotFound();
        var cards   = await _cards.GetAllWithDaysForCompanyAsync(id);

        var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        string L(string en, string ar) => isAr ? ar : en;

        using var wb = new XLWorkbook();

        // ── Sheet 1: Equipment Summary ────────────────────────────────
        var ws1 = wb.Worksheets.Add(L("Equipment Summary", "ملخص المعدات"));
        if (isAr) ws1.RightToLeft = true;

        // Company header block
        ws1.Cell(1, 1).Value = company.Name;
        ws1.Cell(1, 1).Style.Font.Bold = true;
        ws1.Cell(1, 1).Style.Font.FontSize = 14;
        ws1.Cell(2, 1).Value = L("Hourly Rate", "سعر الساعة");        ws1.Cell(2, 2).Value = company.HourlyRate;
        ws1.Cell(3, 1).Value = L("Monthly Hours", "الساعات الشهرية"); ws1.Cell(3, 2).Value = company.MonthlyHours;
        ws1.Cell(4, 1).Value = L("Previous Balance", "الرصيد السابق"); ws1.Cell(4, 2).Value = company.PreviousBalance;
        ws1.Range(1, 1, 4, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#eff6ff");

        // Equipment table header
        int r = 6;
        ws1.Cell(r, 1).Value = L("Equipment", "المعدة");
        ws1.Cell(r, 2).Value = L("Driver", "السائق");
        ws1.Cell(r, 3).Value = L("Plate", "اللوحة");
        ws1.Cell(r, 4).Value = L("Card #", "رقم الكرت");
        ws1.Cell(r, 5).Value = L("Hour Price", "سعر الساعة");
        ws1.Cell(r, 6).Value = L("Total Hours", "إجمالي الساعات");
        ws1.Cell(r, 7).Value = L("Net Amount", "المبلغ الصافي");
        ws1.Cell(r, 8).Value = L("Tax (15%)", "الضريبة");
        ws1.Cell(r, 9).Value = L("Total Due", "الإجمالي المستحق");
        ws1.Row(r).Style.Font.Bold = true;
        ws1.Row(r).Style.Fill.BackgroundColor = XLColor.FromHtml("#1d4ed8");
        ws1.Row(r).Style.Font.FontColor = XLColor.White;
        r++;

        foreach (var card in cards)
        {
            ws1.Cell(r, 1).Value = card.EquipmentName;
            ws1.Cell(r, 2).Value = card.DriverName;
            ws1.Cell(r, 3).Value = card.PlateNumber;
            ws1.Cell(r, 4).Value = card.CardNumber;
            ws1.Cell(r, 5).Value = card.HourPrice;
            ws1.Cell(r, 6).Value = card.TotalHours;
            ws1.Cell(r, 7).Value = card.NetAmount;
            ws1.Cell(r, 8).Value = card.TaxAmount;
            ws1.Cell(r, 9).Value = card.TotalDue;
            r++;
        }

        // Totals row
        ws1.Cell(r, 1).Value = L("Total", "الإجمالي");
        ws1.Cell(r, 6).Value = cards.Sum(c => c.TotalHours);
        ws1.Cell(r, 7).Value = cards.Sum(c => c.NetAmount);
        ws1.Cell(r, 8).Value = cards.Sum(c => c.TaxAmount);
        ws1.Cell(r, 9).Value = cards.Sum(c => c.TotalDue);
        ws1.Row(r).Style.Font.Bold = true;
        ws1.Row(r).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
        ws1.Columns().AdjustToContents();

        // ── Sheet 2: Working Days ─────────────────────────────────────
        var ws2 = wb.Worksheets.Add(L("Working Days", "أيام العمل"));
        if (isAr) ws2.RightToLeft = true;

        r = 1;
        ws2.Cell(r, 1).Value = L("Equipment", "المعدة");
        ws2.Cell(r, 2).Value = L("Driver", "السائق");
        ws2.Cell(r, 3).Value = L("Plate", "اللوحة");
        ws2.Cell(r, 4).Value = L("Card #", "رقم الكرت");
        ws2.Cell(r, 5).Value = L("Date", "التاريخ");
        ws2.Cell(r, 6).Value = L("Day", "اليوم");
        ws2.Cell(r, 7).Value = L("Location", "الموقع");
        ws2.Cell(r, 8).Value = L("Working Hours", "ساعات العمل");
        ws2.Row(r).Style.Font.Bold = true;
        ws2.Row(r).Style.Fill.BackgroundColor = XLColor.FromHtml("#1d4ed8");
        ws2.Row(r).Style.Font.FontColor = XLColor.White;
        r++;

        foreach (var card in cards)
        {
            foreach (var day in card.Days)
            {
                ws2.Cell(r, 1).Value = card.EquipmentName;
                ws2.Cell(r, 2).Value = card.DriverName;
                ws2.Cell(r, 3).Value = card.PlateNumber;
                ws2.Cell(r, 4).Value = card.CardNumber;
                ws2.Cell(r, 5).Value = day.Date.ToString("yyyy-MM-dd");
                ws2.Cell(r, 6).Value = day.DayName;
                ws2.Cell(r, 7).Value = day.LocationName;
                ws2.Cell(r, 8).Value = day.WorkingHours;
                r++;
            }
        }

        // Total hours row
        ws2.Cell(r, 1).Value = L("Total", "الإجمالي");
        ws2.Cell(r, 8).Value = cards.SelectMany(c => c.Days).Sum(d => d.WorkingHours);
        ws2.Row(r).Style.Font.Bold = true;
        ws2.Row(r).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
        ws2.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        ms.Position = 0;
        var fileName = $"{company.Name}_Equipment_{DateTime.Today:yyyy-MM-dd}.xlsx";
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    public async Task<IActionResult> ExportPdf(Guid id)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.View)) return Forbid();
        var company = await _service.GetByIdAsync(id);
        if (company == null) return NotFound();
        var cards   = await _cards.GetAllWithDaysForCompanyAsync(id);

        var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        string L(string en, string ar) => isAr ? ar : en;

        var pdf = Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(24);
            page.DefaultTextStyle(s => s.FontFamily("Amiri").FontSize(9));

            // ── Header ──────────────────────────────────────────────
            page.Header().Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.RelativeItem().Text(company.Name).FontSize(16).Bold();
                    row.ConstantItem(200).AlignRight()
                       .Text(DateTime.Today.ToString("yyyy-MM-dd")).FontSize(9).FontColor(Colors.Grey.Medium);
                });
                col.Item().Row(row =>
                {
                    row.RelativeItem().Text($"{L("Hourly Rate", "سعر الساعة")}: {company.HourlyRate:N2}  |  "
                        + $"{L("Monthly Hours", "الساعات الشهرية")}: {company.MonthlyHours}  |  "
                        + $"{L("Previous Balance", "الرصيد السابق")}: {company.PreviousBalance:N2}")
                       .FontSize(8).FontColor(Colors.Grey.Darken1);
                });
                col.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
            });

            var content = isAr ? page.Content().ContentFromRightToLeft() : page.Content();
            content.PaddingTop(10).Column(mainCol =>
            {
                // ── Equipment Summary table ──────────────────────────
                mainCol.Item().Text(L("Equipment Summary", "ملخص المعدات")).Bold().FontSize(11);
                mainCol.Item().PaddingBottom(6).Table(t =>
                {
                    t.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn(3); // Equipment
                        c.RelativeColumn(2); // Driver
                        c.RelativeColumn(2); // Plate
                        c.RelativeColumn(2); // Card #
                        c.RelativeColumn(1); // Hour Price
                        c.RelativeColumn(1); // Total Hours
                        c.RelativeColumn(2); // Net Amount
                        c.RelativeColumn(2); // Tax
                        c.RelativeColumn(2); // Total Due
                    });

                    static IContainer HeaderCell(IContainer c) =>
                        c.Background("#1d4ed8").Padding(4).AlignCenter();
                    static IContainer DataCell(IContainer c) =>
                        c.BorderBottom(1).BorderColor("#e5e7eb").Padding(4);
                    static IContainer TotalCell(IContainer c) =>
                        c.Background("#fef9c3").Padding(4);

                    void H(string txt) => t.Cell().Element(HeaderCell).Text(txt).FontColor(Colors.White).Bold().FontSize(8);

                    H(L("Equipment", "المعدة")); H(L("Driver", "السائق")); H(L("Plate", "اللوحة"));
                    H(L("Card #", "رقم الكرت")); H(L("Hr Price", "سعر الساعة")); H(L("Tot. Hours", "الساعات"));
                    H(L("Net Amt", "الصافي")); H(L("Tax", "الضريبة")); H(L("Total Due", "المستحق"));

                    foreach (var card in cards)
                    {
                        t.Cell().Element(DataCell).Text(card.EquipmentName);
                        t.Cell().Element(DataCell).Text(card.DriverName);
                        t.Cell().Element(DataCell).Text(card.PlateNumber);
                        t.Cell().Element(DataCell).Text(card.CardNumber);
                        t.Cell().Element(DataCell).AlignRight().Text(card.HourPrice.ToString("N2"));
                        t.Cell().Element(DataCell).AlignRight().Text(card.TotalHours.ToString("N2"));
                        t.Cell().Element(DataCell).AlignRight().Text(card.NetAmount.ToString("N2"));
                        t.Cell().Element(DataCell).AlignRight().Text(card.TaxAmount.ToString("N2"));
                        t.Cell().Element(DataCell).AlignRight().Text(card.TotalDue.ToString("N2"));
                    }

                    // Totals
                    t.Cell().ColumnSpan(5).Element(TotalCell).Text(L("Total", "الإجمالي")).Bold();
                    t.Cell().Element(TotalCell).AlignRight().Text(cards.Sum(c => c.TotalHours).ToString("N2")).Bold();
                    t.Cell().Element(TotalCell).AlignRight().Text(cards.Sum(c => c.NetAmount).ToString("N2")).Bold();
                    t.Cell().Element(TotalCell).AlignRight().Text(cards.Sum(c => c.TaxAmount).ToString("N2")).Bold();
                    t.Cell().Element(TotalCell).AlignRight().Text(cards.Sum(c => c.TotalDue).ToString("N2")).Bold();
                });

                // ── Working Days per equipment ───────────────────────
                mainCol.Item().PaddingTop(8).Text(L("Working Days", "أيام العمل")).Bold().FontSize(11);

                foreach (var card in cards)
                {
                    mainCol.Item().PaddingTop(6).Text(
                        $"{card.EquipmentName}  —  {card.CardNumber}  |  "
                        + $"{L("Driver", "السائق")}: {card.DriverName}  |  "
                        + $"{L("Plate", "اللوحة")}: {(string.IsNullOrEmpty(card.PlateNumber) ? "—" : card.PlateNumber)}")
                       .Bold().FontSize(9);

                    mainCol.Item().PaddingBottom(6).Table(t =>
                    {
                        t.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(30);  // #
                            c.RelativeColumn(2);   // Date
                            c.RelativeColumn(2);   // Day
                            c.RelativeColumn(3);   // Location
                            c.RelativeColumn(1);   // Hours
                        });

                        static IContainer SubHeader(IContainer c) =>
                            c.Background("#93c5fd").Padding(3).AlignCenter();
                        static IContainer SubCell(IContainer c) =>
                            c.BorderBottom(1).BorderColor("#e5e7eb").Padding(3);

                        void SH(string txt) => t.Cell().Element(SubHeader).Text(txt).Bold().FontSize(8);
                        SH("#"); SH(L("Date", "التاريخ")); SH(L("Day", "اليوم"));
                        SH(L("Location", "الموقع")); SH(L("Hours", "الساعات"));

                        int n = 1;
                        foreach (var day in card.Days)
                        {
                            t.Cell().Element(SubCell).AlignCenter().Text(n++.ToString());
                            t.Cell().Element(SubCell).Text(day.Date.ToString("yyyy-MM-dd"));
                            t.Cell().Element(SubCell).Text(day.DayName);
                            t.Cell().Element(SubCell).Text(string.IsNullOrEmpty(day.LocationName) ? "—" : day.LocationName);
                            t.Cell().Element(SubCell).AlignRight().Text(day.WorkingHours.ToString("N2"));
                        }

                        // Equipment total row
                        t.Cell().ColumnSpan(4).Background("#fef9c3").Padding(3)
                         .Text(L("Total Hours", "إجمالي الساعات")).Bold().FontSize(8);
                        t.Cell().Background("#fef9c3").Padding(3).AlignRight()
                         .Text(card.TotalHours.ToString("N2")).Bold().FontSize(8);
                    });
                }
            });

            page.Footer().AlignCenter()
                .Text(x =>
                {
                    x.Span(L("Page", "صفحة") + " ").FontSize(8).FontColor(Colors.Grey.Medium);
                    x.CurrentPageNumber().FontSize(8).FontColor(Colors.Grey.Medium);
                    x.Span(" / ").FontSize(8).FontColor(Colors.Grey.Medium);
                    x.TotalPages().FontSize(8).FontColor(Colors.Grey.Medium);
                });
        }));

        var bytes = pdf.GeneratePdf();
        var fileName = $"{company.Name}_Equipment_{DateTime.Today:yyyy-MM-dd}.pdf";
        return File(bytes, "application/pdf", fileName);
    }
}
