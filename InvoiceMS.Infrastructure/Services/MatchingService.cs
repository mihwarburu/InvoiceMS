using InvoiceMS.Application.DTOs.Matching;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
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
            TotalAmount = invoice.TotalAfterTax,
            Description = invoice.Description,
            InvoiceImagePath = invoice.ImagePath,
            VendorName = invoice.Vendor?.Name ?? string.Empty,
            CarrierName = invoice.Carrier?.Name ?? string.Empty,
            CustomerName = invoice.Customer != null ? invoice.Customer.Name : string.Empty,
            OriginalReceived = true
        };
    }

    public async Task MatchAsync(MatchInvoiceDto dto)
    {
        await _db.Invoices
            .Where(i => i.Id == dto.InvoiceId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(i => i.InvoiceNumber, dto.InvoiceNumber)
                .SetProperty(i => i.InvoiceDate, dto.InvoiceDate)
                .SetProperty(i => i.Description, dto.Description ?? string.Empty)
                .SetProperty(i => i.Status, InvoiceStatus.Matched)
            );

        var logExists = await _db.MatchingLogs
            .AnyAsync(m => m.InvoiceId == dto.InvoiceId);

        if (logExists)
        {
            await _db.MatchingLogs
                .Where(m => m.InvoiceId == dto.InvoiceId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(m => m.MatchedAt, DateTime.UtcNow)
                    .SetProperty(m => m.OriginalReceived, dto.OriginalReceived)
                    .SetProperty(m => m.Discrepancies, dto.Discrepancies ?? string.Empty)
                    .SetProperty(m => m.Notes, dto.Notes ?? string.Empty)
                );
        }
        else
        {
            _db.MatchingLogs.Add(new MatchingLog
            {
                Id               = Guid.NewGuid(),
                InvoiceId        = dto.InvoiceId,
                MatchedAt        = DateTime.UtcNow,
                OriginalReceived = dto.OriginalReceived,
                Discrepancies    = dto.Discrepancies ?? string.Empty,
                Notes            = dto.Notes         ?? string.Empty
            });
            await _db.SaveChangesAsync();
        }

        // Auto-match the linked carrier invoice (regular or sand)
        var carrierInvoice = await _db.Invoices
            .FirstOrDefaultAsync(i => i.ParentInvoiceId == dto.InvoiceId &&
                (i.InvoiceType == InvoiceType.Carrier || i.InvoiceType == InvoiceType.SandCarrier));

        if (carrierInvoice != null)
        {
            await _db.Invoices
                .Where(i => i.Id == carrierInvoice.Id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(i => i.InvoiceNumber, dto.InvoiceNumber + "-T")
                    .SetProperty(i => i.InvoiceDate, dto.InvoiceDate)
                    .SetProperty(i => i.Description, dto.Description ?? string.Empty)
                    .SetProperty(i => i.Status, InvoiceStatus.Matched)
                );

            var carrierLogExists = await _db.MatchingLogs.AnyAsync(m => m.InvoiceId == carrierInvoice.Id);
            if (carrierLogExists)
            {
                await _db.MatchingLogs
                    .Where(m => m.InvoiceId == carrierInvoice.Id)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(m => m.MatchedAt, DateTime.UtcNow)
                        .SetProperty(m => m.OriginalReceived, dto.OriginalReceived)
                        .SetProperty(m => m.Discrepancies, dto.Discrepancies ?? string.Empty)
                        .SetProperty(m => m.Notes, dto.Notes ?? string.Empty)
                    );
            }
            else
            {
                _db.MatchingLogs.Add(new MatchingLog
                {
                    Id               = Guid.NewGuid(),
                    InvoiceId        = carrierInvoice.Id,
                    MatchedAt        = DateTime.UtcNow,
                    OriginalReceived = dto.OriginalReceived,
                    Discrepancies    = dto.Discrepancies ?? string.Empty,
                    Notes            = dto.Notes         ?? string.Empty
                });
                await _db.SaveChangesAsync();
            }
        }
    }
}
