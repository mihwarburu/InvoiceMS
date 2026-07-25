using InvoiceMS.Application.DTOs.Invoice;

namespace InvoiceMS.Application.Interfaces;

public interface IInvoiceService
{
    Task<List<InvoiceDto>> GetAllAsync(InvoiceFilterDto filter);
    Task<int> CountAsync(InvoiceFilterDto filter);
    Task<InvoiceDto?> GetByIdAsync(Guid id);
    Task<bool> NumberExistsAsync(string number, Guid? excludeId = null);
    Task<string> GetNextNumberAsync();
    Task<Guid> CreateAsync(CreateInvoiceDto dto);
    Task UpdateAsync(EditInvoiceDto dto);
    Task DeleteAsync(Guid id);
}