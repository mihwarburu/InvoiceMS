using InvoiceMS.Application.DTOs.FixedAssets;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class FixedAssetService : IFixedAssetService
{
    private const int DepreciationMonths = 60;

    private readonly AppDbContext _db;

    public FixedAssetService(AppDbContext db) => _db = db;

    public async Task<List<FixedAssetDto>> GetAllAsync()
    {
        var assets = await _db.FixedAssets.OrderByDescending(a => a.PurchaseDate).ToListAsync();
        return assets.Select(Map).ToList();
    }

    public async Task<FixedAssetDto?> GetAsync(Guid id)
    {
        var asset = await _db.FixedAssets.FindAsync(id);
        return asset == null ? null : Map(asset);
    }

    public async Task<List<DepreciationScheduleRow>> GetScheduleAsync(Guid id)
    {
        var asset = await _db.FixedAssets.FindAsync(id);
        if (asset == null) return [];

        var monthly    = Math.Round(asset.PurchasePrice / DepreciationMonths, 2);
        var schedule   = new List<DepreciationScheduleRow>();
        decimal accumulated = 0;

        for (int i = 1; i <= DepreciationMonths; i++)
        {
            var dep    = i < DepreciationMonths ? monthly : asset.PurchasePrice - accumulated;
            accumulated += dep;
            schedule.Add(new DepreciationScheduleRow
            {
                MonthNumber  = i,
                PeriodDate   = asset.PurchaseDate.AddMonths(i),
                Depreciation = dep,
                Accumulated  = accumulated,
                BookValue    = asset.PurchasePrice - accumulated
            });
        }

        return schedule;
    }

    public async Task<Guid> CreateAsync(SaveFixedAssetDto dto, string userId)
    {
        var asset = new FixedAsset
        {
            Id              = Guid.NewGuid(),
            Name            = dto.Name.Trim(),
            PurchasePrice   = dto.PurchasePrice,
            PurchaseDate    = dto.PurchaseDate.Date,
            Category        = dto.Category,
            CreatedByUserId = userId,
            CreatedAt       = DateTime.UtcNow
        };
        _db.FixedAssets.Add(asset);
        await _db.SaveChangesAsync();
        return asset.Id;
    }

    public async Task DeleteAsync(Guid id)
    {
        var asset = await _db.FixedAssets.FindAsync(id);
        if (asset != null)
        {
            _db.FixedAssets.Remove(asset);
            await _db.SaveChangesAsync();
        }
    }

    private static FixedAssetDto Map(FixedAsset a)
    {
        var monthly      = Math.Round(a.PurchasePrice / DepreciationMonths, 2);
        var today        = DateTime.Today;
        var months       = Math.Min(
            ((today.Year - a.PurchaseDate.Year) * 12) + (today.Month - a.PurchaseDate.Month),
            DepreciationMonths);
        months           = Math.Max(months, 0);
        var accumulated  = Math.Min(monthly * months, a.PurchasePrice);
        var bookValue    = a.PurchasePrice - accumulated;

        return new FixedAssetDto
        {
            Id                      = a.Id,
            Name                    = a.Name,
            PurchasePrice           = a.PurchasePrice,
            PurchaseDate            = a.PurchaseDate,
            Category                = a.Category,
            MonthlyDepreciation     = monthly,
            AccumulatedDepreciation = accumulated,
            BookValue               = bookValue,
            MonthsElapsed           = months,
            IsFullyDepreciated      = months >= DepreciationMonths
        };
    }
}
