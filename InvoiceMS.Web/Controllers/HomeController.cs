using InvoiceMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly IReportService _reportService;

    public HomeController(IReportService reportService)
    {
        _reportService = reportService;
    }

    public async Task<IActionResult> Index()
    {
        var stats = await _reportService.GetDashboardStatsAsync();

        ViewBag.PendingCount                = stats.PendingCount;
        ViewBag.MatchedCount                = stats.MatchedCount;
        ViewBag.TotalAmount                 = stats.TotalAmount;
        ViewBag.TotalWeight                 = stats.TotalWeight;
        ViewBag.VendorCount                 = stats.VendorCount;
        ViewBag.CarrierCount                = stats.CarrierCount;
        ViewBag.CustomerCount               = stats.CustomerCount;
        ViewBag.VendorInvoiceCount          = stats.VendorInvoiceCount;
        ViewBag.CustomerInvoiceCount        = stats.CustomerInvoiceCount;
        ViewBag.CarrierInvoiceCount         = stats.CarrierInvoiceCount;
        ViewBag.VendorInvoiceTotal          = stats.VendorInvoiceTotal;
        ViewBag.CustomerInvoiceTotal        = stats.CustomerInvoiceTotal;
        ViewBag.CarrierInvoiceTotal         = stats.CarrierInvoiceTotal;
        ViewBag.RecentPending               = stats.RecentPending;
        ViewBag.CurrentMonthInvoiceCount    = stats.CurrentMonthInvoiceCount;
        ViewBag.CurrentMonthSales           = stats.CurrentMonthSales;
        ViewBag.CurrentMonthWeight          = stats.CurrentMonthWeight;
        ViewBag.CurrentMonthVendorTotal     = stats.CurrentMonthVendorTotal;
        ViewBag.CurrentMonthCarrierTotal    = stats.CurrentMonthCarrierTotal;
        ViewBag.CurrentMonthNetProfit       = stats.CurrentMonthNetProfit;
        ViewBag.CurrentMonthProfitMargin    = stats.CurrentMonthProfitMargin;
        ViewBag.CurrentMonthCustomerCount   = stats.CurrentMonthCustomerCount;
        ViewBag.CurrentMonthVendorCount     = stats.CurrentMonthVendorCount;
        ViewBag.CurrentMonthCarrierCount    = stats.CurrentMonthCarrierCount;
        ViewBag.MonthlyStats                = stats.MonthlyStats;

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
