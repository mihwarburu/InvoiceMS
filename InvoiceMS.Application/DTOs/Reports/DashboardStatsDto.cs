using InvoiceMS.Application.DTOs.Invoice;

namespace InvoiceMS.Application.DTOs.Reports;

public class DashboardStatsDto
{
    public int PendingCount              { get; set; }  // all months
    public int MatchedCount              { get; set; }  // current month
    public int CurrentMonthInvoiceCount  { get; set; }  // current month total
    public decimal TotalAmount { get; set; }
    public decimal TotalWeight { get; set; }
    public int VendorCount { get; set; }
    public int CarrierCount { get; set; }
    public int CustomerCount { get; set; }
    public int VendorInvoiceCount { get; set; }
    public int CustomerInvoiceCount { get; set; }
    public int CarrierInvoiceCount { get; set; }
    public decimal VendorInvoiceTotal { get; set; }
    public decimal CustomerInvoiceTotal { get; set; }
    public decimal CustomerInvoiceWeight { get; set; }
    public decimal CurrentMonthSales        { get; set; }
    public decimal CurrentMonthWeight       { get; set; }
    public decimal CurrentMonthVendorTotal  { get; set; }
    public decimal CurrentMonthCarrierTotal { get; set; }
    public decimal CurrentMonthNetProfit    { get; set; }
    public decimal CurrentMonthProfitMargin { get; set; }
    public int     CurrentMonthCustomerCount { get; set; }
    public int     CurrentMonthVendorCount  { get; set; }
    public int     CurrentMonthCarrierCount { get; set; }
    public decimal CarrierInvoiceTotal { get; set; }
    public List<InvoiceDto> RecentPending { get; set; } = new();
    public decimal NetProfit { get; set; }
    public decimal ProfitMargin { get; set; }
    public List<MonthlyProfitDto> MonthlyStats { get; set; } = new();
}
