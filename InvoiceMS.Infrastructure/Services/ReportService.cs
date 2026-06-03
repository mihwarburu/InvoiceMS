using InvoiceMS.Application.DTOs.Invoice;
using InvoiceMS.Application.DTOs.Reports;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Enums;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class ReportService : IReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ReportResultDto> GetReportAsync(ReportFilterDto filter)
    {
        var query = _db.Invoices
            .Include(i => i.Vendor)
            .Include(i => i.Carrier)
            .Include(i => i.Customer)
            .AsNoTracking()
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
                VendorId = i.VendorId,
                VendorName = i.Vendor.Name,
                CarrierId = i.CarrierId,
                CarrierName = i.Carrier.Name,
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
                    TotalAmount = g.Sum(i => i.TotalAfterTax),
                    TotalWeight = g.Sum(i => i.Weight)
                })
                .OrderByDescending(x => x.TotalAmount).ToList(),
            ByCarrier = allInvoices
                .GroupBy(i => i.CarrierName)
                .Select(g => new InvoiceSummaryDto
                {
                    Name = g.Key,
                    InvoiceCount = g.Count(),
                    TotalAmount = g.Sum(i => i.TotalAfterTax),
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
                    TotalAmount = g.Sum(i => i.TotalAfterTax),
                    TotalWeight = g.Sum(i => i.Weight)
                })
                .OrderByDescending(x => x.TotalAmount).ToList()
        };
    }
}
