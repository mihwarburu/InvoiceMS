using InvoiceMS.Application.DTOs.Carrier;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class CarrierService : ICarrierService
{
    private readonly AppDbContext _db;

    public CarrierService(AppDbContext db) => _db = db;

    public async Task<List<CarrierDto>> GetAllAsync(string? search = null)
    {
        var query = _db.Carriers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Name.Contains(search) || c.NationalId.Contains(search) || c.TaxNumber.Contains(search));

        return await query.OrderBy(c => c.Name).Select(c => Map(c)).ToListAsync();
    }

    public async Task<CarrierDto?> GetByIdAsync(Guid id)
    {
        var c = await _db.Carriers.FindAsync(id);
        return c == null ? null : Map(c);
    }

    public async Task<Guid> CreateAsync(CreateCarrierDto dto)
    {
        var id = Guid.NewGuid();
        _db.Carriers.Add(new Carrier
        {
            Id = id,
            Name = dto.Name,
            NationalId = dto.NationalId ?? string.Empty,
            TaxNumber = dto.TaxNumber ?? string.Empty,
            ContactInfo = dto.ContactInfo ?? string.Empty,
            AddressCountry = dto.AddressCountry ?? string.Empty,
            AddressState = dto.AddressState ?? string.Empty,
            AddressDistrict = dto.AddressDistrict ?? string.Empty,
            AddressStreet = dto.AddressStreet ?? string.Empty,
            AddressPostalCode = dto.AddressPostalCode ?? string.Empty,
            ShippingCountry = dto.ShippingCountry ?? string.Empty,
            ShippingState = dto.ShippingState ?? string.Empty,
            ShippingDistrict = dto.ShippingDistrict ?? string.Empty,
            ShippingStreet = dto.ShippingStreet ?? string.Empty,
            ShippingPostalCode = dto.ShippingPostalCode ?? string.Empty,
            AttachmentPath = dto.AttachmentPath ?? string.Empty,
            IsActive = true,
            VendorId = dto.VendorId == Guid.Empty ? null : dto.VendorId
        });
        await _db.SaveChangesAsync();
        return id;
    }

    public async Task UpdateAsync(EditCarrierDto dto)
    {
        var c = await _db.Carriers.FindAsync(dto.Id);
        if (c == null) return;

        c.Name = dto.Name;
        c.NationalId = dto.NationalId ?? string.Empty;
        c.TaxNumber = dto.TaxNumber ?? string.Empty;
        c.ContactInfo = dto.ContactInfo ?? string.Empty;
        c.AddressCountry = dto.AddressCountry ?? string.Empty;
        c.AddressState = dto.AddressState ?? string.Empty;
        c.AddressDistrict = dto.AddressDistrict ?? string.Empty;
        c.AddressStreet = dto.AddressStreet ?? string.Empty;
        c.AddressPostalCode = dto.AddressPostalCode ?? string.Empty;
        c.ShippingCountry = dto.ShippingCountry ?? string.Empty;
        c.ShippingState = dto.ShippingState ?? string.Empty;
        c.ShippingDistrict = dto.ShippingDistrict ?? string.Empty;
        c.ShippingStreet = dto.ShippingStreet ?? string.Empty;
        c.ShippingPostalCode = dto.ShippingPostalCode ?? string.Empty;
        if (!string.IsNullOrEmpty(dto.AttachmentPath))
            c.AttachmentPath = dto.AttachmentPath;
        c.VendorId = dto.VendorId == Guid.Empty ? null : dto.VendorId;

        await _db.SaveChangesAsync();
    }

    public async Task ToggleActiveAsync(Guid id)
    {
        var c = await _db.Carriers.FindAsync(id);
        if (c == null) return;
        c.IsActive = !c.IsActive;
        await _db.SaveChangesAsync();
        
    }

    public async Task DeleteAsync(Guid id)
    {
        var c = await _db.Carriers.FindAsync(id);
        if (c == null) return;
        _db.Carriers.Remove(c);
        await _db.SaveChangesAsync();
    }

    public async Task SetOpeningBalanceAsync(Guid id, decimal amount)
    {
        var c = await _db.Carriers.FindAsync(id);
        if (c == null) return;
        c.OpeningBalance = amount;
        await _db.SaveChangesAsync();
    }

    public async Task SetTaxModeAsync(Guid id, bool useAfterTax)
    {
        var c = await _db.Carriers.FindAsync(id);
        if (c == null) return;
        c.UseAfterTax = useAfterTax;
        await _db.SaveChangesAsync();
    }

    private static CarrierDto Map(Carrier c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        NationalId = c.NationalId,
        TaxNumber = c.TaxNumber,
        ContactInfo = c.ContactInfo,
        AddressCountry = c.AddressCountry,
        AddressState = c.AddressState,
        AddressDistrict = c.AddressDistrict,
        AddressStreet = c.AddressStreet,
        AddressPostalCode = c.AddressPostalCode,
        ShippingCountry = c.ShippingCountry,
        ShippingState = c.ShippingState,
        ShippingDistrict = c.ShippingDistrict,
        ShippingStreet = c.ShippingStreet,
        ShippingPostalCode = c.ShippingPostalCode,
        AttachmentPath = c.AttachmentPath,
        IsActive = c.IsActive,
        OpeningBalance = c.OpeningBalance,
        UseAfterTax = c.UseAfterTax,
        VendorId = c.VendorId
    };
}
