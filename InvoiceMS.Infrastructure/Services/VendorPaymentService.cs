using InvoiceMS.Application.DTOs.VendorPayment;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class VendorPaymentService : IVendorPaymentService
{
    private readonly AppDbContext _db;

    public VendorPaymentService(AppDbContext db) => _db = db;

    private const int PageSize = 20;

    private IQueryable<VendorPayment> FilteredQuery(Guid? vendorId) =>
        vendorId.HasValue
            ? _db.VendorPayments.Where(p => p.VendorId == vendorId.Value)
            : _db.VendorPayments;

    public Task<int> CountAsync(Guid? vendorId = null) => FilteredQuery(vendorId).CountAsync();
    public async Task<decimal> SumAmountAsync(Guid? vendorId = null) =>
        await FilteredQuery(vendorId).SumAsync(p => (decimal?)p.Amount) ?? 0m;

    private async Task<List<VendorPaymentDto>> FetchAsync(Guid? vendorId, int page)
    {
        IQueryable<VendorPayment> query = _db.VendorPayments
            .Include(p => p.Vendor)
            .Where(p => !vendorId.HasValue || p.VendorId == vendorId)
            .OrderByDescending(p => p.Date)
            .ThenByDescending(p => p.Id);

        if (page > 0)
            query = query.Skip((page - 1) * PageSize).Take(PageSize);

        return await query.Select(p => new VendorPaymentDto
        {
            Id              = p.Id,
            ReferenceNumber = p.ReferenceNumber,
            Date            = p.Date,
            PaymentMethod   = p.PaymentMethod,
            BankName        = p.BankName,
            Amount          = p.Amount,
            Notes           = p.Notes,
            VendorId        = p.VendorId,
            VendorName      = p.Vendor.Name
        }).ToListAsync();
    }

    public Task<List<VendorPaymentDto>> GetAllAsync(int page = 0)                      => FetchAsync(null, page);
    public Task<List<VendorPaymentDto>> GetByVendorAsync(Guid vendorId, int page = 0)  => FetchAsync(vendorId, page);

    public async Task<VendorPaymentDto?> GetByIdAsync(Guid id)
    {
        var p = await _db.VendorPayments.Include(p => p.Vendor).FirstOrDefaultAsync(p => p.Id == id);
        if (p == null) return null;
        return new VendorPaymentDto
        {
            Id              = p.Id,
            ReferenceNumber = p.ReferenceNumber,
            Date            = p.Date,
            PaymentMethod   = p.PaymentMethod,
            BankName        = p.BankName,
            Amount          = p.Amount,
            Notes           = p.Notes,
            VendorId        = p.VendorId,
            VendorName      = p.Vendor.Name
        };
    }

    public async Task<VendorPaymentDto> CreateAsync(CreateVendorPaymentDto dto)
    {
        var count = await _db.VendorPayments.CountAsync() + 1;
        var payment = new VendorPayment
        {
            Id              = Guid.NewGuid(),
            ReferenceNumber = $"VPM-{DateTime.UtcNow:yyyyMMdd}-{count:D4}",
            Date            = dto.Date,
            PaymentMethod   = dto.PaymentMethod,
            BankName        = dto.PaymentMethod == Domain.Enums.PaymentMethod.BankTransfer ? dto.BankName : null,
            Amount          = dto.Amount,
            Notes           = dto.Notes,
            VendorId        = dto.VendorId
        };
        _db.VendorPayments.Add(payment);
        await _db.SaveChangesAsync();

        var vendor = await _db.Vendors.FindAsync(dto.VendorId);
        return new VendorPaymentDto
        {
            Id              = payment.Id,
            ReferenceNumber = payment.ReferenceNumber,
            Date            = payment.Date,
            PaymentMethod   = payment.PaymentMethod,
            BankName        = payment.BankName,
            Amount          = payment.Amount,
            Notes           = payment.Notes,
            VendorId        = payment.VendorId,
            VendorName      = vendor?.Name ?? string.Empty
        };
    }

    public async Task UpdateAsync(Guid id, CreateVendorPaymentDto dto)
    {
        var p = await _db.VendorPayments.FindAsync(id);
        if (p == null) return;
        p.Date          = dto.Date;
        p.PaymentMethod = dto.PaymentMethod;
        p.BankName      = dto.PaymentMethod == Domain.Enums.PaymentMethod.BankTransfer ? dto.BankName : null;
        p.Amount        = dto.Amount;
        p.Notes         = dto.Notes;
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var p = await _db.VendorPayments.FindAsync(id);
        if (p != null) { _db.VendorPayments.Remove(p); await _db.SaveChangesAsync(); }
    }
}
