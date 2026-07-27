using InvoiceMS.Domain.Entities;

namespace InvoiceMS.Application.Interfaces;

public interface IAuditService
{
    Task LogAsync(string userId, string userEmail, string userName,
                  string action, string entityType, string entityId, string entityName);

    Task<List<AuditLog>> GetLogsAsync(string? userId = null, string? entityType = null,
                                      DateTime? from = null, DateTime? to = null, int take = 500,
                                      string? invoiceNumber = null, string? action = null);

    Task<List<AuditLog>> GetLogsForEntitiesAsync(string entityType, IEnumerable<string> entityIds);
}
