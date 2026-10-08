using InvoiceMS.Application.DTOs.Invoice;
using InvoiceMS.Application.DTOs.Reports;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Enums;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using InvoiceMS.Domain.Entities;

namespace InvoiceMS.Infrastructure.Services;

public class ReportService : IReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync()
    {
        // Fetch only the columns needed for aggregation — no JOINs, no full entity load
        var invoiceData = await _db.Invoices
            .AsNoTracking()
            .Where(i => !i.IsDeleted)
            .Select(i => new { i.Status, i.InvoiceType, i.Total, i.TotalAfterTax, i.Weight, i.InvoiceDate })
            .ToListAsync();

        // Three COUNT(*) queries — each is a single fast round-trip
        var vendorCount   = await _db.Vendors.CountAsync();
        var carrierCount  = await _db.Carriers.CountAsync();
        var customerCount = await _db.Customers.CountAsync();

        // TOP 5 pending with only the columns the dashboard table needs
        var recentPending = await _db.Invoices
            .AsNoTracking()
            .Where(i => !i.IsDeleted && i.Status == InvoiceStatus.AwaitingOriginal)
            .OrderByDescending(i => i.InvoiceDate)
            .Take(5)
            .Select(i => new InvoiceDto
            {
                Id             = i.Id,
                InvoiceNumber  = i.InvoiceNumber,
                InvoiceDate    = i.InvoiceDate,
                InvoiceType    = i.InvoiceType,
                Weight         = i.Weight,
                TotalAfterTax  = i.TotalAfterTax,
                VendorName     = i.Vendor.Name,
                CustomerName   = i.Customer != null ? i.Customer.Name : string.Empty
            })
            .ToListAsync();

        var customerTotal  = invoiceData.Where(i => i.InvoiceType == InvoiceType.Customer).Sum(i => i.Total);
        var customerWeight = invoiceData.Where(i => i.InvoiceType == InvoiceType.Customer).Sum(i => i.Weight);

        var now = DateTime.Today;
        var currentMonthCustomer = invoiceData.Where(i => i.InvoiceType == InvoiceType.Customer
                                                       && i.InvoiceDate.Year  == now.Year
                                                       && i.InvoiceDate.Month == now.Month).ToList();
        var currentMonthSales  = currentMonthCustomer.Sum(i => i.Total);
        var currentMonthWeight = currentMonthCustomer.Sum(i => i.Weight);
        var currentMonthVendor  = invoiceData.Where(i => i.InvoiceType == InvoiceType.Vendor
                                                      && i.InvoiceDate.Year  == now.Year
                                                      && i.InvoiceDate.Month == now.Month).ToList();
        var currentMonthCarrier = invoiceData.Where(i => i.InvoiceType == InvoiceType.Carrier
                                                       && i.InvoiceDate.Year  == now.Year
                                                       && i.InvoiceDate.Month == now.Month).ToList();
        var currentMonthVendorTotal  = currentMonthVendor.Sum(i => i.Total);
        var currentMonthCarrierTotal = currentMonthCarrier.Sum(i => i.Total);
        var currentMonthNetProfit    = currentMonthSales - currentMonthVendorTotal - currentMonthCarrierTotal;
        var vendorTotal    = invoiceData.Where(i => i.InvoiceType == InvoiceType.Vendor).Sum(i => i.Total);
        var carrierTotal   = invoiceData.Where(i => i.InvoiceType == InvoiceType.Carrier).Sum(i => i.Total);
        var netProfit     = customerTotal - vendorTotal - carrierTotal;

        var monthlyStats = Enumerable.Range(0, 6)
            .Select(offset => DateTime.Today.AddMonths(-5 + offset))
            .Select(d =>
            {
                var m = invoiceData.Where(x => x.InvoiceDate.Year == d.Year && x.InvoiceDate.Month == d.Month).ToList();
                return new MonthlyProfitDto
                {
                    Label     = d.ToString("MMM yyyy", System.Globalization.CultureInfo.InvariantCulture),
                    Revenue   = m.Where(x => x.InvoiceType == InvoiceType.Customer).Sum(x => x.Total),
                    Buys      = m.Where(x => x.InvoiceType == InvoiceType.Vendor).Sum(x => x.Total),
                    Transport = m.Where(x => x.InvoiceType == InvoiceType.Carrier).Sum(x => x.Total),
                };
            })
            .ToList();

        var thisMonth = invoiceData.Where(i => i.InvoiceDate.Year == now.Year && i.InvoiceDate.Month == now.Month).ToList();

        return new DashboardStatsDto
        {
            PendingCount             = invoiceData.Count(i => i.Status == InvoiceStatus.AwaitingOriginal),
            MatchedCount             = thisMonth.Count(i => i.Status == InvoiceStatus.Matched),
            CurrentMonthInvoiceCount = thisMonth.Count,
            TotalAmount          = invoiceData.Sum(i => i.Total),
            TotalWeight          = invoiceData.Where(i => i.InvoiceType != InvoiceType.Carrier).Sum(i => i.Weight),
            VendorCount          = vendorCount,
            CarrierCount         = carrierCount,
            CustomerCount        = customerCount,
            VendorInvoiceCount   = invoiceData.Count(i => i.InvoiceType == InvoiceType.Vendor),
            CustomerInvoiceCount = invoiceData.Count(i => i.InvoiceType == InvoiceType.Customer),
            CarrierInvoiceCount  = invoiceData.Count(i => i.InvoiceType == InvoiceType.Carrier),
            VendorInvoiceTotal   = vendorTotal,
            CustomerInvoiceTotal  = customerTotal,
            CustomerInvoiceWeight = customerWeight,
            CurrentMonthSales         = currentMonthSales,
            CurrentMonthWeight        = currentMonthWeight,
            CurrentMonthVendorTotal   = currentMonthVendorTotal,
            CurrentMonthCarrierTotal  = currentMonthCarrierTotal,
            CurrentMonthNetProfit     = currentMonthNetProfit,
            CurrentMonthProfitMargin  = currentMonthSales > 0 ? Math.Round(currentMonthNetProfit / currentMonthSales * 100, 1) : 0,
            CurrentMonthCustomerCount = currentMonthCustomer.Count,
            CurrentMonthVendorCount   = currentMonthVendor.Count,
            CurrentMonthCarrierCount  = currentMonthCarrier.Count,
            CarrierInvoiceTotal  = carrierTotal,
            NetProfit            = netProfit,
            ProfitMargin         = customerTotal > 0 ? Math.Round(netProfit / customerTotal * 100, 1) : 0,
            MonthlyStats         = monthlyStats,
            RecentPending        = recentPending
        };
    }

    public async Task<ReportResultDto> GetReportAsync(ReportFilterDto filter)
    {
        var query = _db.Invoices
            .Include(i => i.Vendor)
            .Include(i => i.Carrier)
            .Include(i => i.Customer)
            .AsNoTracking()
            .Where(i => !i.IsDeleted)
            .AsQueryable();

        if (filter.DateFrom.HasValue)
            query = query.Where(i => i.InvoiceDate >= filter.DateFrom);

        if (filter.DateTo.HasValue)
            query = query.Where(i => i.InvoiceDate <= filter.DateTo);

        if (filter.InvoiceType.HasValue)
            query = query.Where(i => i.InvoiceType == filter.InvoiceType);

        var allInvoices = await query
            .OrderByDescending(i => i.InvoiceDate)
            .Select(i => new InvoiceDto
            {
                Id = i.Id,
                InvoiceNumber = i.InvoiceNumber,
                InvoiceDate = i.InvoiceDate,
                InvoiceType = i.InvoiceType,
                MaterialType = i.MaterialType,
                Weight = i.Weight,
                UnitPrice = i.UnitPrice,
                Total = i.Total,
                Tax = i.Tax,
                TotalAfterTax = i.TotalAfterTax,
                TransportPrice = i.TransportPrice,
                Description = i.Description,
                ImagePath = i.ImagePath,
                Status = i.Status,
                VendorId = i.VendorId ?? Guid.Empty,
                VendorName = i.Vendor != null ? i.Vendor.Name : string.Empty,
                CarrierId = i.CarrierId ?? Guid.Empty,
                CarrierName = i.Carrier != null ? i.Carrier.Name : string.Empty,
                CustomerId = i.CustomerId ?? Guid.Empty,
                CustomerName = i.Customer != null ? i.Customer.Name : string.Empty
            }).ToListAsync();

        return new ReportResultDto
        {
            Filter = filter,
            PendingInvoices = allInvoices
                .Where(i => i.Status == InvoiceStatus.AwaitingOriginal).ToList(),
            MatchedInvoices = allInvoices
                .Where(i => i.Status == InvoiceStatus.Matched).ToList(),
            ByVendor = allInvoices
                .GroupBy(i => i.VendorName)
                .Select(g => new InvoiceSummaryDto
                {
                    Name = g.Key,
                    InvoiceCount = g.Count(),
                    TotalAmount = g.Sum(i => i.Total),
                    TotalWeight = g.Sum(i => i.Weight)
                })
                .OrderByDescending(x => x.TotalAmount).ToList(),
            ByCarrier = allInvoices
                .GroupBy(i => i.CarrierName)
                .Select(g => new InvoiceSummaryDto
                {
                    Name = g.Key,
                    InvoiceCount = g.Count(),
                    TotalAmount = g.Sum(i => i.Total),
                    TotalWeight = g.Sum(i => i.Weight)
                })
                .OrderByDescending(x => x.TotalAmount).ToList(),
            ByCustomer = allInvoices
                .Where(i => !string.IsNullOrEmpty(i.CustomerName))
                .GroupBy(i => i.CustomerName)
                .Select(g => new InvoiceSummaryDto
                {
                    Name = g.Key,
                    InvoiceCount = g.Count(),
                    TotalAmount = g.Sum(i => i.Total),
                    TotalWeight = g.Sum(i => i.Weight)
                })
                .OrderByDescending(x => x.TotalAmount).ToList()
        };
    }

    public async Task<MaterialReportResultDto> GetMaterialReportAsync(MaterialReportFilterDto filter)
    {
        var (dateFrom, dateTo) = filter.GetDateRange();

        // Base query shared by all three sections
        var baseQuery = _db.Invoices
            .Include(i => i.Vendor)
            .Include(i => i.Carrier)
            .Include(i => i.Customer)
            .AsNoTracking()
            .Where(i => !i.IsDeleted && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo);

        if (filter.MaterialType.HasValue)
            baseQuery = baseQuery.Where(i => i.MaterialType == filter.MaterialType.Value);

        // Each section applies only its own entity filter so they remain independent
        var customerQuery = baseQuery.Where(i => i.InvoiceType == InvoiceType.Customer);
        if (filter.CustomerId.HasValue)
            customerQuery = customerQuery.Where(i => i.CustomerId == filter.CustomerId.Value);

        var vendorQuery = baseQuery.Where(i => i.InvoiceType == InvoiceType.Vendor);
        if (filter.VendorId.HasValue)
            vendorQuery = vendorQuery.Where(i => i.VendorId == filter.VendorId.Value);

        var carrierQuery = baseQuery.Where(i => i.InvoiceType == InvoiceType.Carrier);
        if (filter.CarrierId.HasValue)
            carrierQuery = carrierQuery.Where(i => i.CarrierId == filter.CarrierId.Value);

        var customerInvoices = await customerQuery.ToListAsync();
        var vendorInvoices   = await vendorQuery.ToListAsync();
        var carrierInvoices  = await carrierQuery.ToListAsync();

        return new MaterialReportResultDto
        {
            Filter    = filter,
            DateFrom  = dateFrom,
            DateTo    = dateTo,
            ByCustomer = BuildRows(customerInvoices, i => i.Customer?.Name ?? string.Empty),
            ByVendor   = BuildRows(vendorInvoices,   i => i.Vendor?.Name   ?? string.Empty),
            ByCarrier  = BuildRows(carrierInvoices,  i => i.Carrier?.Name  ?? string.Empty)
        };
    }

    public async Task<List<KpiItemDto>> GetKpiTargetDefinitionsAsync()
    {
        // Returns skeleton items (no actuals) so the settings page can list all KPIs with their saved targets
        var saved = await _db.KpiTargets.AsNoTracking().ToDictionaryAsync(t => t.Key, t => t.Value);
        decimal? T(string key, decimal? fallback) => saved.TryGetValue(key, out var v) ? v : fallback;

        return new List<KpiItemDto>
        {
            new() { Key="sales_growth",         NameAr="نمو المبيعات",                NameEn="Sales Growth",            Target=T("sales_growth",         20m),   Unit="%",       UnitAr="%" },
            new() { Key="supply_volume",         NameAr="حجم التوريد",                 NameEn="Supply Volume",           Target=T("supply_volume",         null),  Unit="Ton",     UnitAr="طن" },
            new() { Key="new_customers",         NameAr="عملاء جدد",                   NameEn="New Customers",           Target=T("new_customers",         5m),    Unit="",        UnitAr="عدد" },
            new() { Key="net_profit_margin",     NameAr="هامش صافي الربح",             NameEn="Net Profit Margin",       Target=T("net_profit_margin",     8m),    Unit="%",       UnitAr="%" },
            new() { Key="profit_per_ton",        NameAr="ربحية الطن",                  NameEn="Profit per Ton",          Target=T("profit_per_ton",        null),  Unit="SAR/Ton", UnitAr="ريال/طن" },
            new() { Key="expense_control",       NameAr="ضبط المصروفات",               NameEn="Expense Control",         Target=T("expense_control",       100m),  Unit="%",       UnitAr="%" },
            new() { Key="collection_rate",       NameAr="نسبة التحصيل",                NameEn="Collection Rate",         Target=T("collection_rate",       95m),   Unit="%",       UnitAr="%" },
            new() { Key="ar_days",               NameAr="أعمار الذمم (DSO)",           NameEn="AR Days (DSO)",           Target=T("ar_days",               60m),   Unit="Days",    UnitAr="يوم" },
            new() { Key="ar_total",              NameAr="رصيد الذمم المدينة (إجمالي)", NameEn="Total Outstanding AR",    Target=T("ar_total",              null),  Unit="SAR",     UnitAr="ريال" },
            new() { Key="ar_month",              NameAr="ذمم الشهر",                   NameEn="Month AR",                Target=T("ar_month",              null),  Unit="SAR",     UnitAr="ريال" },
            new() { Key="delivery_commitment",   NameAr="الالتزام بالتوريد",           NameEn="Delivery Commitment",     Target=T("delivery_commitment",   95m),   Unit="%",       UnitAr="%" },
            new() { Key="transport_cost_per_ton",NameAr="تكلفة النقل / طن",            NameEn="Transport Cost / Ton",    Target=T("transport_cost_per_ton",null),  Unit="SAR/Ton", UnitAr="ريال/طن" },
            new() { Key="fleet_utilization",     NameAr="استغلال الأسطول",             NameEn="Fleet Utilization",       Target=T("fleet_utilization",     null),  Unit="%",       UnitAr="%" },
        };
    }

    public async Task SaveKpiTargetsAsync(Dictionary<string, decimal?> targets)
    {
        var now = DateTime.UtcNow;
        foreach (var (key, value) in targets)
        {
            var existing = await _db.KpiTargets.FindAsync(key);
            if (existing is null)
                _db.KpiTargets.Add(new InvoiceMS.Domain.Entities.KpiTarget { Key = key, Value = value, UpdatedAt = now });
            else
            {
                existing.Value = value;
                existing.UpdatedAt = now;
            }
        }
        await _db.SaveChangesAsync();
    }

    public async Task<KpiDashboardDto> GetKpiDashboardAsync(int year, int month)
    {
        var periodStart  = new DateTime(year, month, 1);
        var periodEnd    = periodStart.AddMonths(1).AddDays(-1);
        var prevStart    = periodStart.AddMonths(-1);
        var prevEnd      = periodStart.AddDays(-1);
        var sameMonthLastYearStart = periodStart.AddYears(-1);
        var sameMonthLastYearEnd   = periodEnd.AddYears(-1);
        var ltmStart     = periodEnd.AddYears(-1);

        // Load user-defined targets (fall back to hardcoded defaults if not set)
        var savedTargets = await _db.KpiTargets.AsNoTracking().ToDictionaryAsync(t => t.Key, t => t.Value);
        decimal? T(string key, decimal? fallback) => savedTargets.TryGetValue(key, out var v) ? v : fallback;

        // Single invoice fetch — all fields needed for KPI computations
        var inv = await _db.Invoices.AsNoTracking()
            .Where(i => !i.IsDeleted)
            .Select(i => new
            {
                i.InvoiceType, i.Total, i.TotalAfterTax, i.Weight,
                i.InvoiceDate, i.Status, i.CustomerId, i.VehicleId
            })
            .ToListAsync();

        var allReceipts = await _db.CashReceipts.AsNoTracking()
            .Select(r => new { r.Amount, r.Date, r.CustomerId })
            .ToListAsync();

        var allCustomers = await _db.Customers.AsNoTracking()
            .Select(c => new { c.Id, c.OpeningBalance })
            .ToListAsync();

        var vehicleCount = await _db.Vehicles.CountAsync();

        // ── Period slices ────────────────────────────────────────────────────────
        var curCust    = inv.Where(i => i.InvoiceType == InvoiceType.Customer && i.InvoiceDate >= periodStart && i.InvoiceDate <= periodEnd).ToList();
        var curVendor  = inv.Where(i => i.InvoiceType == InvoiceType.Vendor   && i.InvoiceDate >= periodStart && i.InvoiceDate <= periodEnd).ToList();
        var curCarrier = inv.Where(i => i.InvoiceType == InvoiceType.Carrier  && i.InvoiceDate >= periodStart && i.InvoiceDate <= periodEnd).ToList();
        var prevCust   = inv.Where(i => i.InvoiceType == InvoiceType.Customer && i.InvoiceDate >= prevStart    && i.InvoiceDate <= prevEnd).ToList();
        var lyMonthCust = inv.Where(i => i.InvoiceType == InvoiceType.Customer && i.InvoiceDate >= sameMonthLastYearStart && i.InvoiceDate <= sameMonthLastYearEnd).ToList();

        var curSales         = curCust.Sum(i => i.Total);
        var curWeight        = curCust.Sum(i => i.Weight);
        var curVendorTotal   = curVendor.Sum(i => i.Total);
        var curCarrierTotal  = curCarrier.Sum(i => i.Total);
        var curNetProfit     = curSales - curVendorTotal - curCarrierTotal;
        var prevSales        = prevCust.Sum(i => i.Total);
        var lyMonthSales     = lyMonthCust.Sum(i => i.Total);

        // Sales growth: current month vs same month last year
        decimal? salesGrowth = lyMonthSales > 0 ? Math.Round((curSales - lyMonthSales) / lyMonthSales * 100, 1) : null;

        // New customers: unique customers whose first-ever invoice falls in this period
        var firstInvoiceByCustomer = inv
            .Where(i => i.InvoiceType == InvoiceType.Customer && i.CustomerId.HasValue)
            .GroupBy(i => i.CustomerId!.Value)
            .ToDictionary(g => g.Key, g => g.Min(x => x.InvoiceDate));
        var newCustomers = firstInvoiceByCustomer.Values.Count(d => d >= periodStart && d <= periodEnd);

        // Profit margin & profit per ton (current period)
        decimal? netProfitMargin = curSales > 0 ? Math.Round(curNetProfit / curSales * 100, 1) : null;
        decimal? profitPerTon    = curWeight > 0 ? Math.Round(curNetProfit / curWeight, 2)      : null;

        // ── Collections ─────────────────────────────────────────────────────────
        var allCustInvTotal   = inv.Where(i => i.InvoiceType == InvoiceType.Customer).Sum(i => i.TotalAfterTax);
        var totalReceipts     = allReceipts.Sum(r => r.Amount);
        var totalOpeningBal   = allCustomers.Sum(c => c.OpeningBalance);
        // Outstanding AR = opening balances + cumulative invoiced (after tax) − cumulative receipts
        var arBalance         = totalOpeningBal + allCustInvTotal - totalReceipts;

        // Period (month) AR: invoices issued this month − receipts collected this month
        var periodCustInvTotal = curCust.Sum(i => i.TotalAfterTax);
        var periodReceipts     = allReceipts.Where(r => r.Date >= periodStart && r.Date <= periodEnd).Sum(r => r.Amount);
        var periodArBalance    = periodCustInvTotal - periodReceipts;

        decimal? collectionRate = allCustInvTotal > 0
            ? Math.Round(totalReceipts / allCustInvTotal * 100, 1)
            : null;

        // AR days (DSO): AR balance / (LTM revenue / 365)
        var ltmSales = inv.Where(i => i.InvoiceType == InvoiceType.Customer && i.InvoiceDate >= ltmStart && i.InvoiceDate <= periodEnd).Sum(i => i.Total);
        decimal? arDays = ltmSales > 0 && arBalance > 0
            ? Math.Round(arBalance / (ltmSales / 365m), 1)
            : (arBalance <= 0 ? 0m : null);

        // ── Operational ─────────────────────────────────────────────────────────
        var totalPeriodCustCount = curCust.Count;
        var matchedCount         = curCust.Count(i => i.Status == InvoiceStatus.Matched);
        decimal? deliveryRate    = totalPeriodCustCount > 0
            ? Math.Round((decimal)matchedCount / totalPeriodCustCount * 100, 1)
            : null;

        decimal? transportCostPerTon = curWeight > 0
            ? Math.Round(curCarrierTotal / curWeight, 2)
            : null;

        // Fleet utilization: distinct vehicles in carrier invoices this period / total vehicles
        var vehiclesUsed = inv
            .Where(i => i.InvoiceType == InvoiceType.Carrier && i.InvoiceDate >= periodStart && i.InvoiceDate <= periodEnd && i.VehicleId != null)
            .Select(i => i.VehicleId)
            .Distinct()
            .Count();
        decimal? fleetUtilization = vehicleCount > 0
            ? Math.Round((decimal)vehiclesUsed / vehicleCount * 100, 1)
            : null;

        // ── URL helpers ─────────────────────────────────────────────────────────
        var df   = periodStart.ToString("yyyy-MM-dd");
        var dt   = periodEnd.ToString("yyyy-MM-dd");
        var profitUrl    = $"/Reports/ProfitSummary?year={year}&month={month}";
        var custInvUrl   = $"/Invoices?InvoiceType=Customer&DateFrom={df}&DateTo={dt}";
        var matchedUrl   = $"/Invoices?InvoiceType=Customer&Status=Matched&DateFrom={df}&DateTo={dt}";
        var carrierInvUrl = $"/Invoices?InvoiceType=Carrier&DateFrom={df}&DateTo={dt}";
        var custBalUrl   = "/Vouchers/CustomerBalances";
        var custReceiptUrl = "/Vouchers/Receipts";
        var customersUrl = "/Customers";
        var vehiclesUrl  = "/Vehicles";
        var materialUrl  = "/Reports/MaterialReport";
        var activityUrl  = "/Admin/ActivityLog";

        // ── Build groups ────────────────────────────────────────────────────────
        return new KpiDashboardDto
        {
            Year  = year,
            Month = month,
            Groups = new List<KpiGroupDto>
            {
                new()
                {
                    GoalAr = "النمو وزيادة الإيرادات",
                    GoalEn = "Growth & Revenue",
                    Items  =
                    [
                        new() { Key="sales_growth",       NameAr="نمو المبيعات",       NameEn="Sales Growth",
                                FormulaAr="مقارنة بنفس الشهر من العام الماضي",
                                FormulaEn="vs. same month last year",
                                Actual=salesGrowth, Target=T("sales_growth",20m), Unit="%", UnitAr="%",
                                HigherIsBetter=true, PeriodAr="سنوي", PeriodEn="Annual",
                                LinkUrl=profitUrl },
                        new() { Key="supply_volume",      NameAr="حجم التوريد",         NameEn="Supply Volume",
                                FormulaAr="إجمالي أوزان فواتير العملاء",
                                FormulaEn="Total weight — client invoices",
                                Actual=curWeight > 0 ? curWeight : null, Target=T("supply_volume",null),
                                Unit="Ton", UnitAr="طن", HigherIsBetter=true,
                                LinkUrl=custInvUrl },
                        new() { Key="new_customers",      NameAr="عملاء جدد",           NameEn="New Customers",
                                FormulaAr="عملاء لهم فاتورة أولى هذا الشهر",
                                FormulaEn="Customers with first invoice this month",
                                Actual=newCustomers, Target=T("new_customers",5m),
                                Unit="", UnitAr="عدد", HigherIsBetter=true,
                                LinkUrl=customersUrl },
                    ]
                },
                new()
                {
                    GoalAr = "الربحية والاستدامة المالية",
                    GoalEn = "Profitability & Financial Sustainability",
                    Items  =
                    [
                        new() { Key="net_profit_margin",  NameAr="هامش صافي الربح",    NameEn="Net Profit Margin",
                                FormulaAr="صافي الربح ÷ المبيعات",
                                FormulaEn="Net profit ÷ Sales",
                                Actual=netProfitMargin, Target=T("net_profit_margin",8m), Unit="%", UnitAr="%",
                                HigherIsBetter=true, LinkUrl=profitUrl },
                        new() { Key="profit_per_ton",     NameAr="ربحية الطن",          NameEn="Profit per Ton",
                                FormulaAr="صافي الربح ÷ الكميات",
                                FormulaEn="Net profit ÷ weight",
                                Actual=profitPerTon, Target=T("profit_per_ton",null),
                                Unit="SAR/Ton", UnitAr="ريال/طن", HigherIsBetter=true,
                                LinkUrl=materialUrl },
                        new() { Key="expense_control",    NameAr="ضبط المصروفات",       NameEn="Expense Control",
                                FormulaAr="الفعلي مقابل الميزانية",
                                FormulaEn="Actual vs. budget",
                                Actual=null, Target=T("expense_control",100m), Unit="%", UnitAr="%",
                                HigherIsBetter=false },
                    ]
                },
                new()
                {
                    GoalAr = "التحصيل والسيولة",
                    GoalEn = "Collections & Liquidity",
                    Items  =
                    [
                        new() { Key="collection_rate",    NameAr="نسبة التحصيل",        NameEn="Collection Rate",
                                FormulaAr="إجمالي المقبوضات ÷ إجمالي الفواتير",
                                FormulaEn="Total receipts ÷ Total invoiced",
                                Actual=collectionRate, Target=T("collection_rate",95m), Unit="%", UnitAr="%",
                                HigherIsBetter=true, LinkUrl=custReceiptUrl },
                        new() { Key="ar_days",            NameAr="أعمار الذمم (DSO)",   NameEn="AR Days (DSO)",
                                FormulaAr="رصيد الذمم ÷ (مبيعات 12 شهر ÷ 365)",
                                FormulaEn="AR balance ÷ (LTM sales ÷ 365)",
                                Actual=arDays, Target=T("ar_days",60m),
                                Unit="Days", UnitAr="يوم", HigherIsBetter=false,
                                LinkUrl=custBalUrl },
                        new() { Key="ar_total",           NameAr="رصيد الذمم المدينة (إجمالي)",  NameEn="Total Outstanding AR",
                                FormulaAr="الأرصدة الافتتاحية + الفواتير − المقبوضات",
                                FormulaEn="Opening balances + Invoiced − Receipts",
                                Actual=arBalance >= 0 ? arBalance : 0m, Target=T("ar_total",null),
                                Unit="SAR", UnitAr="ريال", HigherIsBetter=false,
                                PeriodAr="تراكمي", PeriodEn="Cumulative",
                                LinkUrl=custBalUrl },
                        new() { Key="ar_month",           NameAr="ذمم الشهر",             NameEn="Month AR",
                                FormulaAr="فواتير الشهر − تحصيلات الشهر",
                                FormulaEn="Month invoiced − Month receipts",
                                Actual=periodArBalance, Target=T("ar_month",null),
                                Unit="SAR", UnitAr="ريال", HigherIsBetter=false,
                                LinkUrl=custInvUrl },
                    ]
                },
                new()
                {
                    GoalAr = "التميز التشغيلي",
                    GoalEn = "Operational Excellence",
                    Items  =
                    [
                        new() { Key="delivery_commitment",    NameAr="الالتزام بالتوريد",   NameEn="Delivery Commitment",
                                FormulaAr="الفواتير المطابقة ÷ إجمالي فواتير العملاء",
                                FormulaEn="Matched invoices ÷ Total client invoices",
                                Actual=deliveryRate, Target=T("delivery_commitment",95m), Unit="%", UnitAr="%",
                                HigherIsBetter=true, LinkUrl=matchedUrl },
                        new() { Key="transport_cost_per_ton", NameAr="تكلفة النقل / طن",    NameEn="Transport Cost / Ton",
                                FormulaAr="إجمالي فواتير الناقل ÷ الأطنان",
                                FormulaEn="Carrier invoices ÷ Weight",
                                Actual=transportCostPerTon, Target=T("transport_cost_per_ton",null),
                                Unit="SAR/Ton", UnitAr="ريال/طن", HigherIsBetter=false,
                                LinkUrl=carrierInvUrl },
                        new() { Key="fleet_utilization",      NameAr="استغلال الأسطول",     NameEn="Fleet Utilization",
                                FormulaAr="المركبات المستخدمة ÷ إجمالي المركبات",
                                FormulaEn="Vehicles used ÷ Total vehicles",
                                Actual=fleetUtilization, Target=T("fleet_utilization",null),
                                Unit="%", UnitAr="%", HigherIsBetter=true,
                                LinkUrl=vehiclesUrl },
                    ]
                },
                // ── Groups 5–10 hidden until re-enabled ─────────────────────────
                /*
                new()
                {
                    GoalAr = "المشاريع",
                    GoalEn = "Projects",
                    Items  =
                    [
                        new() { NameAr="نسبة إنجاز المشاريع", NameEn="Project Completion",
                                FormulaAr="لا توجد بيانات في النظام", FormulaEn="Not tracked in system",
                                Actual=null, Target=95m, Unit="%", UnitAr="%" },
                        new() { NameAr="الالتزام بالتكلفة",   NameEn="Cost Adherence",
                                FormulaAr="لا توجد بيانات في النظام", FormulaEn="Not tracked in system",
                                Actual=null, Target=100m, Unit="%", UnitAr="%", HigherIsBetter=false },
                    ]
                },
                new()
                {
                    GoalAr = "تطوير الأعمال",
                    GoalEn = "Business Development",
                    Items  =
                    [
                        new() { NameAr="الفرص الجديدة",        NameEn="New Opportunities",
                                FormulaAr="لا توجد بيانات في النظام", FormulaEn="Not tracked in system",
                                Actual=null, Target=null, Unit="", UnitAr="عدد" },
                        new() { NameAr="قيمة العقود الجديدة",  NameEn="New Contract Value",
                                FormulaAr="لا توجد بيانات في النظام", FormulaEn="Not tracked in system",
                                Actual=null, Target=null, Unit="SAR", UnitAr="ريال" },
                        new() { NameAr="معدل تحويل الفرص",     NameEn="Opportunity Conversion",
                                FormulaAr="لا توجد بيانات في النظام", FormulaEn="Not tracked in system",
                                Actual=null, Target=25m, Unit="%", UnitAr="%" },
                    ]
                },
                new()
                {
                    GoalAr = "رضا العملاء والجودة",
                    GoalEn = "Customer Satisfaction & Quality",
                    Items  =
                    [
                        new() { NameAr="رضا العملاء",          NameEn="Customer Satisfaction",
                                FormulaAr="لا توجد بيانات في النظام", FormulaEn="Not tracked in system",
                                Actual=null, Target=90m, Unit="%", UnitAr="%" },
                        new() { NameAr="الشكاوى",               NameEn="Complaints",
                                FormulaAr="لا توجد بيانات في النظام", FormulaEn="Not tracked in system",
                                Actual=null, Target=null, Unit="", UnitAr="عدد", HigherIsBetter=false },
                        new() { NameAr="معالجة الشكاوى",        NameEn="Complaint Resolution",
                                FormulaAr="لا توجد بيانات في النظام", FormulaEn="Not tracked in system",
                                Actual=null, Target=95m, Unit="%", UnitAr="%" },
                    ]
                },
                new()
                {
                    GoalAr = "الحوكمة والرقابة",
                    GoalEn = "Governance & Control",
                    Items  =
                    [
                        new() { NameAr="الالتزام بالإجراءات",  NameEn="Procedure Compliance",
                                FormulaAr="لا توجد بيانات في النظام", FormulaEn="Not tracked in system",
                                Actual=null, Target=95m, Unit="%", UnitAr="%" },
                        new() { NameAr="إغلاق الملاحظات",      NameEn="Finding Closure",
                                FormulaAr="لا توجد بيانات في النظام", FormulaEn="Not tracked in system",
                                Actual=null, Target=90m, Unit="%", UnitAr="%" },
                    ]
                },
                new()
                {
                    GoalAr = "التحول الرقمي",
                    GoalEn = "Digital Transformation",
                    Items  =
                    [
                        new() { NameAr="العمليات على النظام",   NameEn="System Operations",
                                FormulaAr="جميع العمليات مسجلة في النظام",
                                FormulaEn="All operations are in the system",
                                Actual=100m, Target=95m, Unit="%", UnitAr="%",
                                LinkUrl=activityUrl },
                        new() { NameAr="التقارير الإلكترونية",  NameEn="Electronic Reports",
                                FormulaAr="لا توجد بيانات في النظام", FormulaEn="Not tracked in system",
                                Actual=null, Target=90m, Unit="%", UnitAr="%",
                                LinkUrl=materialUrl },
                    ]
                },
                new()
                {
                    GoalAr = "الموارد البشرية",
                    GoalEn = "Human Resources",
                    Items  =
                    [
                        new() { NameAr="الالتزام بالدوام",      NameEn="Attendance",
                                FormulaAr="لا توجد بيانات في النظام", FormulaEn="Not tracked in system",
                                Actual=null, Target=95m, Unit="%", UnitAr="%" },
                        new() { NameAr="تقييم الأداء",          NameEn="Performance Review",
                                FormulaAr="لا توجد بيانات في النظام", FormulaEn="Not tracked in system",
                                Actual=null, Target=100m, Unit="%", UnitAr="%" },
                    ]
                },
                */
            }
        };
    }

    private static List<MaterialReportRowDto> BuildRows(
        IEnumerable<Invoice> invoices,
        Func<Invoice, string> nameSelector)
    {
        return invoices
            .GroupBy(nameSelector)
            .Where(g => !string.IsNullOrEmpty(g.Key))
            .Select(g =>
            {
                var t34  = g.Where(i => i.MaterialType == MaterialType.ThreeFourths).ToList();
                var t38  = g.Where(i => i.MaterialType == MaterialType.ThreeEighths).ToList();
                var t316 = g.Where(i => i.MaterialType == MaterialType.ThreeSixteenths).ToList();
                var sand = g.Where(i => i.MaterialType == MaterialType.Sand).ToList();
                return new MaterialReportRowDto
                {
                    EntityName            = g.Key,
                    ThreeFourthsCount     = t34.Count,
                    ThreeFourthsWeight    = t34.Sum(i => i.Weight),
                    ThreeFourthsTotal     = t34.Sum(i => i.Total),
                    ThreeEighthsCount     = t38.Count,
                    ThreeEighthsWeight    = t38.Sum(i => i.Weight),
                    ThreeEighthsTotal     = t38.Sum(i => i.Total),
                    ThreeSixteenthsCount  = t316.Count,
                    ThreeSixteenthsWeight = t316.Sum(i => i.Weight),
                    ThreeSixteenthsTotal  = t316.Sum(i => i.Total),
                    SandCount             = sand.Count,
                    SandWeight            = sand.Sum(i => i.Weight),
                    SandTotal             = sand.Sum(i => i.Total),
                };
            })
            .OrderBy(r => r.EntityName)
            .ToList();
    }

    public async Task<EntityReportResultDto> GetEntityReportAsync(EntityReportFilterDto filter)
    {
        var (dateFrom, dateTo) = filter.GetDateRange();

        var query = _db.Invoices
            .Include(i => i.Vendor)
            .Include(i => i.Carrier)
            .Include(i => i.Customer)
            .AsNoTracking()
            .Where(i => !i.IsDeleted)
            .AsQueryable();

        if (dateFrom != DateTime.MinValue)
            query = query.Where(i => i.InvoiceDate >= dateFrom);
        query = query.Where(i => i.InvoiceDate <= dateTo);

        string entityName = string.Empty;

        if (filter.EntityType == InvoiceType.Customer && filter.EntityId.HasValue)
        {
            query = query.Where(i => i.InvoiceType == InvoiceType.Customer && i.CustomerId == filter.EntityId);
            var entity = await _db.Customers.FindAsync(filter.EntityId);
            entityName = entity?.Name ?? string.Empty;
        }
        else if (filter.EntityType == InvoiceType.Vendor && filter.EntityId.HasValue)
        {
            query = query.Where(i => i.InvoiceType == InvoiceType.Vendor && i.VendorId == filter.EntityId);
            var entity = await _db.Vendors.FindAsync(filter.EntityId);
            entityName = entity?.Name ?? string.Empty;
        }
        else if (filter.EntityType == InvoiceType.Carrier && filter.EntityId.HasValue)
        {
            query = query.Where(i => i.InvoiceType == InvoiceType.Carrier && i.CarrierId == filter.EntityId);
            var entity = await _db.Carriers.FindAsync(filter.EntityId);
            entityName = entity?.Name ?? string.Empty;
        }
        else
        {
            return new EntityReportResultDto { Filter = filter, DateFrom = dateFrom, DateTo = dateTo };
        }

        var invoices = await query.ToListAsync();

        var materialGroups = new[]
        {
            (MaterialType.ThreeFourths,    "3/4"),
            (MaterialType.ThreeEighths,   "3/8"),
            (MaterialType.ThreeSixteenths, "3/16"),
        };

        var rows = materialGroups
            .Select(mg =>
            {
                var group = invoices.Where(i => i.MaterialType == mg.Item1).ToList();
                return new EntityReportRowDto
                {
                    MaterialLabel = mg.Item2,
                    InvoiceCount  = group.Count,
                    Weight        = group.Sum(i => i.Weight),
                    Total         = group.Sum(i => i.Total),
                    Tax           = group.Sum(i => i.Tax),
                    TotalAfterTax = group.Sum(i => i.TotalAfterTax),
                };
            })
            .ToList();

        return new EntityReportResultDto
        {
            Filter = filter,
            EntityName = entityName,
            DateFrom = dateFrom,
            DateTo = dateTo,
            Rows = rows,
        };
    }
}
