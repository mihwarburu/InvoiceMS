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

    public async Task<List<CarrierPaymentDto>> GetAllAsync()
    {
        return await _db.CarrierPayments
            .Include(p => p.Carrier)
            .OrderBy(p => p.Date)
            .Select(p => new CarrierPaymentDto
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
            })
            .ToListAsync();
    }

    public async Task<List<CarrierPaymentDto>> GetByCarrierAsync(Guid carrierId)
    {
        return await _db.CarrierPayments
            .Include(p => p.Carrier)
            .Where(p => p.CarrierId == carrierId)
            .OrderBy(p => p.Date)
            .Select(p => new CarrierPaymentDto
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
            })
            .ToListAsync();
    }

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
