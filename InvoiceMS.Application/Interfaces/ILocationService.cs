using InvoiceMS.Application.DTOs.Location;

namespace InvoiceMS.Application.Interfaces;

public interface ILocationService
{
    Task<List<LocationDto>> GetAllAsync();
    Task<LocationDto?> GetByIdAsync(Guid id);
    Task<Guid> CreateAsync(SaveLocationDto dto);
    Task UpdateAsync(SaveLocationDto dto);
    Task DeleteAsync(Guid id);
}
