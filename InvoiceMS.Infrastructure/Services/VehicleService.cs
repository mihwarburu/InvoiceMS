using InvoiceMS.Application.DTOs.Vehicle;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class VehicleService : IVehicleService
{
    private readonly AppDbContext _db;

    public VehicleService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<VehicleDto>> GetAllAsync(string? search = null, string? sort = null)
    {
        var query = _db.Vehicles.Include(v => v.Carrier).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(v => v.PlateNumber.Contains(search)
                                  || v.Carrier.Name.Contains(search));

        query = sort == "carrier"
            ? query.OrderBy(v => v.Carrier.Name).ThenBy(v => v.PlateNumber)
            : query.OrderBy(v => v.PlateNumber);

        return await query
            .Select(v => new VehicleDto
            {
                Id = v.Id,
                PlateNumber = v.PlateNumber,
                Notes = v.Notes,
                IsActive = v.IsActive,
                CarrierId = v.CarrierId,
                CarrierName = v.Carrier.Name,
                VendorId = v.Carrier.VendorId
            }).ToListAsync();
    }

    public async Task<VehicleDto?> GetByIdAsync(Guid id)
    {
        var v = await _db.Vehicles.Include(v => v.Carrier)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (v == null) return null;

        return new VehicleDto
        {
            Id = v.Id,
            PlateNumber = v.PlateNumber,
            Notes = v.Notes,
            IsActive = v.IsActive,
            CarrierId = v.CarrierId,
            CarrierName = v.Carrier.Name,
            VendorId = v.Carrier.VendorId
        };
    }

    public async Task<List<VehicleDto>> GetByCarrierAsync(Guid carrierId)
    {
        return await _db.Vehicles
            .Include(v => v.Carrier)
            .Where(v => v.CarrierId == carrierId && v.IsActive)
            .OrderBy(v => v.PlateNumber)
            .Select(v => new VehicleDto
            {
                Id = v.Id,
                PlateNumber = v.PlateNumber,
                Notes = v.Notes,
                IsActive = v.IsActive,
                CarrierId = v.CarrierId,
                CarrierName = v.Carrier.Name,
                VendorId = v.Carrier.VendorId
            }).ToListAsync();
    }

    public async Task<VehicleDto?> GetByPlateAsync(string plate)
    {
        var v = await _db.Vehicles.Include(v => v.Carrier)
            .FirstOrDefaultAsync(v => v.PlateNumber == plate);
        if (v == null) return null;

        return new VehicleDto
        {
            Id = v.Id,
            PlateNumber = v.PlateNumber,
            Notes = v.Notes,
            IsActive = v.IsActive,
            CarrierId = v.CarrierId,
            CarrierName = v.Carrier.Name,
            VendorId = v.Carrier.VendorId
        };
    }

    public async Task<VehicleDto?> GetByPlateAndCarrierAsync(string plate, Guid carrierId)
    {
        var v = await _db.Vehicles.Include(v => v.Carrier)
            .FirstOrDefaultAsync(v => v.PlateNumber == plate && v.CarrierId == carrierId);
        if (v == null) return null;

        return new VehicleDto
        {
            Id = v.Id,
            PlateNumber = v.PlateNumber,
            Notes = v.Notes,
            IsActive = v.IsActive,
            CarrierId = v.CarrierId,
            CarrierName = v.Carrier.Name,
            VendorId = v.Carrier.VendorId
        };
    }

    public async Task CreateAsync(CreateVehicleDto dto)
    {
        var vehicle = new Vehicle
        {
            Id = Guid.NewGuid(),
            PlateNumber = dto.PlateNumber,
            Notes = dto.Notes,
            CarrierId = dto.CarrierId,
            IsActive = true
        };

        _db.Vehicles.Add(vehicle);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(EditVehicleDto dto)
    {
        var vehicle = await _db.Vehicles.FindAsync(dto.Id);
        if (vehicle == null) return;

        vehicle.PlateNumber = dto.PlateNumber;
        vehicle.Notes = dto.Notes;
        vehicle.CarrierId = dto.CarrierId;

        await _db.SaveChangesAsync();
    }

    public async Task ToggleActiveAsync(Guid id)
    {
        var vehicle = await _db.Vehicles.FindAsync(id);
        if (vehicle == null) return;

        vehicle.IsActive = !vehicle.IsActive;
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var vehicle = await _db.Vehicles.FindAsync(id);
        if (vehicle == null) return;
        _db.Vehicles.Remove(vehicle);
        await _db.SaveChangesAsync();
    }
}
