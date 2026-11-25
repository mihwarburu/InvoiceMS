using InvoiceMS.Application.DTOs.Invoice;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Domain.Enums;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class InvoiceService : IInvoiceService
{
    private readonly AppDbContext          _db;
    private readonly ISystemSettingsService _settings;

    public InvoiceService(AppDbContext db, ISystemSettingsService settings)
    {
        _db      = db;
        _settings = settings;
    }

    private const int InvoicePageSize = 20;

    private IQueryable<Invoice> BuildFilteredQuery(InvoiceFilterDto filter)
    {
        var query = _db.Invoices
            .Include(i => i.Vendor)
            .Include(i => i.Carrier)
            .Include(i => i.Vehicle)
            .Include(i => i.Customer)
            .Include(i => i.BuyFromCustomer)
            .Include(i => i.SellToCustomer)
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
        {
            query = filter.InvoiceType == InvoiceType.Customer
                ? query.Where(i => i.InvoiceType == InvoiceType.Customer || i.InvoiceType == InvoiceType.SandCustomer)
                : filter.InvoiceType == InvoiceType.Vendor
                    ? query.Where(i => i.InvoiceType == InvoiceType.Vendor || i.InvoiceType == InvoiceType.SandCarrier)
                    : query.Where(i => i.InvoiceType == filter.InvoiceType);
        }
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

    // When VendorId holds a carrier ID (Subbase invoices), Vendor navigation is null.
    // This helper batch-fetches carrier names for unresolved VendorIds.
    private async Task<Dictionary<Guid, string>> GetCarrierNamesForVendorIdsAsync(IEnumerable<Invoice> invoices)
    {
        var ids = invoices
            .Where(i => i.Vendor == null && i.VendorId.HasValue)
            .Select(i => i.VendorId!.Value).Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, string>();
        return await _db.Carriers
            .Where(c => ids.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.Name);
    }

    private static string ResolveVendorName(Invoice i, Dictionary<Guid, string> carrierNames)
    {
        if (i.Vendor != null) return i.Vendor.Name;
        if (i.VendorId.HasValue && carrierNames.TryGetValue(i.VendorId.Value, out var cn)) return cn;
        return string.Empty;
    }

    public async Task<List<InvoiceDto>> GetAllAsync(InvoiceFilterDto filter)
    {
        var query = BuildFilteredQuery(filter)
            .OrderBy(i => i.InvoiceNumber.Length)
            .ThenBy(i => i.InvoiceNumber);

        var paged = filter.Page > 0
            ? query.Skip((filter.Page - 1) * InvoicePageSize).Take(InvoicePageSize)
            : query;

        var list = await paged.ToListAsync();
        var carrierNames = await GetCarrierNamesForVendorIdsAsync(list);

        return list.Select(i => new InvoiceDto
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
                VendorName = ResolveVendorName(i, carrierNames),
                CarrierId = i.CarrierId ?? Guid.Empty,
                CarrierName = i.Carrier != null ? i.Carrier.Name : string.Empty,
                VehicleId = i.VehicleId ?? Guid.Empty,
                CarrierVehicleNumber = i.Vehicle != null ? i.Vehicle.PlateNumber : string.Empty,
                PlateNumber = i.PlateNumber,
                CustomerId = i.CustomerId ?? Guid.Empty,
                CustomerName = i.Customer != null ? i.Customer.Name : string.Empty,
                DestinationId   = i.DestinationId,
                DestinationName = i.Destination != null ? i.Destination.Name : null,
                ParentInvoiceId     = i.ParentInvoiceId,
                BuyFromCustomerId   = i.BuyFromCustomerId,
                BuyFromCustomerName = i.BuyFromCustomer != null ? i.BuyFromCustomer.Name : string.Empty,
                BuyPrice            = i.BuyPrice,
                SellToCustomerId    = i.SellToCustomerId,
                SellToCustomerName  = i.SellToCustomer != null ? i.SellToCustomer.Name : string.Empty,
                SalePrice           = i.SalePrice,
                UpdatedAt      = i.UpdatedAt,
                UpdatedByName  = i.UpdatedByName,
                UpdatedByEmail = i.UpdatedByEmail
            }).ToList();
    }

    public async Task<InvoiceDto?> GetByIdAsync(Guid id)
    {
        var i = await _db.Invoices
            .Include(i => i.Vendor)
            .Include(i => i.Carrier)
            .Include(i => i.Vehicle)
            .Include(i => i.Customer)
            .Include(i => i.BuyFromCustomer)
            .Include(i => i.SellToCustomer)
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
            VendorName = i.Vendor?.Name ?? (i.VendorId.HasValue
                ? (await _db.Carriers.FindAsync(i.VendorId.Value))?.Name ?? string.Empty
                : string.Empty),
            CarrierId = i.CarrierId ?? Guid.Empty,
            CarrierName = i.Carrier?.Name ?? string.Empty,
            VehicleId = i.VehicleId ?? Guid.Empty,
            CarrierVehicleNumber = i.Vehicle?.PlateNumber ?? string.Empty,
            PlateNumber = i.PlateNumber,
            CustomerId = i.CustomerId ?? Guid.Empty,
            CustomerName = i.Customer?.Name ?? string.Empty,
            DestinationId       = i.DestinationId,
            DestinationName     = i.Destination?.Name,
            ParentInvoiceId     = i.ParentInvoiceId,
            BuyFromCustomerId   = i.BuyFromCustomerId,
            BuyFromCustomerName = i.BuyFromCustomer?.Name ?? string.Empty,
            BuyPrice            = i.BuyPrice,
            SellToCustomerId    = i.SellToCustomerId,
            SellToCustomerName  = i.SellToCustomer?.Name ?? string.Empty,
            SalePrice           = i.SalePrice
        };
    }

    public async Task<bool> NumberExistsAsync(string number, Guid? excludeId = null, MaterialType? materialType = null)
    {
        var q = _db.Invoices.Where(i => i.InvoiceNumber == number && !i.IsDeleted);
        if (excludeId.HasValue)
            q = q.Where(i => i.Id != excludeId.Value);
        if (materialType.HasValue)
            q = q.Where(i => i.MaterialType == materialType.Value);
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
            .AnyAsync(i => i.InvoiceNumber == dto.InvoiceNumber
                        && i.MaterialType  == dto.MaterialType
                        && !i.IsDeleted);
        if (exists)
            throw new InvalidOperationException(
                $"Invoice number '{dto.InvoiceNumber}' already exists for this material type.");

        // Calculate prices server-side
        var cfg     = await _settings.GetAsync();
        var taxRate = cfg.VatRate / 100m;
        var isBlock = dto.MaterialType == MaterialType.Block;
        var isFood  = dto.MaterialType == MaterialType.Food;

        var total = isFood
            ? (dto.UnitPrice * dto.Weight) + dto.FoodAdditionsPrice
            : dto.UnitPrice * dto.Weight;
        var tax           = (isBlock || isFood) ? 0m : Math.Round(total * taxRate, 2);
        var totalAfterTax = total + tax;

        var invoice = new Invoice
        {
            Id            = Guid.NewGuid(),
            InvoiceNumber = dto.InvoiceNumber,
            InvoiceDate   = dto.InvoiceDate,
            InvoiceType   = dto.InvoiceType,
            MaterialType  = dto.MaterialType,
            Weight        = dto.Weight,
            UnitPrice     = isBlock ? dto.SalePrice : dto.UnitPrice,
            Total         = total,
            Tax           = tax,
            TotalAfterTax = totalAfterTax,
            TransportPrice      = (isBlock || isFood) ? 0 : dto.TransportPrice,
            FoodAdditionsPrice  = isFood ? dto.FoodAdditionsPrice : 0,
            Description      = dto.Description ?? string.Empty,
            ImagePath        = dto.ImagePath,
            Status           = InvoiceStatus.AwaitingOriginal,
            VendorId         = dto.VendorId == Guid.Empty ? null : dto.VendorId,
            CarrierId        = dto.CarrierId == Guid.Empty ? null : dto.CarrierId,
            VehicleId        = dto.VehicleId == Guid.Empty ? null : dto.VehicleId,
            CustomerId       = dto.CustomerId == Guid.Empty ? null : dto.CustomerId,
            DestinationId    = dto.DestinationId,
            BuyFromCustomerId = isBlock ? (dto.BuyFromCustomerId == Guid.Empty ? null : dto.BuyFromCustomerId) : null,
            BuyPrice          = isBlock ? dto.BuyPrice  : 0,
            SellToCustomerId  = isBlock ? (dto.SellToCustomerId == Guid.Empty ? null : dto.SellToCustomerId) : null,
            SalePrice         = isBlock ? dto.SalePrice : 0,
        };

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync();

        if (isBlock)
        {
            // Buy side: CashReceipt reduces what the buy-from customer owes us
            if (invoice.BuyFromCustomerId.HasValue && dto.BuyPrice > 0)
            {
                var buyTotal = dto.Weight * dto.BuyPrice;
                _db.CashReceipts.Add(new CashReceipt
                {
                    Id              = Guid.NewGuid(),
                    ReferenceNumber = dto.InvoiceNumber + "-BUY",
                    Date            = dto.InvoiceDate,
                    PaymentMethod   = Domain.Enums.PaymentMethod.Cash,
                    Amount          = buyTotal,
                    Notes           = $"شراء بلوك — فاتورة {dto.InvoiceNumber}",
                    CustomerId      = invoice.BuyFromCustomerId.Value
                });
                await _db.SaveChangesAsync();
            }

            // Sell side: Customer invoice increases what the sell-to customer owes us
            if (invoice.SellToCustomerId.HasValue && dto.SalePrice > 0)
            {
                var sellTotal        = dto.Weight * dto.SalePrice;
                var sellTax          = Math.Round(sellTotal * taxRate, 2);
                var sellTotalAfterTax = sellTotal + sellTax;
                _db.Invoices.Add(new Invoice
                {
                    Id            = Guid.NewGuid(),
                    InvoiceNumber = dto.InvoiceNumber + "-SELL",
                    InvoiceDate   = dto.InvoiceDate,
                    InvoiceType   = InvoiceType.Customer,
                    MaterialType  = MaterialType.Block,
                    Weight        = dto.Weight,
                    UnitPrice     = dto.SalePrice,
                    Total         = sellTotal,
                    Tax           = sellTax,
                    TotalAfterTax = sellTotalAfterTax,
                    Description   = $"بيع بلوك — فاتورة {dto.InvoiceNumber}",
                    ImagePath     = dto.ImagePath,
                    Status        = InvoiceStatus.AwaitingOriginal,
                    CustomerId    = invoice.SellToCustomerId,
                    ParentInvoiceId = invoice.Id,
                });
                await _db.SaveChangesAsync();
            }
        }
        else if (dto.InvoiceType == InvoiceType.Customer)
        {
            // Auto-create carrier invoice for normal customer invoices
            var isSubbase     = dto.MaterialType == MaterialType.Subbase;
            var cTotal        = isSubbase ? dto.TransportPrice : dto.TransportPrice * dto.Weight;
            var cTax          = isSubbase ? 0m : Math.Round(cTotal * taxRate, 2);
            _db.Invoices.Add(new Invoice
            {
                Id            = Guid.NewGuid(),
                InvoiceNumber = dto.InvoiceNumber + "-T",
                InvoiceDate   = dto.InvoiceDate,
                InvoiceType   = InvoiceType.Carrier,
                MaterialType  = dto.MaterialType,
                Weight        = dto.Weight,
                UnitPrice     = dto.TransportPrice,
                Total         = cTotal,
                Tax           = cTax,
                TotalAfterTax = cTotal + cTax,
                TransportPrice  = dto.TransportPrice,
                Description     = dto.Description ?? string.Empty,
                ImagePath       = dto.ImagePath,
                Status          = InvoiceStatus.AwaitingOriginal,
                VendorId        = dto.VendorId == Guid.Empty ? null : dto.VendorId,
                CarrierId       = dto.CarrierId == Guid.Empty ? null : dto.CarrierId,
                VehicleId       = dto.VehicleId == Guid.Empty ? null : dto.VehicleId,
                CustomerId      = dto.CustomerId == Guid.Empty ? null : dto.CustomerId,
                DestinationId   = dto.DestinationId,
                ParentInvoiceId = invoice.Id
            });
            await _db.SaveChangesAsync();
        }

        return invoice.Id;
    }

    public async Task UpdateAsync(EditInvoiceDto dto, string? editorName = null, string? editorEmail = null)
    {
        var invoice = await _db.Invoices.FindAsync(dto.Id);
        if (invoice == null) return;

        var cfg     = await _settings.GetAsync();
        var taxRate = cfg.VatRate / 100m;
        var isBlock = dto.MaterialType == MaterialType.Block;

        // For Block: total is based on SalePrice (the sell side); buy side is tracked via CashReceipt.
        var effectiveUnitPrice = isBlock ? dto.SalePrice : dto.UnitPrice;
        var total = effectiveUnitPrice * dto.Weight;
        var tax = isBlock ? 0 : Math.Round(total * taxRate, 2);
        var totalAfterTax = total + tax;

        invoice.InvoiceNumber = dto.InvoiceNumber;
        invoice.InvoiceDate = dto.InvoiceDate;
        invoice.MaterialType = dto.MaterialType;
        invoice.Weight = dto.Weight;
        invoice.UnitPrice = effectiveUnitPrice;
        invoice.Total = total;
        invoice.Tax = tax;
        invoice.TotalAfterTax = totalAfterTax;
        invoice.TransportPrice = isBlock ? 0 : dto.TransportPrice;
        invoice.Description = dto.Description ?? string.Empty;
        invoice.VendorId = dto.VendorId == Guid.Empty ? null : dto.VendorId;
        invoice.CarrierId = dto.CarrierId;
        invoice.VehicleId = dto.VehicleId == Guid.Empty ? null : dto.VehicleId;
        invoice.CustomerId    = dto.CustomerId == Guid.Empty ? null : dto.CustomerId;
        invoice.DestinationId = dto.DestinationId;
        invoice.PlateNumber   = dto.PlateNumber ?? string.Empty;

        if (isBlock)
        {
            invoice.BuyFromCustomerId = dto.BuyFromCustomerId == Guid.Empty ? null : dto.BuyFromCustomerId;
            invoice.BuyPrice          = dto.BuyPrice;
            invoice.SellToCustomerId  = dto.SellToCustomerId == Guid.Empty ? null : dto.SellToCustomerId;
            invoice.SalePrice         = dto.SalePrice;
        }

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
                var isSubbaseUpd = dto.MaterialType == MaterialType.Subbase;
                var cTotalUpd    = isSubbaseUpd ? dto.TransportPrice : dto.TransportPrice * dto.Weight;
                var cTaxUpd      = isSubbaseUpd ? 0m : Math.Round(cTotalUpd * taxRate, 2);
                carrierInvoice.InvoiceNumber  = dto.InvoiceNumber + "-T";
                carrierInvoice.InvoiceDate    = dto.InvoiceDate;
                carrierInvoice.MaterialType   = dto.MaterialType;
                carrierInvoice.Weight         = dto.Weight;
                carrierInvoice.UnitPrice      = dto.TransportPrice;
                carrierInvoice.Total          = cTotalUpd;
                carrierInvoice.Tax            = cTaxUpd;
                carrierInvoice.TotalAfterTax  = cTotalUpd + cTaxUpd;
                carrierInvoice.TransportPrice = dto.TransportPrice;
                carrierInvoice.Description    = dto.Description ?? string.Empty;
                carrierInvoice.VendorId       = dto.VendorId == Guid.Empty ? null : dto.VendorId;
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

        if (isBlock)
        {
            // Recreate BUY CashReceipt with updated values
            var buyRef = invoice.InvoiceNumber + "-BUY";
            var existingReceipt = await _db.CashReceipts.FirstOrDefaultAsync(r => r.ReferenceNumber == buyRef);
            if (existingReceipt != null) _db.CashReceipts.Remove(existingReceipt);
            if (invoice.BuyFromCustomerId.HasValue && dto.BuyPrice > 0)
            {
                _db.CashReceipts.Add(new CashReceipt
                {
                    Id              = Guid.NewGuid(),
                    ReferenceNumber = buyRef,
                    Date            = invoice.InvoiceDate,
                    PaymentMethod   = Domain.Enums.PaymentMethod.Cash,
                    Amount          = invoice.Weight * dto.BuyPrice,
                    Notes           = $"شراء بلوك — فاتورة {invoice.InvoiceNumber}",
                    CustomerId      = invoice.BuyFromCustomerId.Value
                });
            }

            // Update SELL child invoice if it exists
            var sellInvoice = await _db.Invoices
                .FirstOrDefaultAsync(i => i.ParentInvoiceId == invoice.Id);
            if (sellInvoice != null && invoice.SellToCustomerId.HasValue && dto.SalePrice > 0)
            {
                var sellTotal = dto.Weight * dto.SalePrice;
                var sellTax   = Math.Round(sellTotal * taxRate, 2);
                sellInvoice.InvoiceDate   = invoice.InvoiceDate;
                sellInvoice.Weight        = invoice.Weight;
                sellInvoice.UnitPrice     = dto.SalePrice;
                sellInvoice.Total         = sellTotal;
                sellInvoice.Tax           = sellTax;
                sellInvoice.TotalAfterTax = sellTotal + sellTax;
                sellInvoice.CustomerId    = invoice.SellToCustomerId;
                sellInvoice.Description   = invoice.Description;
            }
            else if (sellInvoice != null && (!invoice.SellToCustomerId.HasValue || dto.SalePrice == 0))
            {
                _db.Invoices.Remove(sellInvoice);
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

        // Block: remove the buy-side CashReceipt so the customer's balance is restored.
        if (invoice.MaterialType == MaterialType.Block)
        {
            var buyRef = invoice.InvoiceNumber + "-BUY";
            var receipt = await _db.CashReceipts.FirstOrDefaultAsync(r => r.ReferenceNumber == buyRef);
            if (receipt != null)
                _db.CashReceipts.Remove(receipt);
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

        // Block: recreate the buy-side CashReceipt so the customer's balance is re-deducted.
        if (invoice.MaterialType == MaterialType.Block && invoice.BuyFromCustomerId.HasValue && invoice.BuyPrice > 0)
        {
            var buyRef = invoice.InvoiceNumber + "-BUY";
            var alreadyExists = await _db.CashReceipts.AnyAsync(r => r.ReferenceNumber == buyRef);
            if (!alreadyExists)
            {
                _db.CashReceipts.Add(new CashReceipt
                {
                    Id              = Guid.NewGuid(),
                    ReferenceNumber = buyRef,
                    Date            = invoice.InvoiceDate,
                    PaymentMethod   = Domain.Enums.PaymentMethod.Cash,
                    Amount          = invoice.Weight * invoice.BuyPrice,
                    Notes           = $"شراء بلوك — فاتورة {invoice.InvoiceNumber}",
                    CustomerId      = invoice.BuyFromCustomerId.Value
                });
            }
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

        // Block: remove the buy-side CashReceipt permanently.
        if (invoice.MaterialType == MaterialType.Block)
        {
            var buyRef = invoice.InvoiceNumber + "-BUY";
            var receipt = await _db.CashReceipts.FirstOrDefaultAsync(r => r.ReferenceNumber == buyRef);
            if (receipt != null)
                _db.CashReceipts.Remove(receipt);
        }

        if (invoice.CarrierInvoice != null)
            _db.Invoices.Remove(invoice.CarrierInvoice);

        _db.Invoices.Remove(invoice);
        await _db.SaveChangesAsync();
    }

    public async Task<List<InvoiceDto>> GetDeletedAsync()
    {
        var list = await _db.Invoices
            .Include(i => i.Vendor)
            .Include(i => i.Carrier)
            .Include(i => i.Vehicle)
            .Include(i => i.Customer)
            .Include(i => i.Destination)
            .Where(i => i.IsDeleted)
            .OrderByDescending(i => i.DeletedAt)
            .ToListAsync();

        var carrierNames = await GetCarrierNamesForVendorIdsAsync(list);

        return list.Select(i => new InvoiceDto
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
            VendorName = ResolveVendorName(i, carrierNames),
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
        }).ToList();
    }
}
