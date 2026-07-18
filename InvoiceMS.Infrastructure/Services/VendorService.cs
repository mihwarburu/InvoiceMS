using InvoiceMS.Application.DTOs.Vendor;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class VendorService : IVendorService
{
    private readonly AppDbContext _db;

    public VendorService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<VendorDto>> GetAllAsync(string? search = null)
    {
        var query = _db.Vendors.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(v => v.Name.Contains(search) || v.TaxId.Contains(search));

        return await query
            .OrderBy(v => v.Name)
            .Select(v => new VendorDto
            {
                Id = v.Id,
                Name = v.Name,
                TaxId = v.TaxId,
                ContactInfo = v.ContactInfo,
                Address = v.Address,
                IsActive = v.IsActive,
                OpeningBalance = v.OpeningBalance
            }).ToListAsync();
    }

    public async Task<VendorDto?> GetByIdAsync(Guid id)
    {
        var v = await _db.Vendors.FindAsync(id);
        if (v == null) return null;

        return new VendorDto
        {
            Id = v.Id,
            Name = v.Name,
            TaxId = v.TaxId,
            ContactInfo = v.ContactInfo,
            Address = v.Address,
            IsActive = v.IsActive,
            OpeningBalance = v.OpeningBalance
        };
    }

    public async Task CreateAsync(CreateVendorDto dto)
    {
        var vendor = new Vendor
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            TaxId = dto.TaxId,
            ContactInfo = dto.ContactInfo,
            Address = dto.Address,
            IsActive = true
        };

        _db.Vendors.Add(vendor);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(EditVendorDto dto)
    {
        var vendor = await _db.Vendors.FindAsync(dto.Id);
        if (vendor == null) return;

        vendor.Name = dto.Name;
        vendor.TaxId = dto.TaxId;
        vendor.ContactInfo = dto.ContactInfo;
        vendor.Address = dto.Address;

        await _db.SaveChangesAsync();
    }

    public async Task ToggleActiveAsync(Guid id)
    {
        var vendor = await _db.Vendors.FindAsync(id);
        if (vendor == null) return;

        vendor.IsActive = !vendor.IsActive;
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var vendor = await _db.Vendors.FindAsync(id);
        if (vendor == null) return;
        _db.Vendors.Remove(vendor);
        await _db.SaveChangesAsync();
    }

    public async Task SetOpeningBalanceAsync(Guid id, decimal amount)
    {
        var vendor = await _db.Vendors.FindAsync(id);
        if (vendor == null) return;
        vendor.OpeningBalance = amount;
        await _db.SaveChangesAsync();
    }
}