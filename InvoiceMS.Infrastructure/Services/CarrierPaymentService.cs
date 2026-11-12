using InvoiceMS.Application.DTOs.CarrierPayment;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class CarrierPaymentService : ICarrierPaymentService
{
    private readonly AppDbContext _db;

    public CarrierPaymentService(AppDbContext db) => _db = db;

    private const int PageSize = 15;

    private IQueryable<CarrierPayment> FilteredQuery(Guid? carrierId) =>
        carrierId.HasValue
            ? _db.CarrierPayments.Where(p => p.CarrierId == carrierId.Value)
            : _db.CarrierPayments;

    public Task<int> CountAsync(Guid? carrierId = null) => FilteredQuery(carrierId).CountAsync();
    public async Task<decimal> SumAmountAsync(Guid? carrierId = null) =>
        await FilteredQuery(carrierId).SumAsync(p => (decimal?)p.Amount) ?? 0m;

    private async Task<List<CarrierPaymentDto>> FetchAsync(Guid? carrierId, int page)
    {
        IQueryable<CarrierPayment> query = _db.CarrierPayments
            .Include(p => p.Carrier)
            .Where(p => !carrierId.HasValue || p.CarrierId == carrierId)
            .OrderByDescending(p => p.Date)
            .ThenByDescending(p => p.Id);

        if (page > 0)
            query = query.Skip((page - 1) * PageSize).Take(PageSize);

        return await query.Select(p => new CarrierPaymentDto
        {
            Id              = p.Id,
            ReferenceNumber = p.ReferenceNumber,
            Date            = p.Date,
            PaymentMethod   = p.PaymentMethod,
            BankName        = p.BankName,
            Amount          = p.Amount,
            Notes           = p.Notes,
            CarrierId       = p.CarrierId,
            CarrierName     = p.Carrier.Name
        }).ToListAsync();
    }

    public Task<List<CarrierPaymentDto>> GetAllAsync(int page = 0)                       => FetchAsync(null, page);
    public Task<List<CarrierPaymentDto>> GetByCarrierAsync(Guid carrierId, int page = 0) => FetchAsync(carrierId, page);

    public async Task<CarrierPaymentDto?> GetByIdAsync(Guid id)
    {
        var p = await _db.CarrierPayments.Include(p => p.Carrier).FirstOrDefaultAsync(p => p.Id == id);
        if (p == null) return null;
        return new CarrierPaymentDto
        {
            Id              = p.Id,
            ReferenceNumber = p.ReferenceNumber,
            Date            = p.Date,
            PaymentMethod   = p.PaymentMethod,
            BankName        = p.BankName,
            Amount          = p.Amount,
            Notes           = p.Notes,
            CarrierId       = p.CarrierId,
            CarrierName     = p.Carrier.Name
        };
    }

    public async Task<CarrierPaymentDto> CreateAsync(CreateCarrierPaymentDto dto)
    {
        var count = await _db.CarrierPayments.CountAsync() + 1;
        var payment = new CarrierPayment
        {
            Id              = Guid.NewGuid(),
            ReferenceNumber = $"CPM-{DateTime.UtcNow:yyyyMMdd}-{count:D4}",
            Date            = dto.Date,
            PaymentMethod   = dto.PaymentMethod,
            BankName        = dto.PaymentMethod == Domain.Enums.PaymentMethod.BankTransfer ? dto.BankName : null,
            Amount          = dto.Amount,
            Notes           = dto.Notes,
            CarrierId       = dto.CarrierId
        };
        _db.CarrierPayments.Add(payment);
        await _db.SaveChangesAsync();

        var carrier = await _db.Carriers.FindAsync(dto.CarrierId);
        return new CarrierPaymentDto
        {
            Id              = payment.Id,
            ReferenceNumber = payment.ReferenceNumber,
            Date            = payment.Date,
            PaymentMethod   = payment.PaymentMethod,
            BankName        = payment.BankName,
            Amount          = payment.Amount,
            Notes           = payment.Notes,
            CarrierId       = payment.CarrierId,
            CarrierName     = carrier?.Name ?? string.Empty
        };
    }

    public async Task DeleteAsync(Guid id)
    {
        var p = await _db.CarrierPayments.FindAsync(id);
        if (p != null) { _db.CarrierPayments.Remove(p); await _db.SaveChangesAsync(); }
    }
}
