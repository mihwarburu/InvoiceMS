using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class AuditService : IAuditService
{
    private readonly AppDbContext _db;

    public AuditService(AppDbContext db) => _db = db;

    public async Task LogAsync(string userId, string userEmail, string userName,
                               string action, string entityType, string entityId, string entityName)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            Id         = Guid.NewGuid(),
            UserId     = userId,
            UserEmail  = userEmail,
            UserName   = userName,
            Action     = action,
            EntityType = entityType,
            EntityId   = entityId,
            EntityName = entityName,
            Timestamp  = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }

    public async Task<List<AuditLog>> GetLogsAsync(string? userId = null, string? entityType = null,
                                                    DateTime? from = null, DateTime? to = null, int take = 500,
                                                    string? invoiceNumber = null, string? action = null)
    {
        var q = _db.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrEmpty(userId))
            q = q.Where(a => a.UserId == userId);

        if (!string.IsNullOrEmpty(entityType))
            q = q.Where(a => a.EntityType == entityType);

        if (!string.IsNullOrEmpty(action))
            q = q.Where(a => a.Action == action);

        if (from.HasValue)
            q = q.Where(a => a.Timestamp >= from.Value);

        if (to.HasValue)
            q = q.Where(a => a.Timestamp <= to.Value.AddDays(1));

        if (!string.IsNullOrEmpty(invoiceNumber))
            q = q.Where(a => a.EntityName.Contains(invoiceNumber));

        return await q.OrderByDescending(a => a.Timestamp).Take(take).ToListAsync();
    }

    public async Task<List<AuditLog>> GetLogsForEntitiesAsync(string entityType, IEnumerable<string> entityIds)
    {
        var ids = entityIds.ToList();
        return await _db.AuditLogs
            .AsNoTracking()
            .Where(a => a.EntityType == entityType && ids.Contains(a.EntityId))
            .OrderBy(a => a.Timestamp)
            .ToListAsync();
    }
}
