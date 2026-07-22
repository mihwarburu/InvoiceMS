using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Domain.Enums;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class PricingService : IPricingService
{
    private readonly AppDbContext _db;

    public PricingService(AppDbContext db) => _db = db;

    public async Task<Dictionary<(Guid CustomerId, MaterialType MaterialType), decimal>> GetAllAsync()
    {
        var rows = await _db.CustomerMaterialPrices.ToListAsync();
        return rows.ToDictionary(r => (r.CustomerId, r.MaterialType), r => r.SalePrice);
    }

    public async Task SaveAllAsync(List<(Guid CustomerId, MaterialType MaterialType, decimal Price)> entries)
    {
        foreach (var (customerId, materialType, price) in entries)
        {
            var existing = await _db.CustomerMaterialPrices
                .FirstOrDefaultAsync(p => p.CustomerId == customerId && p.MaterialType == materialType);

            if (existing == null)
            {
                _db.CustomerMaterialPrices.Add(new CustomerMaterialPrice
                {
                    Id           = Guid.NewGuid(),
                    CustomerId   = customerId,
                    MaterialType = materialType,
                    SalePrice    = price
                });
            }
            else
            {
                existing.SalePrice = price;
            }
        }

        await _db.SaveChangesAsync();
    }
}
