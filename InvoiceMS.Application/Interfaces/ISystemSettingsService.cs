using InvoiceMS.Application.DTOs;

namespace InvoiceMS.Application.Interfaces;

public interface ISystemSettingsService
{
    Task<SystemSettingsDto> GetAsync();
    Task SaveAsync(SystemSettingsDto dto);
}
