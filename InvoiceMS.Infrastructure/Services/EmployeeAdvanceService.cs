using InvoiceMS.Application.DTOs.Employee;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class EmployeeAdvanceService : IEmployeeAdvanceService
{
    private readonly AppDbContext _db;

    public EmployeeAdvanceService(AppDbContext db) => _db = db;

    public async Task<List<EmployeeAdvanceDto>> GetByEmployeeAsync(Guid employeeId) =>
        await _db.EmployeeAdvances
            .Where(a => a.EmployeeId == employeeId)
            .OrderByDescending(a => a.Date)
            .Select(a => new EmployeeAdvanceDto
            {
                Id              = a.Id,
                ReferenceNumber = a.ReferenceNumber,
                Date            = a.Date,
                Amount          = a.Amount,
                Notes           = a.Notes,
                EmployeeId      = a.EmployeeId
            })
            .ToListAsync();

    public async Task<Guid> CreateAsync(CreateEmployeeAdvanceDto dto)
    {
        var id = Guid.NewGuid();
        _db.EmployeeAdvances.Add(new Domain.Entities.EmployeeAdvance
        {
            Id              = id,
            EmployeeId      = dto.EmployeeId,
            ReferenceNumber = $"ADV-{DateTime.Today:yyyyMMdd}-{id.ToString()[..4].ToUpper()}",
            Date            = dto.Date,
            Amount          = dto.Amount,
            Notes           = dto.Notes ?? string.Empty
        });
        await _db.SaveChangesAsync();
        return id;
    }

    public async Task DeleteAsync(Guid id)
    {
        var a = await _db.EmployeeAdvances.FindAsync(id);
        if (a == null) return;
        _db.EmployeeAdvances.Remove(a);
        await _db.SaveChangesAsync();
    }
}
