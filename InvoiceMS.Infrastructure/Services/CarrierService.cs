using InvoiceMS.Application.DTOs.Carrier;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class CarrierService : ICarrierService
{
    private readonly AppDbContext _db;

    public CarrierService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<CarrierDto>> GetAllAsync(string? search = null)
    {
        var query = _db.Carriers.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Name.Contains(search) || c.NationalId.Contains(search));

        return await query
            .OrderBy(c => c.Name)
            .Select(c => new CarrierDto
            {
                Id = c.Id,
                Name = c.Name,
                NationalId = c.NationalId,
                ContactInfo = c.ContactInfo,
                IsActive = c.IsActive,
                OpeningBalance = c.OpeningBalance
            }).ToListAsync();
    }

    public async Task<CarrierDto?> GetByIdAsync(Guid id)
    {
        var c = await _db.Carriers.FindAsync(id);
        if (c == null) return null;

        return new CarrierDto
        {
            Id = c.Id,
            Name = c.Name,
            NationalId = c.NationalId,
            ContactInfo = c.ContactInfo,
            IsActive = c.IsActive,
            OpeningBalance = c.OpeningBalance
        };
    }

    public async Task CreateAsync(CreateCarrierDto dto)
    {
        var carrier = new Carrier
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            NationalId = dto.NationalId,
            ContactInfo = dto.ContactInfo,
            IsActive = true
        };

        _db.Carriers.Add(carrier);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(EditCarrierDto dto)
    {
        var carrier = await _db.Carriers.FindAsync(dto.Id);
        if (carrier == null) return;

        carrier.Name = dto.Name;
        carrier.NationalId = dto.NationalId;
        carrier.ContactInfo = dto.ContactInfo;

        await _db.SaveChangesAsync();
    }

    public async Task ToggleActiveAsync(Guid id)
    {
        var carrier = await _db.Carriers.FindAsync(id);
        if (carrier == null) return;

        carrier.IsActive = !carrier.IsActive;
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var carrier = await _db.Carriers.FindAsync(id);
        if (carrier == null) return;
        _db.Carriers.Remove(carrier);
        await _db.SaveChangesAsync();
    }

    public async Task SetOpeningBalanceAsync(Guid id, decimal amount)
    {
        var carrier = await _db.Carriers.FindAsync(id);
        if (carrier == null) return;
        carrier.OpeningBalance = amount;
        await _db.SaveChangesAsync();
    }
}
