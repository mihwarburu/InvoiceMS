using InvoiceMS.Application.DTOs.EquipmentCard;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class EquipmentCardService : IEquipmentCardService
{
    private readonly AppDbContext          _db;
    private readonly ISystemSettingsService _settings;

    public EquipmentCardService(AppDbContext db, ISystemSettingsService settings)
    {
        _db      = db;
        _settings = settings;
    }

    public async Task<List<EquipmentCardDto>> GetAllAsync(Guid? equipmentId = null)
    {
        var query = _db.EquipmentCards
            .Include(c => c.Equipment).ThenInclude(e => e.Company)
            .AsQueryable();
        if (equipmentId.HasValue)
            query = query.Where(c => c.EquipmentId == equipmentId.Value);
        return await query.OrderByDescending(c => c.CreatedDate)
                          .Select(c => MapHeader(c))
                          .ToListAsync();
    }

    public async Task<EquipmentCardDto?> GetByIdAsync(Guid id)
    {
        var card = await _db.EquipmentCards
            .Include(c => c.Equipment).ThenInclude(e => e.Company)
            .Include(c => c.Days).ThenInclude(d => d.Location)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (card == null) return null;
        var dto = MapHeader(card);
        // Recalculate from actual days so the summary is never stale.
        if (card.Days.Any())
        {
            var taxRate    = (await _settings.GetAsync()).VatRate / 100m;
            dto.TotalHours = card.Days.Sum(d => d.WorkingHours);
            dto.NetAmount  = Math.Round(card.Days.Sum(d => d.WorkingHours * (d.HourPrice ?? card.HourPrice)), 2);
            dto.TaxAmount  = Math.Round(dto.NetAmount * taxRate, 2);
            dto.TotalDue   = dto.NetAmount + dto.TaxAmount;
        }
        dto.Days = card.Days.OrderBy(d => d.Date).Select(d => new EquipmentCardDayDto
        {
            Id           = d.Id,
            LocationId   = d.LocationId,
            LocationName = d.Location?.Name ?? string.Empty,
            Date         = d.Date,
            DayName      = d.DayName,
            WorkingHours = d.WorkingHours,
            HourPrice    = d.HourPrice,
        }).ToList();
        return dto;
    }

    public async Task<Guid> CreateAsync(SaveEquipmentCardDto dto)
    {
        var equipment = await _db.Equipments.Include(e => e.Company)
                                            .FirstOrDefaultAsync(e => e.Id == dto.EquipmentId)
                        ?? throw new InvalidOperationException("Equipment not found");

        var taxRate    = (await _settings.GetAsync()).VatRate / 100m;
        var hourPrice  = equipment.HourlyRate;
        var totalHours = dto.Days.Sum(d => d.WorkingHours);
        var net        = Math.Round(dto.Days.Sum(d => d.WorkingHours * (d.HourPrice ?? hourPrice)), 2);
        var tax        = Math.Round(net * taxRate, 2);

        var id   = Guid.NewGuid();
        var card = new EquipmentCard
        {
            Id          = id,
            CardNumber  = await NextCardNumberAsync(),
            EquipmentId = dto.EquipmentId,
            Note        = dto.Note ?? string.Empty,
            HourPrice   = hourPrice,
            TotalHours  = totalHours,
            NetAmount   = net,
            TaxAmount   = tax,
            TotalDue    = net + tax,
            CreatedDate = DateTime.UtcNow,
            Days        = dto.Days.Select(d => new EquipmentCardDay
            {
                Id              = Guid.NewGuid(),
                EquipmentCardId = id,
                LocationId      = d.LocationId,
                Date            = d.Date,
                DayName         = d.Date.ToString("dddd"),
                WorkingHours    = d.WorkingHours,
                HourPrice       = d.HourPrice,
            }).ToList(),
        };
        _db.EquipmentCards.Add(card);
        await _db.SaveChangesAsync();
        return id;
    }

    public async Task UpdateAsync(SaveEquipmentCardDto dto)
    {
        var card = await _db.EquipmentCards
            .Include(c => c.Days)
            .Include(c => c.Equipment).ThenInclude(e => e.Company)
            .FirstOrDefaultAsync(c => c.Id == dto.Id);
        if (card == null) return;

        if (card.EquipmentId != dto.EquipmentId)
        {
            var equipment = await _db.Equipments.Include(e => e.Company)
                                                .FirstOrDefaultAsync(e => e.Id == dto.EquipmentId);
            card.EquipmentId = dto.EquipmentId;
            card.HourPrice   = equipment?.HourlyRate ?? 0m;
        }

        card.Note = dto.Note ?? string.Empty;

        _db.EquipmentCardDays.RemoveRange(card.Days);
        _db.EquipmentCardDays.AddRange(dto.Days.Select(d => new EquipmentCardDay
        {
            Id              = Guid.NewGuid(),
            EquipmentCardId = card.Id,
            LocationId      = d.LocationId,
            Date            = d.Date,
            DayName         = d.Date.ToString("dddd"),
            WorkingHours    = d.WorkingHours,
            HourPrice       = d.HourPrice,
        }));

        var taxRate    = (await _settings.GetAsync()).VatRate / 100m;
        var totalHours = dto.Days.Sum(d => d.WorkingHours);
        var net        = Math.Round(dto.Days.Sum(d => d.WorkingHours * (d.HourPrice ?? card.HourPrice)), 2);
        var tax        = Math.Round(net * taxRate, 2);
        card.TotalHours = totalHours;
        card.NetAmount  = net;
        card.TaxAmount  = tax;
        card.TotalDue   = net + tax;

        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var card = await _db.EquipmentCards.Include(c => c.Days).FirstOrDefaultAsync(c => c.Id == id);
        if (card == null) return;
        _db.EquipmentCardDays.RemoveRange(card.Days);
        _db.EquipmentCards.Remove(card);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteDayAsync(Guid dayId)
    {
        var day = await _db.EquipmentCardDays.FindAsync(dayId);
        if (day == null) return;

        var card = await _db.EquipmentCards.Include(c => c.Days)
                                           .FirstOrDefaultAsync(c => c.Id == day.EquipmentCardId);
        if (card == null) return;

        _db.EquipmentCardDays.Remove(day);

        var taxRate    = (await _settings.GetAsync()).VatRate / 100m;
        var remaining  = card.Days.Where(d => d.Id != dayId).ToList();
        var totalHours = remaining.Sum(d => d.WorkingHours);
        var net        = Math.Round(remaining.Sum(d => d.WorkingHours * (d.HourPrice ?? card.HourPrice)), 2);
        var tax        = Math.Round(net * taxRate, 2);
        card.TotalHours = totalHours;
        card.NetAmount  = net;
        card.TaxAmount  = tax;
        card.TotalDue   = net + tax;

        await _db.SaveChangesAsync();
    }

    public async Task UpdateDayHoursAsync(Guid dayId, decimal workingHours)
    {
        var day = await _db.EquipmentCardDays.FindAsync(dayId);
        if (day == null) return;

        var card = await _db.EquipmentCards.Include(c => c.Days)
                                           .FirstOrDefaultAsync(c => c.Id == day.EquipmentCardId);
        if (card == null) return;

        day.WorkingHours = workingHours;

        var taxRate    = (await _settings.GetAsync()).VatRate / 100m;
        var totalHours = card.Days.Sum(d => d.WorkingHours);
        var net        = Math.Round(card.Days.Sum(d => d.WorkingHours * (d.HourPrice ?? card.HourPrice)), 2);
        var tax        = Math.Round(net * taxRate, 2);
        card.TotalHours = totalHours;
        card.NetAmount  = net;
        card.TaxAmount  = tax;
        card.TotalDue   = net + tax;

        await _db.SaveChangesAsync();
    }

    public async Task UpdateDayHourPriceAsync(Guid dayId, decimal hourPrice)
    {
        var day = await _db.EquipmentCardDays.FindAsync(dayId);
        if (day == null) return;

        var card = await _db.EquipmentCards.Include(c => c.Days)
                                           .FirstOrDefaultAsync(c => c.Id == day.EquipmentCardId);
        if (card == null) return;

        day.HourPrice = hourPrice;

        var taxRate    = (await _settings.GetAsync()).VatRate / 100m;
        var totalHours = card.Days.Sum(d => d.WorkingHours);
        var net        = Math.Round(card.Days.Sum(d => d.WorkingHours * (d.HourPrice ?? card.HourPrice)), 2);
        var tax        = Math.Round(net * taxRate, 2);
        card.TotalHours = totalHours;
        card.NetAmount  = net;
        card.TaxAmount  = tax;
        card.TotalDue   = net + tax;

        await _db.SaveChangesAsync();
    }

    public async Task<(decimal NetAmount, decimal TotalDue)> GetTotalsByCompanyAsync(Guid companyId)
    {
        var totals = await _db.EquipmentCards
            .Where(c => c.Equipment.EquipmentCompanyId == companyId)
            .GroupBy(_ => 1)
            .Select(g => new { Net = g.Sum(c => c.NetAmount), Due = g.Sum(c => c.TotalDue) })
            .FirstOrDefaultAsync();
        return (totals?.Net ?? 0m, totals?.Due ?? 0m);
    }

    public async Task<string> NextCardNumberAsync()
    {
        var count = await _db.EquipmentCards.CountAsync();
        return $"EC-{(count + 1):D5}";
    }

    public async Task<List<EquipmentCardDto>> GetAllWithDaysForCompanyAsync(Guid companyId)
    {
        var cards = await _db.EquipmentCards
            .Include(c => c.Equipment).ThenInclude(e => e.Company)
            .Include(c => c.Days).ThenInclude(d => d.Location)
            .Where(c => c.Equipment.EquipmentCompanyId == companyId)
            .OrderBy(c => c.Equipment.Name)
            .ToListAsync();

        return cards.Select(c =>
        {
            var dto = MapHeader(c);
            dto.Days = c.Days.OrderBy(d => d.Date).Select(d => new EquipmentCardDayDto
            {
                Id           = d.Id,
                LocationId   = d.LocationId,
                LocationName = d.Location?.Name ?? string.Empty,
                Date         = d.Date,
                DayName      = d.DayName,
                WorkingHours = d.WorkingHours,
            }).ToList();
            return dto;
        }).ToList();
    }

    public async Task<Dictionary<Guid, decimal>> GetTotalHoursByCompanyAsync(Guid companyId)
    {
        return await _db.EquipmentCards
            .Where(c => c.Equipment.EquipmentCompanyId == companyId)
            .GroupBy(c => c.EquipmentId)
            .Select(g => new { EquipmentId = g.Key, Hours = g.Sum(c => c.TotalHours) })
            .ToDictionaryAsync(x => x.EquipmentId, x => x.Hours);
    }

    public async Task<Guid?> GetCardIdForEquipmentAsync(Guid equipmentId)
    {
        return await _db.EquipmentCards
            .Where(c => c.EquipmentId == equipmentId)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync();
    }

    public async Task<Dictionary<Guid, string>> GetCompanyLocationsAsync(Guid companyId)
    {
        // Break into simple steps to avoid multi-level nav translation issues
        var equipmentIds = await _db.Equipments
            .Where(e => e.EquipmentCompanyId == companyId)
            .Select(e => e.Id)
            .ToListAsync();

        var cardIds = await _db.EquipmentCards
            .Where(c => equipmentIds.Contains(c.EquipmentId))
            .Select(c => c.Id)
            .ToListAsync();

        var days = await _db.EquipmentCardDays
            .Include(d => d.Location)
            .Where(d => cardIds.Contains(d.EquipmentCardId) && d.LocationId.HasValue)
            .ToListAsync();

        return days
            .Where(d => d.Location != null)
            .GroupBy(d => d.LocationId!.Value)
            .OrderBy(g => g.First().Location!.Name)
            .ToDictionary(g => g.Key, g => g.First().Location!.Name);
    }

    public async Task<(decimal TotalHours, decimal BeforeTax, decimal AfterTax)> GetFilteredStatsAsync(
        Guid companyId, DateTime? from, DateTime? to, Guid? locationId)
    {
        var equipmentIds = await _db.Equipments
            .Where(e => e.EquipmentCompanyId == companyId)
            .Select(e => e.Id)
            .ToListAsync();

        var cards = await _db.EquipmentCards
            .Where(c => equipmentIds.Contains(c.EquipmentId))
            .ToListAsync();

        var cardIds    = cards.Select(c => c.Id).ToList();
        var cardPrices = cards.ToDictionary(c => c.Id, c => c.HourPrice);

        var query = _db.EquipmentCardDays
            .Where(d => cardIds.Contains(d.EquipmentCardId));

        if (from.HasValue)       query = query.Where(d => d.Date >= from.Value.Date);
        if (to.HasValue)         query = query.Where(d => d.Date <= to.Value.Date);
        if (locationId.HasValue) query = query.Where(d => d.LocationId == locationId.Value);

        var days = await query.ToListAsync();

        var totalHours = days.Sum(d => d.WorkingHours);
        var beforeTax  = days.Sum(d => d.WorkingHours * (d.HourPrice ?? cardPrices.GetValueOrDefault(d.EquipmentCardId)));
        var afterTax   = beforeTax * 1.15m;

        return (totalHours, beforeTax, afterTax);
    }

    private static EquipmentCardDto MapHeader(EquipmentCard c) => new()
    {
        Id            = c.Id,
        CardNumber    = c.CardNumber,
        EquipmentId   = c.EquipmentId,
        EquipmentName = c.Equipment?.Name ?? string.Empty,
        DriverName    = c.Equipment?.DriverName ?? string.Empty,
        PlateNumber   = c.Equipment?.PlateNumber ?? string.Empty,
        CompanyName        = c.Equipment?.Company?.Name ?? string.Empty,
        EquipmentCompanyId = c.Equipment?.EquipmentCompanyId,
        Note          = c.Note,
        HourPrice     = c.HourPrice,
        TotalHours    = c.TotalHours,
        NetAmount     = c.NetAmount,
        TaxAmount     = c.TaxAmount,
        TotalDue      = c.TotalDue,
        CreatedDate   = c.CreatedDate,
    };
}
