using InvoiceMS.Application.DTOs.Invoice;

namespace InvoiceMS.Application.Interfaces;

public interface ISandInvoiceService
{
    Task<Guid> CreateAsync(CreateSandInvoiceDto dto);
}
