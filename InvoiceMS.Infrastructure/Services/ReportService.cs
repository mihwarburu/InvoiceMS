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
