using InvoiceMS.Application.DTOs.FixedAssets;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Domain.Enums;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class FixedAssetService : IFixedAssetService
{
    private readonly AppDbContext          _db;
    private readonly ISystemSettingsService _settings;

    public FixedAssetService(AppDbContext db, ISystemSettingsService settings)
    {
        _db       = db;
        _settings = settings;
    }

    // ── Category → account code mapping ─────────────────────────────────────

    private static string CategoryAccountCode(FixedAssetCategory cat) => cat switch
    {
        FixedAssetCategory.Furniture => "1201",
        FixedAssetCategory.Vehicle   => "1202",
        FixedAssetCategory.Equipment => "1206",
        FixedAssetCategory.Building  => "1207",
        FixedAssetCategory.Land      => "1208",
        FixedAssetCategory.Computer  => "1205",
        _                            => "1206"
    };

    // ── Public API ────────────────────────────────────────────────────────────

    public async Task<List<FixedAssetDto>> GetAllAsync()
    {
        var cfg    = await _settings.GetAsync();
        var assets = await _db.FixedAssets
            .OrderByDescending(a => a.PurchaseDate)
            .ToListAsync();
        return assets.Select(a => Map(a, cfg.DepreciationMonths)).ToList();
    }

    public async Task<FixedAssetDto?> GetAsync(Guid id)
    {
        var cfg   = await _settings.GetAsync();
        var asset = await _db.FixedAssets.FindAsync(id);
        return asset == null ? null : Map(asset, cfg.DepreciationMonths);
    }

    public async Task<List<DepreciationScheduleRow>> GetScheduleAsync(Guid id)
    {
        var asset = await _db.FixedAssets.FindAsync(id);
        if (asset == null) return [];

        var posted = await _db.FixedAssetDepreciations
            .Where(d => d.FixedAssetId == id)
            .ToDictionaryAsync(d => (d.PeriodYear, d.PeriodMonth));

        var cfg      = await _settings.GetAsync();
        var totalMonths = cfg.DepreciationMonths;
        var monthly  = Math.Round(asset.PurchasePrice / totalMonths, 2);
        var schedule = new List<DepreciationScheduleRow>();
        decimal accumulated = 0;

        for (int i = 1; i <= totalMonths; i++)
        {
            var periodDate = asset.PurchaseDate.AddMonths(i);
            var dep        = i < totalMonths ? monthly : asset.PurchasePrice - accumulated;
            accumulated   += dep;

            posted.TryGetValue((periodDate.Year, periodDate.Month), out var entry);

            schedule.Add(new DepreciationScheduleRow
            {
                MonthNumber    = i,
                PeriodDate     = periodDate,
                Depreciation   = dep,
                Accumulated    = accumulated,
                BookValue      = asset.PurchasePrice - accumulated,
                IsPosted       = entry != null,
                JournalEntryId = entry?.JournalEntryId
            });
        }

        return schedule;
    }

    public async Task<Guid> CreateAsync(SaveFixedAssetDto dto, string userId)
    {
        // Resolve the fixed asset account from category
        var assetAccountCode = CategoryAccountCode(dto.Category);
        var assetAccount     = await _db.AccountNodes.FirstOrDefaultAsync(a => a.Code == assetAccountCode);

        var asset = new FixedAsset
        {
            Id              = Guid.NewGuid(),
            Name            = dto.Name.Trim(),
            PurchasePrice   = dto.PurchasePrice,
            PurchaseDate    = dto.PurchaseDate.Date,
            Category        = dto.Category,
            AssetAccountId  = assetAccount?.Id,
            CreditAccountId = dto.CreditAccountId,
            CreatedByUserId = userId,
            CreatedAt       = DateTime.UtcNow
        };

        _db.FixedAssets.Add(asset);

        // Post registration journal entry if both accounts are known
        if (assetAccount != null && dto.CreditAccountId.HasValue)
        {
            var entryNumber = await NextEntryNumberAsync();
            var entry = new JournalEntry
            {
                Id              = Guid.NewGuid(),
                EntryNumber     = entryNumber,
                Date            = asset.PurchaseDate,
                DescriptionAr   = $"تسجيل أصل ثابت: {asset.Name}",
                DescriptionEn   = $"Fixed Asset Registration: {asset.Name}",
                Source          = "FixedAsset",
                CreatedByUserId = userId,
                CreatedAt       = DateTime.UtcNow,
                Lines           =
                [
                    new JournalEntryLine { Id = Guid.NewGuid(), AccountNodeId = assetAccount.Id,         Debit = dto.PurchasePrice, Credit = 0 },
                    new JournalEntryLine { Id = Guid.NewGuid(), AccountNodeId = dto.CreditAccountId.Value, Debit = 0, Credit = dto.PurchasePrice }
                ]
            };
            _db.JournalEntries.Add(entry);
            asset.RegistrationJournalEntryId = entry.Id;
        }

        await _db.SaveChangesAsync();
        return asset.Id;
    }

    public async Task PostDepreciationAsync(Guid assetId, int year, int month, string userId)
    {
        var asset = await _db.FixedAssets.FindAsync(assetId)
            ?? throw new InvalidOperationException("Asset not found");

        var alreadyPosted = await _db.FixedAssetDepreciations
            .AnyAsync(d => d.FixedAssetId == assetId && d.PeriodYear == year && d.PeriodMonth == month);
        if (alreadyPosted) return;

        // Find depreciation expense (5006) and accumulated depreciation (1290) accounts
        var expenseAccount = await _db.AccountNodes.FirstOrDefaultAsync(a => a.Code == "5006")
            ?? throw new InvalidOperationException("Depreciation expense account (5006) not found — run Chart of Accounts seeding first.");
        var accumAccount   = await _db.AccountNodes.FirstOrDefaultAsync(a => a.Code == "1290")
            ?? throw new InvalidOperationException("Accumulated depreciation account (1290) not found — run Chart of Accounts seeding first.");

        // Calculate the amount for this specific month
        var cfg         = await _settings.GetAsync();
        var totalMonths = cfg.DepreciationMonths;
        var monthly     = Math.Round(asset.PurchasePrice / totalMonths, 2);
        var monthNumber = ((year - asset.PurchaseDate.Year) * 12) + (month - asset.PurchaseDate.Month);
        if (monthNumber < 1 || monthNumber > totalMonths) return;

        var amount = monthNumber < totalMonths
            ? monthly
            : asset.PurchasePrice - (monthly * (totalMonths - 1));

        var day        = Math.Min(cfg.DepreciationDayOfMonth, DateTime.DaysInMonth(year, month));
        var periodDate = new DateTime(year, month, day);
        var entryNumber = await NextEntryNumberAsync();

        var entry = new JournalEntry
        {
            Id              = Guid.NewGuid(),
            EntryNumber     = entryNumber,
            Date            = periodDate,
            DescriptionAr   = $"استهلاك أصل ثابت: {asset.Name} - {year}/{month:D2}",
            DescriptionEn   = $"Fixed Asset Depreciation: {asset.Name} - {year}/{month:D2}",
            Source          = "FixedAssetDepreciation",
            CreatedByUserId = userId,
            CreatedAt       = DateTime.UtcNow,
            Lines           =
            [
                new JournalEntryLine { Id = Guid.NewGuid(), AccountNodeId = expenseAccount.Id, Debit = amount, Credit = 0 },
                new JournalEntryLine { Id = Guid.NewGuid(), AccountNodeId = accumAccount.Id,   Debit = 0,      Credit = amount }
            ]
        };

        _db.JournalEntries.Add(entry);
        _db.FixedAssetDepreciations.Add(new FixedAssetDepreciation
        {
            Id             = Guid.NewGuid(),
            FixedAssetId   = assetId,
            PeriodYear     = year,
            PeriodMonth    = month,
            Amount         = amount,
            JournalEntryId = entry.Id
        });

        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(Guid id, SaveFixedAssetDto dto, string userId)
    {
        var asset = await _db.FixedAssets.FindAsync(id);
        if (asset == null) return;
        asset.Name          = dto.Name.Trim();
        asset.PurchasePrice = dto.PurchasePrice;
        asset.PurchaseDate  = dto.PurchaseDate.Date;
        asset.Category      = dto.Category;

        // Post registration journal entry retroactively if not done yet and credit account provided
        if (asset.RegistrationJournalEntryId == null && dto.CreditAccountId.HasValue)
        {
            var assetAccountCode = CategoryAccountCode(asset.Category);
            var assetAccount     = await _db.AccountNodes.FirstOrDefaultAsync(a => a.Code == assetAccountCode);
            if (assetAccount != null)
            {
                var entryNumber = await NextEntryNumberAsync();
                var entry = new JournalEntry
                {
                    Id              = Guid.NewGuid(),
                    EntryNumber     = entryNumber,
                    Date            = asset.PurchaseDate,
                    DescriptionAr   = $"تسجيل أصل ثابت: {asset.Name}",
                    DescriptionEn   = $"Fixed Asset Registration: {asset.Name}",
                    Source          = "FixedAsset",
                    CreatedByUserId = userId,
                    CreatedAt       = DateTime.UtcNow,
                    Lines           =
                    [
                        new JournalEntryLine { Id = Guid.NewGuid(), AccountNodeId = assetAccount.Id,            Debit = asset.PurchasePrice, Credit = 0 },
                        new JournalEntryLine { Id = Guid.NewGuid(), AccountNodeId = dto.CreditAccountId.Value,  Debit = 0, Credit = asset.PurchasePrice }
                    ]
                };
                _db.JournalEntries.Add(entry);
                asset.RegistrationJournalEntryId = entry.Id;
                asset.CreditAccountId            = dto.CreditAccountId;
                asset.AssetAccountId             = assetAccount.Id;
            }
        }

        await _db.SaveChangesAsync();
    }

    public async Task<bool> HasRegistrationEntryAsync(Guid id)
    {
        var asset = await _db.FixedAssets.FindAsync(id);
        return asset?.RegistrationJournalEntryId != null;
    }

    public async Task DeleteAsync(Guid id)
    {
        var asset = await _db.FixedAssets.FindAsync(id);
        if (asset == null) return;
        _db.FixedAssets.Remove(asset);
        await _db.SaveChangesAsync();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<string> NextEntryNumberAsync()
    {
        var count = await _db.JournalEntries.CountAsync();
        return $"JE-{(count + 1):D5}";
    }

    private static FixedAssetDto Map(FixedAsset a, int totalMonths = 60)
    {
        var monthly     = Math.Round(a.PurchasePrice / totalMonths, 2);
        var today       = DateTime.Today;
        var months      = Math.Min(
            ((today.Year - a.PurchaseDate.Year) * 12) + (today.Month - a.PurchaseDate.Month),
            totalMonths);
        months          = Math.Max(months, 0);
        var accumulated = Math.Min(monthly * months, a.PurchasePrice);

        return new FixedAssetDto
        {
            Id                      = a.Id,
            Name                    = a.Name,
            PurchasePrice           = a.PurchasePrice,
            PurchaseDate            = a.PurchaseDate,
            Category                = a.Category,
            MonthlyDepreciation     = monthly,
            AccumulatedDepreciation = accumulated,
            BookValue               = a.PurchasePrice - accumulated,
            MonthsElapsed           = months,
            IsFullyDepreciated      = months >= totalMonths
        };
    }
}
