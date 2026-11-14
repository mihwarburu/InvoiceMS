using InvoiceMS.Application.DTOs.Invoice;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Domain.Enums;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class SandInvoiceService : ISandInvoiceService
{
    private readonly AppDbContext          _db;
    private readonly ISystemSettingsService _settings;

    public SandInvoiceService(AppDbContext db, ISystemSettingsService settings)
    {
        _db      = db;
        _settings = settings;
    }

    public async Task<Guid> CreateAsync(CreateSandInvoiceDto dto)
    {
        var exists = await _db.Invoices
            .AnyAsync(i => i.InvoiceNumber == dto.InvoiceNumber && !i.IsDeleted);
        if (exists)
            throw new InvalidOperationException(
                $"Invoice number '{dto.InvoiceNumber}' already exists.");

        var taxRate      = (await _settings.GetAsync()).VatRate / 100m;
        var clientTotal  = dto.SalePrice * dto.Quantity;
        var clientTax    = Math.Round(clientTotal * taxRate, 2);

        var carrierTotal = dto.CarryPrice * dto.Quantity;
        var carrierTax   = dto.CarrierTaxIncluded ? Math.Round(carrierTotal * taxRate, 2) : 0m;

        var clientId = Guid.NewGuid();

        var carrierId = dto.CarrierId == Guid.Empty ? null : dto.CarrierId;
        var vehicleId = dto.VehicleId == Guid.Empty ? null : dto.VehicleId;

        var destinationId = dto.DestinationId == Guid.Empty ? null : dto.DestinationId;

        var clientInvoice = new Invoice
        {
            Id            = clientId,
            InvoiceNumber = dto.InvoiceNumber,
            InvoiceDate   = dto.InvoiceDate,
            InvoiceType   = InvoiceType.SandCustomer,
            MaterialType  = MaterialType.Sand,
            PlateNumber   = dto.PlateNumber,
            Weight        = dto.Quantity,
            UnitPrice     = dto.SalePrice,
            Total         = clientTotal,
            Tax           = clientTax,
            TotalAfterTax = clientTotal + clientTax,
            CustomerId    = dto.CustomerId,
            CarrierId     = carrierId,
            VehicleId     = vehicleId,
            DestinationId = destinationId,
            Status        = InvoiceStatus.AwaitingOriginal,
            Description   = dto.Description ?? string.Empty,
        };

        var carrierInvoice = new Invoice
        {
            Id              = Guid.NewGuid(),
            InvoiceNumber   = dto.InvoiceNumber,
            InvoiceDate     = dto.InvoiceDate,
            InvoiceType     = InvoiceType.SandCarrier,
            MaterialType    = MaterialType.Sand,
            PlateNumber     = dto.PlateNumber,
            Weight          = dto.Quantity,
            UnitPrice       = dto.CarryPrice,
            Total           = carrierTotal,
            Tax             = carrierTax,
            TotalAfterTax   = carrierTotal + carrierTax,
            CustomerId      = dto.CustomerId,
            CarrierId       = carrierId,
            VehicleId       = vehicleId,
            DestinationId   = destinationId,
            Status          = InvoiceStatus.AwaitingOriginal,
            Description     = dto.Description ?? string.Empty,
            ParentInvoiceId = clientId,
        };

        _db.Invoices.Add(clientInvoice);
        _db.Invoices.Add(carrierInvoice);
        await _db.SaveChangesAsync();

        return clientId;
    }
}
