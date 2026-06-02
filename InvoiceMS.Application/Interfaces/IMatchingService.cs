using InvoiceMS.Application.DTOs.Matching;

namespace InvoiceMS.Application.Interfaces;

public interface IMatchingService
{
    Task<MatchInvoiceDto?> GetForMatchingAsync(Guid invoiceId);
    Task MatchAsync(MatchInvoiceDto dto);
}