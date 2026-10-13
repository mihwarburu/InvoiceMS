using InvoiceMS.Application.DTOs.Equipment;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class EquipmentService : IEquipmentService
{
    private readonly AppDbContext _db;
    public EquipmentService(AppDbContext db) => _db = db;

    public async Task<List<EquipmentDto>> GetAllAsync(Guid? companyId = null, string? search = null)
    {
        var query = _db.Equipments.Include(e => e.Company).AsQueryable();
        if (companyId.HasValue)
            query = query.Where(e => e.EquipmentCompanyId == companyId.Value);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(e => e.Name.Contains(search) || e.DriverName.Contains(search) || e.PlateNumber.Contains(search));
        return await query.OrderBy(e => e.Name).Select(e => Map(e)).ToListAsync();
    }

    public async Task<EquipmentDto?> GetByIdAsync(Guid id)
    {
        var e = await _db.Equipments.Include(x => x.Company).FirstOrDefaultAsync(x => x.Id == id);
        return e == null ? null : Map(e);
    }

    public async Task<Guid> CreateAsync(CreateEquipmentDto dto)
    {
        var id = Guid.NewGuid();
        _db.Equipments.Add(new Equipment
        {
            Id                   = id,
            EquipmentCompanyId   = dto.EquipmentCompanyId,
            Name                 = dto.Name,
            DriverName           = dto.DriverName,
            PlateNumber          = dto.PlateNumber ?? string.Empty,
            IsActive             = true,
            MonthlyContractValue = dto.MonthlyContractValue,
            MonthlyHours         = dto.MonthlyHours,
            HourlyRate           = dto.MonthlyHours > 0 ? dto.MonthlyContractValue / dto.MonthlyHours : 0,
        });
        await _db.SaveChangesAsync();
        return id;
    }

    public async Task UpdateAsync(EditEquipmentDto dto)
    {
        var e = await _db.Equipments.FindAsync(dto.Id);
        if (e == null) return;
        e.EquipmentCompanyId   = dto.EquipmentCompanyId;
        e.Name                 = dto.Name;
        e.DriverName           = dto.DriverName;
        e.PlateNumber          = dto.PlateNumber ?? string.Empty;
        e.IsActive             = dto.IsActive;
        e.MonthlyContractValue = dto.MonthlyContractValue;
        e.MonthlyHours         = dto.MonthlyHours;
        e.HourlyRate           = dto.MonthlyHours > 0 ? dto.MonthlyContractValue / dto.MonthlyHours : 0;
        await _db.SaveChangesAsync();
    }

    public async Task ToggleActiveAsync(Guid id)
    {
        var e = await _db.Equipments.FindAsync(id);
        if (e == null) return;
        e.IsActive = !e.IsActive;
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var e = await _db.Equipments.FindAsync(id);
        if (e == null) return;

        var cards = await _db.EquipmentCards
            .Include(c => c.Days)
            .Where(c => c.EquipmentId == id)
            .ToListAsync();

        foreach (var card in cards)
            _db.EquipmentCardDays.RemoveRange(card.Days);
        _db.EquipmentCards.RemoveRange(cards);

        _db.Equipments.Remove(e);
        await _db.SaveChangesAsync();
    }

    private static EquipmentDto Map(Equipment e) => new()
    {
        Id                   = e.Id,
        Name                 = e.Name,
        DriverName           = e.DriverName,
        PlateNumber          = e.PlateNumber,
        IsActive             = e.IsActive,
        EquipmentCompanyId   = e.EquipmentCompanyId,
        CompanyName          = e.Company?.Name ?? string.Empty,
        MonthlyContractValue = e.MonthlyContractValue,
        MonthlyHours         = e.MonthlyHours,
        PricePerHour         = e.HourlyRate,
    };
}
