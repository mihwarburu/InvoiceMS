using InvoiceMS.Application.DTOs.EquipmentCompany;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class EquipmentCompanyService : IEquipmentCompanyService
{
    private readonly AppDbContext _db;
    public EquipmentCompanyService(AppDbContext db) => _db = db;

    public async Task<List<EquipmentCompanyDto>> GetAllAsync(string? search = null)
    {
        var query = _db.EquipmentCompanies.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Name.Contains(search) || c.TradeName.Contains(search) || c.TaxId.Contains(search));
        return await query.OrderBy(c => c.Name).Select(c => Map(c)).ToListAsync();
    }

    public async Task<EquipmentCompanyDto?> GetByIdAsync(Guid id)
    {
        var c = await _db.EquipmentCompanies.FindAsync(id);
        return c == null ? null : Map(c);
    }

    public async Task<Guid> CreateAsync(CreateEquipmentCompanyDto dto)
    {
        var id = Guid.NewGuid();
        _db.EquipmentCompanies.Add(new EquipmentCompany
        {
            Id                   = id,
            Name                 = dto.Name,
            TradeName            = dto.TradeName,
            TaxId                = dto.TaxId,
            MonthlyContractValue = dto.MonthlyContractValue,
            MonthlyHours         = dto.MonthlyHours,
            HourlyRate           = dto.MonthlyHours > 0 ? dto.MonthlyContractValue / dto.MonthlyHours : 0,
            ContractStartDate    = dto.ContractStartDate,
            PreviousBalance      = dto.PreviousBalance,
            Notes                = dto.Notes,
            IsActive             = true,
        });
        await _db.SaveChangesAsync();
        return id;
    }

    public async Task UpdateAsync(EditEquipmentCompanyDto dto)
    {
        var c = await _db.EquipmentCompanies.FindAsync(dto.Id);
        if (c == null) return;
        c.Name                 = dto.Name;
        c.TradeName            = dto.TradeName;
        c.TaxId                = dto.TaxId;
        c.MonthlyContractValue = dto.MonthlyContractValue;
        c.MonthlyHours         = dto.MonthlyHours;
        c.HourlyRate           = dto.MonthlyHours > 0 ? dto.MonthlyContractValue / dto.MonthlyHours : 0;
        c.ContractStartDate    = dto.ContractStartDate;
        c.PreviousBalance      = dto.PreviousBalance;
        c.Notes                = dto.Notes;
        c.IsActive             = dto.IsActive;
        await _db.SaveChangesAsync();
    }

    public async Task ToggleActiveAsync(Guid id)
    {
        var c = await _db.EquipmentCompanies.FindAsync(id);
        if (c == null) return;
        c.IsActive = !c.IsActive;
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var c = await _db.EquipmentCompanies.FindAsync(id);
        if (c == null) return;
        _db.EquipmentCompanies.Remove(c);
        await _db.SaveChangesAsync();
    }

    public async Task SetOpeningBalanceAsync(Guid id, decimal balance)
    {
        var c = await _db.EquipmentCompanies.FindAsync(id);
        if (c == null) return;
        c.PreviousBalance = balance;
        await _db.SaveChangesAsync();
    }

    public async Task SetTaxModeAsync(Guid id, bool useAfterTax)
    {
        var c = await _db.EquipmentCompanies.FindAsync(id);
        if (c == null) return;
        c.UseAfterTax = useAfterTax;
        await _db.SaveChangesAsync();
    }

    private static EquipmentCompanyDto Map(EquipmentCompany c) => new()
    {
        Id                   = c.Id,
        Name                 = c.Name,
        TradeName            = c.TradeName,
        TaxId                = c.TaxId,
        MonthlyContractValue = c.MonthlyContractValue,
        MonthlyHours         = c.MonthlyHours,
        HourlyRate           = c.HourlyRate,
        ContractStartDate    = c.ContractStartDate,
        PreviousBalance      = c.PreviousBalance,
        IsActive             = c.IsActive,
        UseAfterTax          = c.UseAfterTax,
        Notes                = c.Notes,
    };
}
