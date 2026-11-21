using InvoiceMS.Application.DTOs.FixedAssets;

namespace InvoiceMS.Application.Interfaces;

public interface IFixedAssetService
{
    Task<List<FixedAssetDto>>            GetAllAsync();
    Task<FixedAssetDto?>                 GetAsync(Guid id);
    Task<List<DepreciationScheduleRow>>  GetScheduleAsync(Guid id);
    Task<Guid>                           CreateAsync(SaveFixedAssetDto dto, string userId);
    Task                                 UpdateAsync(Guid id, SaveFixedAssetDto dto, string userId);
    Task<bool>                           HasRegistrationEntryAsync(Guid id);
    Task                                 PostDepreciationAsync(Guid assetId, int year, int month, string userId);
    Task                                 DeleteAsync(Guid id);
}
