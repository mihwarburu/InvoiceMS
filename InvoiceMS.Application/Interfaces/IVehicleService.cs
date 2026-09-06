using InvoiceMS.Application.DTOs.Vehicle;

namespace InvoiceMS.Application.Interfaces;

public interface IVehicleService
{
    Task<List<VehicleDto>> GetAllAsync(string? search = null, string? sort = null);
    Task<VehicleDto?> GetByIdAsync(Guid id);
    Task<List<VehicleDto>> GetByCarrierAsync(Guid carrierId);
    Task<VehicleDto?> GetByPlateAsync(string plate);
    Task<VehicleDto?> GetByPlateAndCarrierAsync(string plate, Guid carrierId);
    Task CreateAsync(CreateVehicleDto dto);
    Task UpdateAsync(EditVehicleDto dto);
    Task ToggleActiveAsync(Guid id);
    Task DeleteAsync(Guid id);
}
