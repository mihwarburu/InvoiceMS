using InvoiceMS.Application.DTOs.Customer;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class CustomerService : ICustomerService
{
    private readonly AppDbContext _db;

    public CustomerService(AppDbContext db) => _db = db;

    public async Task<List<CustomerDto>> GetAllAsync(string? search = null)
    {
        var query = _db.Customers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Name.Contains(search) || c.TaxId.Contains(search) || c.TaxNumber.Contains(search));

        return await query.OrderBy(c => c.Name).Select(c => Map(c)).ToListAsync();
    }

    public async Task<CustomerDto?> GetByIdAsync(Guid id)
    {
        var c = await _db.Customers.FindAsync(id);
        return c == null ? null : Map(c);
    }

    public async Task CreateAsync(CreateCustomerDto dto)
    {
        _db.Customers.Add(new Customer
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            TaxId = dto.TaxId ?? string.Empty,
            TaxNumber = dto.TaxNumber ?? string.Empty,
            ContactInfo = dto.ContactInfo ?? string.Empty,
            Address = dto.Address ?? string.Empty,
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
            IsActive = true
        });
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(EditCustomerDto dto)
    {
        var c = await _db.Customers.FindAsync(dto.Id);
        if (c == null) return;

        c.Name = dto.Name;
        c.TaxId = dto.TaxId ?? string.Empty;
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

        await _db.SaveChangesAsync();
    }

    public async Task ToggleActiveAsync(Guid id)
    {
        var c = await _db.Customers.FindAsync(id);
        if (c == null) return;
        c.IsActive = !c.IsActive;
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var c = await _db.Customers.FindAsync(id);
        if (c == null) return;
        _db.Customers.Remove(c);
        await _db.SaveChangesAsync();
    }

    public async Task SetOpeningBalanceAsync(Guid id, decimal amount)
    {
        var c = await _db.Customers.FindAsync(id);
        if (c == null) return;
        c.OpeningBalance = amount;
        await _db.SaveChangesAsync();
    }

    private static CustomerDto Map(Customer c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        TaxId = c.TaxId,
        TaxNumber = c.TaxNumber,
        ContactInfo = c.ContactInfo,
        Address = c.Address,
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
        OpeningBalance = c.OpeningBalance
    };
}
