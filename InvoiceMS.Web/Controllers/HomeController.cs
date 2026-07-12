using InvoiceMS.Application.DTOs.Reports;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly IReportService _reportService;
    private readonly IVendorService _vendorService;
    private readonly ICarrierService _carrierService;
    private readonly ICustomerService _customerService;

    public HomeController(
        IReportService reportService,
        IVendorService vendorService,
        ICarrierService carrierService,
        ICustomerService customerService)
    {
        _reportService = reportService;
        _vendorService = vendorService;
        _carrierService = carrierService;
        _customerService = customerService;
    }

    public async Task<IActionResult> Index()
    {
        var report = await _reportService.GetReportAsync(new ReportFilterDto());
        var vendors = await _vendorService.GetAllAsync();
        var carriers = await _carrierService.GetAllAsync();
        var customers = await _customerService.GetAllAsync();

        var allInvoices = report.PendingInvoices.Concat(report.MatchedInvoices).ToList();

        ViewBag.PendingCount = report.PendingInvoices.Count;
        ViewBag.MatchedCount = report.MatchedInvoices.Count;
        ViewBag.TotalAmount = allInvoices.Sum(i => i.TotalAfterTax);
        ViewBag.TotalWeight = allInvoices.Sum(i => i.Weight);
        ViewBag.VendorCount = vendors.Count;
        ViewBag.CarrierCount = carriers.Count;
        ViewBag.CustomerCount = customers.Count;

        // By invoice type
        ViewBag.VendorInvoiceCount = allInvoices.Count(i => i.InvoiceType == InvoiceType.Vendor);
        ViewBag.CustomerInvoiceCount = allInvoices.Count(i => i.InvoiceType == InvoiceType.Customer);
        ViewBag.CarrierInvoiceCount = allInvoices.Count(i => i.InvoiceType == InvoiceType.Carrier);

        ViewBag.VendorInvoiceTotal = allInvoices
            .Where(i => i.InvoiceType == InvoiceType.Vendor)
            .Sum(i => i.TotalAfterTax);
        ViewBag.CustomerInvoiceTotal = allInvoices
            .Where(i => i.InvoiceType == InvoiceType.Customer)
            .Sum(i => i.TotalAfterTax);
        ViewBag.CarrierInvoiceTotal = allInvoices
            .Where(i => i.InvoiceType == InvoiceType.Carrier)
            .Sum(i => i.TotalAfterTax);

        ViewBag.RecentPending = report.PendingInvoices.Take(5).ToList();

        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        ViewBag.ErrorMessage = feature?.Error?.Message;
        ViewBag.Path = feature?.Path;
        return View();
    }
}
