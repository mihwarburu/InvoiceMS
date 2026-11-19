using InvoiceMS.Application.DTOs.CashReceipt;

namespace InvoiceMS.Application.Interfaces;

public interface ICashReceiptService
{
    Task<List<CashReceiptDto>> GetAllAsync(int page = 0);
    Task<List<CashReceiptDto>> GetByCustomerAsync(Guid customerId, int page = 0);
    Task<int>     CountAsync(Guid? customerId = null);
    Task<decimal> SumAmountAsync(Guid? customerId = null);
    Task<CashReceiptDto?> GetByIdAsync(Guid id);
    Task<CashReceiptDto> CreateAsync(CreateCashReceiptDto dto);
    Task UpdateAsync(Guid id, CreateCashReceiptDto dto);
    Task DeleteAsync(Guid id);
}
