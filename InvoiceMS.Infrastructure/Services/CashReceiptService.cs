using InvoiceMS.Application.DTOs.CashReceipt;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class CashReceiptService : ICashReceiptService
{
    private readonly AppDbContext _db;

    public CashReceiptService(AppDbContext db) => _db = db;

    public async Task<List<CashReceiptDto>> GetAllAsync()
    {
        return await _db.CashReceipts
            .Include(r => r.Customer)
            .OrderBy(r => r.Date)
            .Select(r => new CashReceiptDto
            {
                Id              = r.Id,
                ReferenceNumber = r.ReferenceNumber,
                Date            = r.Date,
                PaymentMethod   = r.PaymentMethod,
                BankName        = r.BankName,
                Amount          = r.Amount,
                Notes           = r.Notes,
                CustomerId      = r.CustomerId,
                CustomerName    = r.Customer.Name
            })
            .ToListAsync();
    }

    public async Task<List<CashReceiptDto>> GetByCustomerAsync(Guid customerId)
    {
        return await _db.CashReceipts
            .Include(r => r.Customer)
            .Where(r => r.CustomerId == customerId)
            .OrderBy(r => r.Date)
            .Select(r => new CashReceiptDto
            {
                Id              = r.Id,
                ReferenceNumber = r.ReferenceNumber,
                Date            = r.Date,
                PaymentMethod   = r.PaymentMethod,
                BankName        = r.BankName,
                Amount          = r.Amount,
                Notes           = r.Notes,
                CustomerId      = r.CustomerId,
                CustomerName    = r.Customer.Name
            })
            .ToListAsync();
    }

    public async Task<CashReceiptDto?> GetByIdAsync(Guid id)
    {
        var r = await _db.CashReceipts.Include(r => r.Customer).FirstOrDefaultAsync(r => r.Id == id);
        if (r == null) return null;
        return new CashReceiptDto
        {
            Id              = r.Id,
            ReferenceNumber = r.ReferenceNumber,
            Date            = r.Date,
            PaymentMethod   = r.PaymentMethod,
            BankName        = r.BankName,
            Amount          = r.Amount,
            Notes           = r.Notes,
            CustomerId      = r.CustomerId,
            CustomerName    = r.Customer.Name
        };
    }

    public async Task<CashReceiptDto> CreateAsync(CreateCashReceiptDto dto)
    {
        var count = await _db.CashReceipts.CountAsync() + 1;
        var receipt = new CashReceipt
        {
            Id              = Guid.NewGuid(),
            ReferenceNumber = $"RCP-{DateTime.UtcNow:yyyyMMdd}-{count:D4}",
            Date            = dto.Date,
            PaymentMethod   = dto.PaymentMethod,
            BankName        = dto.PaymentMethod == Domain.Enums.PaymentMethod.BankTransfer ? dto.BankName : null,
            Amount          = dto.Amount,
            Notes           = dto.Notes,
            CustomerId      = dto.CustomerId
        };
        _db.CashReceipts.Add(receipt);
        await _db.SaveChangesAsync();

        var customer = await _db.Customers.FindAsync(dto.CustomerId);
        return new CashReceiptDto
        {
            Id              = receipt.Id,
            ReferenceNumber = receipt.ReferenceNumber,
            Date            = receipt.Date,
            PaymentMethod   = receipt.PaymentMethod,
            BankName        = receipt.BankName,
            Amount          = receipt.Amount,
            Notes           = receipt.Notes,
            CustomerId      = receipt.CustomerId,
            CustomerName    = customer?.Name ?? string.Empty
        };
    }

    public async Task DeleteAsync(Guid id)
    {
        var r = await _db.CashReceipts.FindAsync(id);
        if (r != null) { _db.CashReceipts.Remove(r); await _db.SaveChangesAsync(); }
    }
}
