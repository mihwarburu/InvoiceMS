using System;
using InvoiceMS.Application.DTOs.Customer;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class CustomerService : ICustomerService
{
    private readonly AppDbContext _db;

    public CustomerService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<CustomerDto>> GetAllAsync(string? search = null)
    {
        var query = _db.Customers.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Name.Contains(search) || c.TaxId.Contains(search));

        return await query
            .OrderBy(c => c.Name)
            .Select(c => new CustomerDto
            {
                Id = c.Id,
                Name = c.Name,
                TaxId = c.TaxId,
                ContactInfo = c.ContactInfo,
                Address = c.Address,
                IsActive = c.IsActive,
                OpeningBalance = c.OpeningBalance
            }).ToListAsync();
    }

    public async Task<CustomerDto?> GetByIdAsync(Guid id)
    {
        var c = await _db.Customers.FindAsync(id);
        if (c == null) return null;

        return new CustomerDto
        {
            Id = c.Id,
            Name = c.Name,
            TaxId = c.TaxId,
            ContactInfo = c.ContactInfo,
            Address = c.Address,
            IsActive = c.IsActive,
            OpeningBalance = c.OpeningBalance
        };
    }

    public async Task CreateAsync(CreateCustomerDto dto)
    {
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            TaxId = dto.TaxId,
            ContactInfo = dto.ContactInfo,
            Address = dto.Address,
            IsActive = true
        };

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(EditCustomerDto dto)
    {
        var customer = await _db.Customers.FindAsync(dto.Id);
        if (customer == null) return;

        customer.Name = dto.Name;
        customer.TaxId = dto.TaxId;
        customer.ContactInfo = dto.ContactInfo;
        customer.Address = dto.Address;

        await _db.SaveChangesAsync();
    }

    public async Task ToggleActiveAsync(Guid id)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer == null) return;

        customer.IsActive = !customer.IsActive;
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer == null) return;
        _db.Customers.Remove(customer);
        await _db.SaveChangesAsync();
    }

    public async Task SetOpeningBalanceAsync(Guid id, decimal amount)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer == null) return;
        customer.OpeningBalance = amount;
        await _db.SaveChangesAsync();
    }
}
