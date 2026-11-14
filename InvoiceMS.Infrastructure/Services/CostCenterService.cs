using InvoiceMS.Application.DTOs.CostCenter;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class CostCenterService : ICostCenterService
{
    private readonly AppDbContext _db;
    public CostCenterService(AppDbContext db) => _db = db;

    public async Task<List<CostCenterDto>> GetAllAsync() =>
        await _db.CostCenters.OrderBy(c => c.Code)
            .Select(c => new CostCenterDto
            {
                Id       = c.Id,
                Code     = c.Code,
                NameAr   = c.NameAr,
                NameEn   = c.NameEn,
                IsActive = c.IsActive
            })
            .ToListAsync();

    public async Task<CostCenterDto?> GetByIdAsync(Guid id)
    {
        var c = await _db.CostCenters.FindAsync(id);
        return c == null ? null : new CostCenterDto
        {
            Id       = c.Id,
            Code     = c.Code,
            NameAr   = c.NameAr,
            NameEn   = c.NameEn,
            IsActive = c.IsActive
        };
    }

    public async Task<Guid> CreateAsync(SaveCostCenterDto dto)
    {
        var cc = new CostCenter
        {
            Id       = Guid.NewGuid(),
            Code     = dto.Code.Trim(),
            NameAr   = dto.NameAr.Trim(),
            NameEn   = dto.NameEn.Trim(),
            IsActive = dto.IsActive
        };
        _db.CostCenters.Add(cc);
        await _db.SaveChangesAsync();
        return cc.Id;
    }

    public async Task UpdateAsync(SaveCostCenterDto dto)
    {
        var cc = await _db.CostCenters.FindAsync(dto.Id);
        if (cc == null) return;
        cc.Code     = dto.Code.Trim();
        cc.NameAr   = dto.NameAr.Trim();
        cc.NameEn   = dto.NameEn.Trim();
        cc.IsActive = dto.IsActive;
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var cc = await _db.CostCenters.FindAsync(id);
        if (cc == null) return;
        _db.CostCenters.Remove(cc);
        await _db.SaveChangesAsync();
    }
}
