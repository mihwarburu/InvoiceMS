using InvoiceMS.Application.DTOs.Location;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class LocationService : ILocationService
{
    private readonly AppDbContext _db;
    public LocationService(AppDbContext db) => _db = db;

    public async Task<List<LocationDto>> GetAllAsync() =>
        await _db.Locations.OrderBy(l => l.Name)
            .Select(l => new LocationDto { Id = l.Id, Name = l.Name })
            .ToListAsync();

    public async Task<LocationDto?> GetByIdAsync(Guid id)
    {
        var l = await _db.Locations.FindAsync(id);
        return l == null ? null : new LocationDto { Id = l.Id, Name = l.Name };
    }

    public async Task<Guid> CreateAsync(SaveLocationDto dto)
    {
        var loc = new Location { Id = Guid.NewGuid(), Name = dto.Name.Trim() };
        _db.Locations.Add(loc);
        await _db.SaveChangesAsync();
        return loc.Id;
    }

    public async Task UpdateAsync(SaveLocationDto dto)
    {
        var loc = await _db.Locations.FindAsync(dto.Id);
        if (loc == null) return;
        loc.Name = dto.Name.Trim();
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var loc = await _db.Locations.FindAsync(id);
        if (loc == null) return;
        _db.Locations.Remove(loc);
        await _db.SaveChangesAsync();
    }
}
