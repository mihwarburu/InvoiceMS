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

    private const int ReceiptPageSize = 20;

    private IQueryable<CashReceipt> FilteredQuery(Guid? customerId) =>
        customerId.HasValue
            ? _db.CashReceipts.Where(r => r.CustomerId == customerId.Value)
            : _db.CashReceipts;

    public Task<int> CountAsync(Guid? customerId = null) => FilteredQuery(customerId).CountAsync();
    public async Task<decimal> SumAmountAsync(Guid? customerId = null) =>
        await FilteredQuery(customerId).SumAsync(r => (decimal?)r.Amount) ?? 0m;

    private async Task<List<CashReceiptDto>> FetchAsync(Guid? customerId, int page)
    {
        IQueryable<CashReceipt> query = _db.CashReceipts
            .Include(r => r.Customer)
            .Where(r => !customerId.HasValue || r.CustomerId == customerId)
            .OrderByDescending(r => r.Date)
            .ThenByDescending(r => r.Id);

        if (page > 0)
            query = query.Skip((page - 1) * ReceiptPageSize).Take(ReceiptPageSize);

        return await query.Select(r => new CashReceiptDto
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
        }).ToListAsync();
    }

    public Task<List<CashReceiptDto>> GetAllAsync(int page = 0)                        => FetchAsync(null, page);
    public Task<List<CashReceiptDto>> GetByCustomerAsync(Guid customerId, int page = 0) => FetchAsync(customerId, page);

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

    public async Task UpdateAsync(Guid id, CreateCashReceiptDto dto)
    {
        var r = await _db.CashReceipts.FindAsync(id);
        if (r == null) return;
        r.Date          = dto.Date;
        r.PaymentMethod = dto.PaymentMethod;
        r.BankName      = dto.PaymentMethod == Domain.Enums.PaymentMethod.BankTransfer ? dto.BankName : null;
        r.Amount        = dto.Amount;
        r.Notes         = dto.Notes;
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var r = await _db.CashReceipts.FindAsync(id);
        if (r != null) { _db.CashReceipts.Remove(r); await _db.SaveChangesAsync(); }
    }
}
