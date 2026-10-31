using InvoiceMS.Application.DTOs.EquipmentCard;

namespace InvoiceMS.Application.Interfaces;

public interface IEquipmentCardService
{
    Task<List<EquipmentCardDto>> GetAllAsync(Guid? equipmentId = null);
    Task<EquipmentCardDto?> GetByIdAsync(Guid id);
    Task<Guid> CreateAsync(SaveEquipmentCardDto dto);
    Task UpdateAsync(SaveEquipmentCardDto dto);
    Task DeleteAsync(Guid id);
    Task DeleteDayAsync(Guid dayId);
    Task UpdateDayHoursAsync(Guid dayId, decimal workingHours);
    Task UpdateDayHourPriceAsync(Guid dayId, decimal hourPrice);
    Task<string> NextCardNumberAsync();
    Task<(decimal NetAmount, decimal TotalDue)> GetTotalsByCompanyAsync(Guid companyId);
    Task<Guid?> GetCardIdForEquipmentAsync(Guid equipmentId);
    Task<Dictionary<Guid, decimal>> GetTotalHoursByCompanyAsync(Guid companyId);
    Task<List<EquipmentCardDto>> GetAllWithDaysForCompanyAsync(Guid companyId);
    Task<Dictionary<Guid, string>> GetCompanyLocationsAsync(Guid companyId);
    Task<(decimal TotalHours, decimal BeforeTax, decimal AfterTax)> GetFilteredStatsAsync(Guid companyId, DateTime? from, DateTime? to, Guid? locationId);
}
