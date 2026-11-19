using InvoiceMS.Application.DTOs.EquipmentCompanyPayment;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class EquipmentCompanyPaymentService : IEquipmentCompanyPaymentService
{
    private readonly AppDbContext _db;

    public EquipmentCompanyPaymentService(AppDbContext db) => _db = db;

    private const int PageSize = 20;

    private IQueryable<EquipmentCompanyPayment> FilteredQuery(Guid? companyId) =>
        companyId.HasValue
            ? _db.EquipmentCompanyPayments.Where(p => p.EquipmentCompanyId == companyId.Value)
            : _db.EquipmentCompanyPayments;

    public Task<int> CountAsync(Guid? companyId = null) => FilteredQuery(companyId).CountAsync();
    public async Task<decimal> SumAmountAsync(Guid? companyId = null) =>
        await FilteredQuery(companyId).SumAsync(p => (decimal?)p.Amount) ?? 0m;

    private async Task<List<EquipmentCompanyPaymentDto>> FetchAsync(Guid? companyId, int page)
    {
        IQueryable<EquipmentCompanyPayment> query = _db.EquipmentCompanyPayments
            .Include(p => p.EquipmentCompany)
            .Where(p => !companyId.HasValue || p.EquipmentCompanyId == companyId)
            .OrderByDescending(p => p.Date)
            .ThenByDescending(p => p.Id);

        if (page > 0)
            query = query.Skip((page - 1) * PageSize).Take(PageSize);

        return await query.Select(p => new EquipmentCompanyPaymentDto
        {
            Id                  = p.Id,
            ReferenceNumber     = p.ReferenceNumber,
            Date                = p.Date,
            PaymentMethod       = p.PaymentMethod,
            BankName            = p.BankName,
            Amount              = p.Amount,
            Notes               = p.Notes,
            EquipmentCompanyId  = p.EquipmentCompanyId,
            EquipmentCompanyName = p.EquipmentCompany.Name
        }).ToListAsync();
    }

    public Task<List<EquipmentCompanyPaymentDto>> GetAllAsync(int page = 0)                         => FetchAsync(null, page);
    public Task<List<EquipmentCompanyPaymentDto>> GetByCompanyAsync(Guid companyId, int page = 0)   => FetchAsync(companyId, page);

    public async Task<EquipmentCompanyPaymentDto?> GetByIdAsync(Guid id)
    {
        var p = await _db.EquipmentCompanyPayments.Include(p => p.EquipmentCompany).FirstOrDefaultAsync(p => p.Id == id);
        if (p == null) return null;
        return new EquipmentCompanyPaymentDto
        {
            Id                  = p.Id,
            ReferenceNumber     = p.ReferenceNumber,
            Date                = p.Date,
            PaymentMethod       = p.PaymentMethod,
            BankName            = p.BankName,
            Amount              = p.Amount,
            Notes               = p.Notes,
            EquipmentCompanyId  = p.EquipmentCompanyId,
            EquipmentCompanyName = p.EquipmentCompany.Name
        };
    }

    public async Task<EquipmentCompanyPaymentDto> CreateAsync(CreateEquipmentCompanyPaymentDto dto)
    {
        var count = await _db.EquipmentCompanyPayments.CountAsync() + 1;
        var payment = new EquipmentCompanyPayment
        {
            Id                 = Guid.NewGuid(),
            ReferenceNumber    = $"ECM-{DateTime.UtcNow:yyyyMMdd}-{count:D4}",
            Date               = dto.Date,
            PaymentMethod      = dto.PaymentMethod,
            BankName           = dto.PaymentMethod == Domain.Enums.PaymentMethod.BankTransfer ? dto.BankName : null,
            Amount             = dto.Amount,
            Notes              = dto.Notes,
            EquipmentCompanyId = dto.EquipmentCompanyId
        };
        _db.EquipmentCompanyPayments.Add(payment);
        await _db.SaveChangesAsync();

        var company = await _db.EquipmentCompanies.FindAsync(dto.EquipmentCompanyId);
        return new EquipmentCompanyPaymentDto
        {
            Id                  = payment.Id,
            ReferenceNumber     = payment.ReferenceNumber,
            Date                = payment.Date,
            PaymentMethod       = payment.PaymentMethod,
            BankName            = payment.BankName,
            Amount              = payment.Amount,
            Notes               = payment.Notes,
            EquipmentCompanyId  = payment.EquipmentCompanyId,
            EquipmentCompanyName = company?.Name ?? string.Empty
        };
    }

    public async Task UpdateAsync(Guid id, CreateEquipmentCompanyPaymentDto dto)
    {
        var p = await _db.EquipmentCompanyPayments.FindAsync(id);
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
        var p = await _db.EquipmentCompanyPayments.FindAsync(id);
        if (p != null) { _db.EquipmentCompanyPayments.Remove(p); await _db.SaveChangesAsync(); }
    }
}
