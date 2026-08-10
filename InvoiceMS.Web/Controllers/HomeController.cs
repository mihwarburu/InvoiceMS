using InvoiceMS.Application.Constants;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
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
        if (!User.IsInRole("Admin") && User.HasPermission(Permissions.LoadingOrders.View) && !User.HasPermission(Permissions.Invoices.View))
            return RedirectToAction("Index", "LoadingOrders");

        var stats = await _reportService.GetDashboardStatsAsync();

        ViewBag.PendingCount              = stats.PendingCount;
        ViewBag.MatchedCount              = stats.MatchedCount;
        ViewBag.CurrentMonthInvoiceCount  = stats.CurrentMonthInvoiceCount;
        ViewBag.TotalAmount          = stats.TotalAmount;
        ViewBag.TotalWeight          = stats.TotalWeight;
        ViewBag.VendorCount          = stats.VendorCount;
        ViewBag.CarrierCount         = stats.CarrierCount;
        ViewBag.CustomerCount        = stats.CustomerCount;
        ViewBag.VendorInvoiceCount   = stats.VendorInvoiceCount;
        ViewBag.CustomerInvoiceCount = stats.CustomerInvoiceCount;
        ViewBag.CarrierInvoiceCount  = stats.CarrierInvoiceCount;
        ViewBag.VendorInvoiceTotal   = stats.VendorInvoiceTotal;
        ViewBag.CustomerInvoiceTotal  = stats.CustomerInvoiceTotal;
        ViewBag.CustomerInvoiceWeight = stats.CustomerInvoiceWeight;
        ViewBag.CurrentMonthSales         = stats.CurrentMonthSales;
        ViewBag.CurrentMonthWeight        = stats.CurrentMonthWeight;
        ViewBag.CurrentMonthVendorTotal   = stats.CurrentMonthVendorTotal;
        ViewBag.CurrentMonthCarrierTotal  = stats.CurrentMonthCarrierTotal;
        ViewBag.CurrentMonthNetProfit     = stats.CurrentMonthNetProfit;
        ViewBag.CurrentMonthProfitMargin  = stats.CurrentMonthProfitMargin;
        ViewBag.CurrentMonthCustomerCount = stats.CurrentMonthCustomerCount;
        ViewBag.CurrentMonthVendorCount   = stats.CurrentMonthVendorCount;
        ViewBag.CurrentMonthCarrierCount  = stats.CurrentMonthCarrierCount;
        ViewBag.CarrierInvoiceTotal  = stats.CarrierInvoiceTotal;
        ViewBag.NetProfit            = stats.NetProfit;
        ViewBag.ProfitMargin         = stats.ProfitMargin;
        ViewBag.MonthlyStats         = stats.MonthlyStats;
        ViewBag.RecentPending        = stats.RecentPending;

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
