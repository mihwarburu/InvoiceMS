using InvoiceMS.Application.DTOs.Bank;

namespace InvoiceMS.Application.Interfaces;

public interface IBankService
{
    Task<List<BankDto>> GetAllAsync();
    Task<BankDto?>      GetAsync(Guid id);
    Task<Guid>          SaveAsync(SaveBankDto dto);
    Task                DeleteAsync(Guid id);
    Task                SyncAccountNodesAsync();
}
