using InvoiceMS.Application.DTOs.Reports;
using InvoiceMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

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

        ViewBag.PendingCount = report.PendingInvoices.Count;
        ViewBag.MatchedCount = report.MatchedInvoices.Count;
        ViewBag.TotalAmount = report.PendingInvoices.Sum(i => i.TotalAmount)
                            + report.MatchedInvoices.Sum(i => i.TotalAmount);
        ViewBag.VendorCount = vendors.Count;
        ViewBag.CarrierCount = carriers.Count;
        ViewBag.CustomerCount = customers.Count;
        ViewBag.RecentPending = report.PendingInvoices.Take(5).ToList();

        return View();
    }
}