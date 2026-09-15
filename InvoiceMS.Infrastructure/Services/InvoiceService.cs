using InvoiceMS.Application.DTOs.Invoice;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Domain.Enums;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class InvoiceService : IInvoiceService
{
    private readonly AppDbContext _db;
    private const decimal TaxRate = 0.15m;

    public InvoiceService(AppDbContext db)
    {
        _db = db;
    }

    private const int InvoicePageSize = 20;

    private IQueryable<Invoice> BuildFilteredQuery(InvoiceFilterDto filter)
    {
        var query = _db.Invoices
            .Include(i => i.Vendor)
            .Include(i => i.Carrier)
            .Include(i => i.Vehicle)
            .Include(i => i.Customer)
            .Include(i => i.Destination)
            .Where(i => !i.IsDeleted)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.InvoiceNumber))
            query = query.Where(i => i.InvoiceNumber.Contains(filter.InvoiceNumber));
        if (filter.VendorId.HasValue)
            query = query.Where(i => i.VendorId == filter.VendorId);
        if (filter.CarrierId.HasValue)
            query = query.Where(i => i.CarrierId == filter.CarrierId);
        if (filter.CustomerId.HasValue)
            query = query.Where(i => i.CustomerId == filter.CustomerId);
        if (filter.Status.HasValue)
            query = query.Where(i => i.Status == filter.Status);
        if (filter.InvoiceType.HasValue)
            query = query.Where(i => i.InvoiceType == filter.InvoiceType);
        if (filter.MaterialType.HasValue)
            query = query.Where(i => i.MaterialType == filter.MaterialType);
        if (filter.DateFrom.HasValue)
            query = query.Where(i => i.InvoiceDate >= filter.DateFrom);
        if (filter.DateTo.HasValue)
            query = query.Where(i => i.InvoiceDate <= filter.DateTo);

        return query;
    }

    public async Task<int> CountAsync(InvoiceFilterDto filter)
        => await BuildFilteredQuery(filter).CountAsync();

    public async Task<decimal> GetTotalAsync(InvoiceFilterDto filter)
        => await BuildFilteredQuery(filter).SumAsync(i => i.Total);

    public async Task<List<InvoiceDto>> GetAllAsync(InvoiceFilterDto filter)
    {
        var query = BuildFilteredQuery(filter)
            .OrderBy(i => i.InvoiceNumber.Length)
            .ThenBy(i => i.InvoiceNumber);

        var paged = filter.Page > 0
            ? query.Skip((filter.Page - 1) * InvoicePageSize).Take(InvoicePageSize)
            : query;

        return await paged.Select(i => new InvoiceDto
            {
                Id = i.Id,
                InvoiceNumber = i.InvoiceNumber,
                InvoiceDate = i.InvoiceDate,
                InvoiceType = i.InvoiceType,
                MaterialType = i.MaterialType,
                Weight = i.Weight,
                UnitPrice = i.UnitPrice,
                Total = i.Total,
                Tax = i.Tax,
                TotalAfterTax = i.TotalAfterTax,
                TransportPrice = i.TransportPrice,
                Description = i.Description,
                ImagePath = i.ImagePath,
                Status = i.Status,
                VendorId = i.VendorId ?? Guid.Empty,
                VendorName = i.Vendor != null ? i.Vendor.Name : string.Empty,
                CarrierId = i.CarrierId ?? Guid.Empty,
                CarrierName = i.Carrier != null ? i.Carrier.Name : string.Empty,
                VehicleId = i.VehicleId ?? Guid.Empty,
                CarrierVehicleNumber = i.Vehicle != null ? i.Vehicle.PlateNumber : string.Empty,
                PlateNumber = i.PlateNumber,
                CustomerId = i.CustomerId ?? Guid.Empty,
                CustomerName = i.Customer != null ? i.Customer.Name : string.Empty,
                DestinationId   = i.DestinationId,
                DestinationName = i.Destination != null ? i.Destination.Name : null,
                ParentInvoiceId = i.ParentInvoiceId,
                UpdatedAt      = i.UpdatedAt,
                UpdatedByName  = i.UpdatedByName,
                UpdatedByEmail = i.UpdatedByEmail
            }).ToListAsync();
    }

    public async Task<InvoiceDto?> GetByIdAsync(Guid id)
    {
        var i = await _db.Invoices
            .Include(i => i.Vendor)
            .Include(i => i.Carrier)
            .Include(i => i.Vehicle)
            .Include(i => i.Customer)
            .Include(i => i.Destination)
            .Include(i => i.MatchingLog)
            .FirstOrDefaultAsync(i => i.Id == id && !i.IsDeleted);

        if (i == null) return null;

        return new InvoiceDto
        {
            Id = i.Id,
            InvoiceNumber = i.InvoiceNumber,
            InvoiceDate = i.InvoiceDate,
            InvoiceType = i.InvoiceType,
            MaterialType = i.MaterialType,
            Weight = i.Weight,
            UnitPrice = i.UnitPrice,
            Total = i.Total,
            Tax = i.Tax,
            TotalAfterTax = i.TotalAfterTax,
            TransportPrice = i.TransportPrice,
            Description = i.Description,
            ImagePath = i.ImagePath,
            Status = i.Status,
            VendorId = i.VendorId ?? Guid.Empty,
            VendorName = i.Vendor?.Name ?? string.Empty,
            CarrierId = i.CarrierId ?? Guid.Empty,
            CarrierName = i.Carrier?.Name ?? string.Empty,
            VehicleId = i.VehicleId ?? Guid.Empty,
            CarrierVehicleNumber = i.Vehicle?.PlateNumber ?? string.Empty,
            PlateNumber = i.PlateNumber,
            CustomerId = i.CustomerId ?? Guid.Empty,
            CustomerName = i.Customer?.Name ?? string.Empty,
            DestinationId   = i.DestinationId,
            DestinationName = i.Destination?.Name,
            ParentInvoiceId = i.ParentInvoiceId
        };
    }

    public async Task<bool> NumberExistsAsync(string number, Guid? excludeId = null)
    {
        var q = _db.Invoices.Where(i => i.InvoiceNumber == number && !i.IsDeleted);
        if (excludeId.HasValue)
            q = q.Where(i => i.Id != excludeId.Value);
        return await q.AnyAsync();
    }

    public async Task<string> GetNextNumberAsync()
    {
        const int startAt = 6900;

        // Only consider purely numeric invoice numbers (exclude e.g. "6901-T")
        var numbers = await _db.Invoices
            .Where(i => !i.IsDeleted)
            .Select(i => i.InvoiceNumber)
            .ToListAsync();

        var max = numbers
            .Where(n => int.TryParse(n, out _))
            .Select(n => int.Parse(n))
            .DefaultIfEmpty(startAt - 1)
            .Max();

        return (max + 1).ToString();
    }

    public async Task<Guid> CreateAsync(CreateInvoiceDto dto)
    {
        var exists = await _db.Invoices
            .AnyAsync(i => i.InvoiceNumber == dto.InvoiceNumber && !i.IsDeleted);
        if (exists)
            throw new InvalidOperationException(
                $"Invoice number '{dto.InvoiceNumber}' already exists.");

        // Calculate prices server-side
        var total = dto.UnitPrice * dto.Weight;
        var tax = Math.Round(total * TaxRate, 2);
        var totalAfterTax = total + tax;

        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            InvoiceNumber = dto.InvoiceNumber,
            InvoiceDate = dto.InvoiceDate,
            InvoiceType = dto.InvoiceType,
            MaterialType = dto.MaterialType,
            Weight = dto.Weight,
            UnitPrice = dto.UnitPrice,
            Total = total,
            Tax = tax,
            TotalAfterTax = totalAfterTax,
            TransportPrice = dto.TransportPrice,
            Description = dto.Description ?? string.Empty,
            ImagePath = dto.ImagePath,
            Status = InvoiceStatus.AwaitingOriginal,
            VendorId = dto.VendorId == Guid.Empty ? null : dto.VendorId,
            CarrierId = dto.CarrierId,
            VehicleId = dto.VehicleId,
            CustomerId = dto.CustomerId == Guid.Empty ? null : dto.CustomerId,
            DestinationId = dto.DestinationId
        };

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync();

        // Auto-create carrier invoice for customer invoices
        if (dto.InvoiceType == InvoiceType.Customer)
        {
            var carrierTotal = dto.TransportPrice * dto.Weight;
            var carrierTax = Math.Round(carrierTotal * TaxRate, 2);
            var carrierInvoice = new Invoice
            {
                Id = Guid.NewGuid(),
                InvoiceNumber = dto.InvoiceNumber + "-T",
                InvoiceDate = dto.InvoiceDate,
                InvoiceType = InvoiceType.Carrier,
                MaterialType = dto.MaterialType,
                Weight = dto.Weight,
                UnitPrice = dto.TransportPrice,
                Total = carrierTotal,
                Tax = carrierTax,
                TotalAfterTax = carrierTotal + carrierTax,
                TransportPrice = dto.TransportPrice,
                Description = dto.Description ?? string.Empty,
                ImagePath = dto.ImagePath,
                Status = InvoiceStatus.AwaitingOriginal,
                VendorId = dto.VendorId,
                CarrierId = dto.CarrierId,
                VehicleId = dto.VehicleId,
                CustomerId = dto.CustomerId == Guid.Empty ? null : dto.CustomerId,
                DestinationId = dto.DestinationId,
                ParentInvoiceId = invoice.Id
            };

            _db.Invoices.Add(carrierInvoice);
            await _db.SaveChangesAsync();
        }

        return invoice.Id;
    }

    public async Task UpdateAsync(EditInvoiceDto dto, string? editorName = null, string? editorEmail = null)
    {
        var invoice = await _db.Invoices.FindAsync(dto.Id);
        if (invoice == null) return;

        var total = dto.UnitPrice * dto.Weight;
        var tax = Math.Round(total * TaxRate, 2);
        var totalAfterTax = total + tax;

        invoice.InvoiceNumber = dto.InvoiceNumber;
        invoice.InvoiceDate = dto.InvoiceDate;
        invoice.MaterialType = dto.MaterialType;
        invoice.Weight = dto.Weight;
        invoice.UnitPrice = dto.UnitPrice;
        invoice.Total = total;
        invoice.Tax = tax;
        invoice.TotalAfterTax = totalAfterTax;
        invoice.TransportPrice = dto.TransportPrice;
        invoice.Description = dto.Description ?? string.Empty;
        invoice.VendorId = dto.VendorId == Guid.Empty ? null : dto.VendorId;
        invoice.CarrierId = dto.CarrierId;
        invoice.VehicleId = dto.VehicleId == Guid.Empty ? null : dto.VehicleId;
        invoice.CustomerId    = dto.CustomerId == Guid.Empty ? null : dto.CustomerId;
        invoice.DestinationId = dto.DestinationId;
        invoice.PlateNumber   = dto.PlateNumber ?? string.Empty;

        if (!string.IsNullOrEmpty(dto.ImagePath))
            invoice.ImagePath = dto.ImagePath;

        invoice.UpdatedAt      = DateTime.UtcNow;
        invoice.UpdatedByName  = editorName;
        invoice.UpdatedByEmail = editorEmail;

        if (invoice.InvoiceType == InvoiceType.Customer)
        {
            var carrierInvoice = await _db.Invoices
                .FirstOrDefaultAsync(i => i.ParentInvoiceId == invoice.Id && i.InvoiceType == InvoiceType.Carrier);

            if (carrierInvoice != null)
            {
                var carrierTotal = dto.TransportPrice * dto.Weight;
                var carrierTax = Math.Round(carrierTotal * TaxRate, 2);

                carrierInvoice.InvoiceNumber  = dto.InvoiceNumber + "-T";
                carrierInvoice.InvoiceDate    = dto.InvoiceDate;
                carrierInvoice.MaterialType   = dto.MaterialType;
                carrierInvoice.Weight         = dto.Weight;
                carrierInvoice.UnitPrice      = dto.TransportPrice;
                carrierInvoice.Total          = carrierTotal;
                carrierInvoice.Tax            = carrierTax;
                carrierInvoice.TotalAfterTax  = carrierTotal + carrierTax;
                carrierInvoice.TransportPrice = dto.TransportPrice;
                carrierInvoice.Description    = dto.Description ?? string.Empty;
                carrierInvoice.VendorId       = dto.VendorId;
                carrierInvoice.CarrierId      = dto.CarrierId;
                carrierInvoice.VehicleId      = dto.VehicleId;
                carrierInvoice.CustomerId     = dto.CustomerId == Guid.Empty ? null : dto.CustomerId;
                carrierInvoice.DestinationId  = dto.DestinationId;

                if (!string.IsNullOrEmpty(dto.ImagePath))
                    carrierInvoice.ImagePath = dto.ImagePath;
            }
        }

        if (invoice.InvoiceType == InvoiceType.SandCustomer)
        {
            var sandCarrier = await _db.Invoices
                .FirstOrDefaultAsync(i => i.ParentInvoiceId == invoice.Id && i.InvoiceType == InvoiceType.SandCarrier);

            if (sandCarrier != null)
            {
                sandCarrier.InvoiceNumber  = invoice.InvoiceNumber;
                sandCarrier.InvoiceDate    = invoice.InvoiceDate;
                sandCarrier.Weight         = invoice.Weight;
                sandCarrier.PlateNumber    = invoice.PlateNumber;
                sandCarrier.DestinationId  = invoice.DestinationId;
                sandCarrier.CarrierId      = dto.CarrierId;
                sandCarrier.Description    = invoice.Description;

                if (!string.IsNullOrEmpty(dto.ImagePath))
                    sandCarrier.ImagePath = dto.ImagePath;
            }
        }

        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var invoice = await _db.Invoices
            .Include(i => i.CarrierInvoice)
            .FirstOrDefaultAsync(i => i.Id == id && !i.IsDeleted);

        if (invoice == null) return;

        invoice.IsDeleted = true;
        invoice.DeletedAt = DateTime.UtcNow;

        if (invoice.CarrierInvoice != null)
        {
            invoice.CarrierInvoice.IsDeleted = true;
            invoice.CarrierInvoice.DeletedAt = DateTime.UtcNow;
        }

        if (invoice.InvoiceType == InvoiceType.Vendor && !string.IsNullOrWhiteSpace(invoice.InvoiceNumber))
        {
            var orders = await _db.LoadingOrders
                .Where(o => o.ReceiptNumber == invoice.InvoiceNumber && o.IsMatched)
                .ToListAsync();
            foreach (var o in orders) { o.IsMatched = false; o.MatchedAt = null; }
        }

        await _db.SaveChangesAsync();
    }

    public async Task RestoreAsync(Guid id)
    {
        var invoice = await _db.Invoices
            .Include(i => i.CarrierInvoice)
            .FirstOrDefaultAsync(i => i.Id == id && i.IsDeleted);

        if (invoice == null) return;

        invoice.IsDeleted = false;
        invoice.DeletedAt = null;

        if (invoice.CarrierInvoice != null)
        {
            invoice.CarrierInvoice.IsDeleted = false;
            invoice.CarrierInvoice.DeletedAt = null;
        }

        if (invoice.InvoiceType == InvoiceType.Vendor && !string.IsNullOrWhiteSpace(invoice.InvoiceNumber))
        {
            var orders = await _db.LoadingOrders
                .Where(o => o.ReceiptNumber == invoice.InvoiceNumber && !o.IsMatched)
                .ToListAsync();
            foreach (var o in orders) { o.IsMatched = true; o.MatchedAt = DateTime.UtcNow; }
        }

        await _db.SaveChangesAsync();
    }

    public async Task PermanentDeleteAsync(Guid id)
    {
        var invoice = await _db.Invoices
            .Include(i => i.CarrierInvoice)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (invoice == null) return;

        if (invoice.InvoiceType == InvoiceType.Vendor && !string.IsNullOrWhiteSpace(invoice.InvoiceNumber))
        {
            var orders = await _db.LoadingOrders
                .Where(o => o.ReceiptNumber == invoice.InvoiceNumber && o.IsMatched)
                .ToListAsync();
            foreach (var o in orders) { o.IsMatched = false; o.MatchedAt = null; }
        }

        if (invoice.CarrierInvoice != null)
            _db.Invoices.Remove(invoice.CarrierInvoice);

        _db.Invoices.Remove(invoice);
        await _db.SaveChangesAsync();
    }

    public async Task<List<InvoiceDto>> GetDeletedAsync()
    {
        return await _db.Invoices
            .Include(i => i.Vendor)
            .Include(i => i.Carrier)
            .Include(i => i.Vehicle)
            .Include(i => i.Customer)
            .Include(i => i.Destination)
            .Where(i => i.IsDeleted)
            .OrderByDescending(i => i.DeletedAt)
            .Select(i => new InvoiceDto
            {
                Id = i.Id,
                InvoiceNumber = i.InvoiceNumber,
                InvoiceDate = i.InvoiceDate,
                InvoiceType = i.InvoiceType,
                MaterialType = i.MaterialType,
                Weight = i.Weight,
                UnitPrice = i.UnitPrice,
                Total = i.Total,
                Tax = i.Tax,
                TotalAfterTax = i.TotalAfterTax,
                Description = i.Description,
                ImagePath = i.ImagePath,
                Status = i.Status,
                VendorId = i.VendorId ?? Guid.Empty,
                VendorName = i.Vendor != null ? i.Vendor.Name : string.Empty,
                CarrierId = i.CarrierId ?? Guid.Empty,
                CarrierName = i.Carrier != null ? i.Carrier.Name : string.Empty,
                VehicleId = i.VehicleId ?? Guid.Empty,
                CarrierVehicleNumber = i.Vehicle != null ? i.Vehicle.PlateNumber : string.Empty,
                PlateNumber = i.PlateNumber,
                CustomerId = i.CustomerId ?? Guid.Empty,
                CustomerName = i.Customer != null ? i.Customer.Name : string.Empty,
                DestinationId   = i.DestinationId,
                DestinationName = i.Destination != null ? i.Destination.Name : null,
                ParentInvoiceId = i.ParentInvoiceId
            })
            .ToListAsync();
    }
}
