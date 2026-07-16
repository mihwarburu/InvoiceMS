using InvoiceMS.Application.DTOs.CashReceipt;

namespace InvoiceMS.Application.Interfaces;

public interface ICashReceiptService
{
    Task<List<CashReceiptDto>> GetAllAsync();
    Task<List<CashReceiptDto>> GetByCustomerAsync(Guid customerId);
    Task<CashReceiptDto?> GetByIdAsync(Guid id);
    Task<CashReceiptDto> CreateAsync(CreateCashReceiptDto dto);
    Task DeleteAsync(Guid id);
}
