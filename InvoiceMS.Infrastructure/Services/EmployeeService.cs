using InvoiceMS.Application.DTOs.Employee;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class EmployeeService : IEmployeeService
{
    private readonly AppDbContext _db;

    public EmployeeService(AppDbContext db) => _db = db;

    public async Task<List<EmployeeDto>> GetAllAsync(string? search = null)
    {
        var query = _db.Employees.Include(e => e.Advances).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(e => e.Name.Contains(search) || e.NationalId.Contains(search));

        var list = await query.OrderBy(e => e.Name).ToListAsync();
        return list.Select(Map).ToList();
    }

    public async Task<EmployeeDto?> GetByIdAsync(Guid id)
    {
        var e = await _db.Employees.Include(x => x.Advances).FirstOrDefaultAsync(x => x.Id == id);
        return e == null ? null : Map(e);
    }

    public async Task<Guid> CreateAsync(CreateEmployeeDto dto)
    {
        var id = Guid.NewGuid();
        _db.Employees.Add(new Domain.Entities.Employee
        {
            Id             = id,
            Name           = dto.Name,
            NationalId     = dto.NationalId ?? string.Empty,
            ContactInfo    = dto.ContactInfo ?? string.Empty,
            Notes          = dto.Notes ?? string.Empty,
            MonthlySalary  = dto.MonthlySalary,
            StartDate      = dto.StartDate,
            OpeningBalance = dto.OpeningBalance,
            IsActive       = true
        });
        await _db.SaveChangesAsync();
        return id;
    }

    public async Task UpdateAsync(EditEmployeeDto dto)
    {
        var e = await _db.Employees.FindAsync(dto.Id);
        if (e == null) return;
        e.Name           = dto.Name;
        e.NationalId     = dto.NationalId ?? string.Empty;
        e.ContactInfo    = dto.ContactInfo ?? string.Empty;
        e.Notes          = dto.Notes ?? string.Empty;
        e.MonthlySalary  = dto.MonthlySalary;
        e.StartDate      = dto.StartDate;
        e.OpeningBalance = dto.OpeningBalance;
        e.UserId         = string.IsNullOrEmpty(dto.UserId) ? null : dto.UserId;
        await _db.SaveChangesAsync();
    }

    public async Task ToggleActiveAsync(Guid id)
    {
        var e = await _db.Employees.FindAsync(id);
        if (e == null) return;
        e.IsActive = !e.IsActive;
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var e = await _db.Employees.FindAsync(id);
        if (e == null) return;
        _db.Employees.Remove(e);
        await _db.SaveChangesAsync();
    }

    public async Task<EmployeeDto?> GetByUserIdAsync(string userId)
    {
        var e = await _db.Employees.Include(x => x.Advances).FirstOrDefaultAsync(x => x.UserId == userId);
        return e == null ? null : Map(e);
    }

    public async Task PaySalaryAsync(Guid id, DateTime paymentDate)
    {
        var e = await _db.Employees.Include(x => x.Advances).FirstOrDefaultAsync(x => x.Id == id);
        if (e == null) return;
        _db.EmployeeAdvances.RemoveRange(e.Advances);
        e.StartDate      = paymentDate;
        e.OpeningBalance = 0;
        await _db.SaveChangesAsync();
    }

    private static EmployeeDto Map(Domain.Entities.Employee e)
    {
        int daysElapsed  = Math.Max(0, (DateTime.Today - e.StartDate.Date).Days);
        decimal accrued  = (e.MonthlySalary / 30m) * daysElapsed;
        decimal advances = e.Advances.Sum(a => a.Amount);
        return new EmployeeDto
        {
            Id             = e.Id,
            Name           = e.Name,
            NationalId     = e.NationalId,
            ContactInfo    = e.ContactInfo,
            Notes          = e.Notes,
            MonthlySalary  = e.MonthlySalary,
            StartDate      = e.StartDate,
            OpeningBalance = e.OpeningBalance,
            IsActive       = e.IsActive,
            UserId         = e.UserId,
            DaysElapsed    = daysElapsed,
            AccruedSalary  = accrued,
            TotalAdvances  = advances,
            Balance        = e.OpeningBalance + accrued - advances
        };
    }
}
