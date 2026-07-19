using InvoiceMS.Application.DTOs.Vendor;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class VendorService : IVendorService
{
    private readonly AppDbContext _db;

    public VendorService(AppDbContext db) => _db = db;

    public async Task<List<VendorDto>> GetAllAsync(string? search = null)
    {
        var query = _db.Vendors.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(v => v.Name.Contains(search) || v.TaxId.Contains(search) || v.TaxNumber.Contains(search));

        return await query.OrderBy(v => v.Name).Select(v => Map(v)).ToListAsync();
    }

    public async Task<VendorDto?> GetByIdAsync(Guid id)
    {
        var v = await _db.Vendors.FindAsync(id);
        return v == null ? null : Map(v);
    }

    public async Task CreateAsync(CreateVendorDto dto)
    {
        _db.Vendors.Add(new Vendor
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            TaxId = dto.TaxId,
            TaxNumber = dto.TaxNumber,
            ContactInfo = dto.ContactInfo,
            Address = dto.Address,
            AddressCountry = dto.AddressCountry,
            AddressState = dto.AddressState,
            AddressDistrict = dto.AddressDistrict,
            AddressStreet = dto.AddressStreet,
            AddressPostalCode = dto.AddressPostalCode,
            ShippingCountry = dto.ShippingCountry,
            ShippingState = dto.ShippingState,
            ShippingDistrict = dto.ShippingDistrict,
            ShippingStreet = dto.ShippingStreet,
            ShippingPostalCode = dto.ShippingPostalCode,
            AttachmentPath = dto.AttachmentPath,
            IsActive = true
        });
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(EditVendorDto dto)
    {
        var v = await _db.Vendors.FindAsync(dto.Id);
        if (v == null) return;

        v.Name = dto.Name;
        v.TaxId = dto.TaxId;
        v.TaxNumber = dto.TaxNumber;
        v.ContactInfo = dto.ContactInfo;
        v.Address = dto.Address;
        v.AddressCountry = dto.AddressCountry;
        v.AddressState = dto.AddressState;
        v.AddressDistrict = dto.AddressDistrict;
        v.AddressStreet = dto.AddressStreet;
        v.AddressPostalCode = dto.AddressPostalCode;
        v.ShippingCountry = dto.ShippingCountry;
        v.ShippingState = dto.ShippingState;
        v.ShippingDistrict = dto.ShippingDistrict;
        v.ShippingStreet = dto.ShippingStreet;
        v.ShippingPostalCode = dto.ShippingPostalCode;
        if (!string.IsNullOrEmpty(dto.AttachmentPath))
            v.AttachmentPath = dto.AttachmentPath;

        await _db.SaveChangesAsync();
    }

    public async Task ToggleActiveAsync(Guid id)
    {
        var v = await _db.Vendors.FindAsync(id);
        if (v == null) return;
        v.IsActive = !v.IsActive;
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var v = await _db.Vendors.FindAsync(id);
        if (v == null) return;
        _db.Vendors.Remove(v);
        await _db.SaveChangesAsync();
    }

    public async Task SetOpeningBalanceAsync(Guid id, decimal amount)
    {
        var v = await _db.Vendors.FindAsync(id);
        if (v == null) return;
        v.OpeningBalance = amount;
        await _db.SaveChangesAsync();
    }

    private static VendorDto Map(Vendor v) => new()
    {
        Id = v.Id,
        Name = v.Name,
        TaxId = v.TaxId,
        TaxNumber = v.TaxNumber,
        ContactInfo = v.ContactInfo,
        Address = v.Address,
        AddressCountry = v.AddressCountry,
        AddressState = v.AddressState,
        AddressDistrict = v.AddressDistrict,
        AddressStreet = v.AddressStreet,
        AddressPostalCode = v.AddressPostalCode,
        ShippingCountry = v.ShippingCountry,
        ShippingState = v.ShippingState,
        ShippingDistrict = v.ShippingDistrict,
        ShippingStreet = v.ShippingStreet,
        ShippingPostalCode = v.ShippingPostalCode,
        AttachmentPath = v.AttachmentPath,
        IsActive = v.IsActive,
        OpeningBalance = v.OpeningBalance
    };
}
