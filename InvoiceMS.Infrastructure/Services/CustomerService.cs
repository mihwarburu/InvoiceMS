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

    public async Task UpdateAsync(EditCustomerDto dto)
    {
        var c = await _db.Customers.FindAsync(dto.Id);
        if (c == null) return;

        c.Name = dto.Name;
        c.TaxId = dto.TaxId;
        c.TaxNumber = dto.TaxNumber;
        c.ContactInfo = dto.ContactInfo;
        c.Address = dto.Address;
        c.AddressCountry = dto.AddressCountry;
        c.AddressState = dto.AddressState;
        c.AddressDistrict = dto.AddressDistrict;
        c.AddressStreet = dto.AddressStreet;
        c.AddressPostalCode = dto.AddressPostalCode;
        c.ShippingCountry = dto.ShippingCountry;
        c.ShippingState = dto.ShippingState;
        c.ShippingDistrict = dto.ShippingDistrict;
        c.ShippingStreet = dto.ShippingStreet;
        c.ShippingPostalCode = dto.ShippingPostalCode;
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
