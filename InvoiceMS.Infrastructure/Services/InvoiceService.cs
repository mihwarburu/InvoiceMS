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

    public InvoiceService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<InvoiceDto>> GetAllAsync(InvoiceFilterDto filter)
    {
        var query = _db.Invoices
            .Include(i => i.Vendor)
            .Include(i => i.Carrier)
            .Include(i => i.Vehicle)
            .Include(i => i.Customer)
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

        if (filter.DateFrom.HasValue)
            query = query.Where(i => i.InvoiceDate >= filter.DateFrom);

        if (filter.DateTo.HasValue)
            query = query.Where(i => i.InvoiceDate <= filter.DateTo);

        return await query
            .OrderByDescending(i => i.InvoiceDate)
            .Select(i => new InvoiceDto
            {
                Id = i.Id,
                InvoiceNumber = i.InvoiceNumber,
                InvoiceDate = i.InvoiceDate,
                InvoiceType = i.InvoiceType,
                MaterialType = i.MaterialType,
                TotalAmount = i.TotalPrice,
                UnitPrice = i.UnitPrice,
                TaxAmount = i.TaxAmount,
                PriceAfterTax = i.PriceAfterTax,
                TransportPrice = i.TransportPrice,
                Description = i.Description,
                ImagePath = i.ImagePath,
                Status = i.Status,
                VendorId = i.VendorId,
                VendorName = i.Vendor.Name,
                CarrierId = i.CarrierId,
                CarrierName = i.Carrier.Name,
                VehicleId = i.VehicleId,
                CarrierVehicleNumber = i.Vehicle.PlateNumber,
                CustomerId = i.CustomerId ?? Guid.Empty,
                CustomerName = i.Customer != null ? i.Customer.Name : string.Empty,
                ParentInvoiceId = i.ParentInvoiceId
            }).ToListAsync();
    }

    public async Task<InvoiceDto?> GetByIdAsync(Guid id)
    {
        var i = await _db.Invoices
            .Include(i => i.Vendor)
            .Include(i => i.Carrier)
            .Include(i => i.Vehicle)
            .Include(i => i.Customer)
            .Include(i => i.MatchingLog)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (i == null) return null;

        return new InvoiceDto
        {
            Id = i.Id,
            InvoiceNumber = i.InvoiceNumber,
            InvoiceDate = i.InvoiceDate,
            InvoiceType = i.InvoiceType,
            MaterialType = i.MaterialType,
            TotalAmount = i.TotalPrice,
            UnitPrice = i.UnitPrice,
            TaxAmount = i.TaxAmount,
            PriceAfterTax = i.PriceAfterTax,
            TransportPrice = i.TransportPrice,
            Description = i.Description,
            ImagePath = i.ImagePath,
            Status = i.Status,
            VendorId = i.VendorId,
            VendorName = i.Vendor.Name,
            CarrierId = i.CarrierId,
            CarrierName = i.Carrier.Name,
            VehicleId = i.VehicleId,
            CarrierVehicleNumber = i.Vehicle.PlateNumber,
            CustomerId = i.CustomerId ?? Guid.Empty,
            CustomerName = i.Customer != null ? i.Customer.Name : string.Empty,
            ParentInvoiceId = i.ParentInvoiceId
        };
    }

    public async Task<Guid> CreateAsync(CreateInvoiceDto dto)
    {
        var exists = await _db.Invoices
            .AnyAsync(i => i.InvoiceNumber == dto.InvoiceNumber);
        if (exists)
            throw new InvalidOperationException(
                $"Invoice number '{dto.InvoiceNumber}' already exists.");

        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            InvoiceNumber = dto.InvoiceNumber,
            InvoiceDate = dto.InvoiceDate,
            InvoiceType = dto.InvoiceType,
            MaterialType = dto.MaterialType,
            TotalPrice = dto.TotalAmount,
            UnitPrice = dto.UnitPrice,
            TaxAmount = dto.TaxAmount,
            PriceAfterTax = dto.PriceAfterTax,
            TransportPrice = dto.TransportPrice,
            Description = dto.Description,
            ImagePath = dto.ImagePath,
            Status = InvoiceStatus.AwaitingOriginal,
            VendorId = dto.VendorId,
            CarrierId = dto.CarrierId,
            VehicleId = dto.VehicleId,
            CustomerId = dto.CustomerId == Guid.Empty ? null : dto.CustomerId
        };

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync();

        if (dto.InvoiceType == InvoiceType.Customer)
        {
            var carrierInvoice = new Invoice
            {
                Id = Guid.NewGuid(),
                InvoiceNumber = dto.InvoiceNumber + "-T",
                InvoiceDate = dto.InvoiceDate,
                InvoiceType = InvoiceType.Carrier,
                MaterialType = dto.MaterialType,
                TotalPrice = dto.TransportPrice ?? 0,
                TransportPrice = dto.TransportPrice,
                Description = dto.Description,
                ImagePath = dto.ImagePath,
                Status = InvoiceStatus.AwaitingOriginal,
                VendorId = dto.VendorId,
                CarrierId = dto.CarrierId,
                VehicleId = dto.VehicleId,
                CustomerId = dto.CustomerId == Guid.Empty ? null : dto.CustomerId,
                ParentInvoiceId = invoice.Id
            };

            _db.Invoices.Add(carrierInvoice);
            await _db.SaveChangesAsync();
        }

        return invoice.Id;
    }

    public async Task UpdateAsync(EditInvoiceDto dto)
    {
        var invoice = await _db.Invoices.FindAsync(dto.Id);
        if (invoice == null) return;

        invoice.InvoiceNumber = dto.InvoiceNumber;
        invoice.InvoiceDate = dto.InvoiceDate;
        invoice.MaterialType = dto.MaterialType;
        invoice.TotalPrice = dto.TotalAmount;
        invoice.UnitPrice = dto.UnitPrice;
        invoice.TaxAmount = dto.TaxAmount;
        invoice.PriceAfterTax = dto.PriceAfterTax;
        invoice.TransportPrice = dto.TransportPrice;
        invoice.Description = dto.Description;
        invoice.VendorId = dto.VendorId;
        invoice.CarrierId = dto.CarrierId;
        invoice.VehicleId = dto.VehicleId;
        invoice.CustomerId = dto.CustomerId == Guid.Empty ? null : dto.CustomerId;

        if (!string.IsNullOrEmpty(dto.ImagePath))
            invoice.ImagePath = dto.ImagePath;

        await _db.SaveChangesAsync();
    }
}
