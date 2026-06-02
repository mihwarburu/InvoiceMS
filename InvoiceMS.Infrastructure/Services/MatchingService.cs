using InvoiceMS.Application.DTOs.Matching;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Enums;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class MatchingService : IMatchingService
{
    private readonly AppDbContext _db;

    public MatchingService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<MatchInvoiceDto?> GetForMatchingAsync(Guid invoiceId)
    {
        var invoice = await _db.Invoices
            .Include(i => i.Vendor)
            .Include(i => i.Carrier)
            .Include(i => i.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == invoiceId);

        if (invoice == null) return null;

        return new MatchInvoiceDto
        {
            InvoiceId = invoice.Id,
            InvoiceNumber = invoice.InvoiceNumber,
            InvoiceDate = invoice.InvoiceDate,
            TotalAmount = invoice.TotalAmount,
            Description = invoice.Description,
            InvoiceImagePath = invoice.ImagePath,
            VendorName = invoice.Vendor.Name,
            CarrierName = invoice.Carrier.Name,
            CustomerName = invoice.Customer.Name,
            OriginalReceived = true
        };
    }

    public async Task MatchAsync(MatchInvoiceDto dto)
    {
        var invoiceId = dto.InvoiceId.ToString().ToUpper();
        var logId = Guid.NewGuid().ToString().ToUpper();
        var matchedAt = DateTime.UtcNow.ToString("o");
        var originalReceived = dto.OriginalReceived ? 1 : 0;
        var discrepancies = dto.Discrepancies ?? string.Empty;
        var notes = dto.Notes ?? string.Empty;
        var status = InvoiceStatus.Matched.ToString();

        await _db.Database.ExecuteSqlRawAsync(
            "UPDATE Invoices SET InvoiceNumber={0}, InvoiceDate={1}, TotalAmount={2}, Description={3}, Status={4} WHERE Id={5}",
            dto.InvoiceNumber, dto.InvoiceDate.ToString("o"), dto.TotalAmount, dto.Description, status, invoiceId);

        var logExists = await _db.Database.ExecuteSqlRawAsync(
            "SELECT 1 FROM MatchingLogs WHERE InvoiceId={0}", invoiceId) > 0;

        var count = await _db.MatchingLogs
            .Where(m => m.InvoiceId == dto.InvoiceId)
            .CountAsync();

        if (count == 0)
        {
            await _db.Database.ExecuteSqlRawAsync(
                "INSERT INTO MatchingLogs (Id, InvoiceId, MatchedAt, OriginalReceived, Discrepancies, Notes) VALUES ({0},{1},{2},{3},{4},{5})",
                logId, invoiceId, matchedAt, originalReceived, discrepancies, notes);
        }
        else
        {
            await _db.Database.ExecuteSqlRawAsync(
                "UPDATE MatchingLogs SET MatchedAt={0}, OriginalReceived={1}, Discrepancies={2}, Notes={3} WHERE InvoiceId={4}",
                matchedAt, originalReceived, discrepancies, notes, invoiceId);
        }
    }
}
