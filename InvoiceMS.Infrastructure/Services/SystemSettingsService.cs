using InvoiceMS.Application.DTOs;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class SystemSettingsService : ISystemSettingsService
{
    private readonly AppDbContext _db;
    public SystemSettingsService(AppDbContext db) => _db = db;

    public async Task<SystemSettingsDto> GetAsync()
    {
        var s = await _db.SystemSettings.FindAsync(1);
        if (s == null)
        {
            s = new SystemSettings();
            _db.SystemSettings.Add(s);
            await _db.SaveChangesAsync();
        }
        return Map(s);
    }

    public async Task SaveAsync(SystemSettingsDto dto)
    {
        var s = await _db.SystemSettings.FindAsync(1);
        if (s == null)
        {
            s = new SystemSettings();
            _db.SystemSettings.Add(s);
        }
        s.DepreciationDayOfMonth = dto.DepreciationDayOfMonth;
        s.DepreciationMonths     = dto.DepreciationMonths;
        s.VatRate                = dto.VatRate;
        s.TruckCapacity          = dto.TruckCapacity;
        s.WorkingDaysPerMonth    = dto.WorkingDaysPerMonth;
        s.TotalFixedCost         = dto.TotalFixedCost;
        await _db.SaveChangesAsync();
    }

    private static SystemSettingsDto Map(SystemSettings s) => new()
    {
        DepreciationDayOfMonth = s.DepreciationDayOfMonth,
        DepreciationMonths     = s.DepreciationMonths,
        VatRate                = s.VatRate,
        TruckCapacity          = s.TruckCapacity,
        WorkingDaysPerMonth    = s.WorkingDaysPerMonth,
        TotalFixedCost         = s.TotalFixedCost
    };
}
