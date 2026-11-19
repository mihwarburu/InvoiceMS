using InvoiceMS.Application.DTOs.Invoice;
using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.Interfaces;

public interface IInvoiceService
{
    Task<List<InvoiceDto>> GetAllAsync(InvoiceFilterDto filter);
    Task<int> CountAsync(InvoiceFilterDto filter);
    Task<decimal> GetTotalAsync(InvoiceFilterDto filter);
    Task<InvoiceDto?> GetByIdAsync(Guid id);
    Task<bool> NumberExistsAsync(string number, Guid? excludeId = null, MaterialType? materialType = null);
    Task<string> GetNextNumberAsync();
    Task<Guid> CreateAsync(CreateInvoiceDto dto);
    Task UpdateAsync(EditInvoiceDto dto, string? editorName = null, string? editorEmail = null);
    Task DeleteAsync(Guid id);
    Task RestoreAsync(Guid id);
    Task PermanentDeleteAsync(Guid id);
    Task<List<InvoiceDto>> GetDeletedAsync();
}