using InvoiceMS.Domain.Entities;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Data;

public class AppDbContext : IdentityDbContext<IdentityUser>, IDataProtectionKeyContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;

    public DbSet<Vendor> Vendors { get; set; }
    public DbSet<Carrier> Carriers { get; set; }
    public DbSet<Vehicle> Vehicles { get; set; }
    public DbSet<Customer> Customers { get; set; }
    public DbSet<Invoice> Invoices { get; set; }
    public DbSet<MatchingLog>  MatchingLogs  { get; set; }
    public DbSet<AuditLog>    AuditLogs     { get; set; }
    public DbSet<CashReceipt>   CashReceipts   { get; set; }
    public DbSet<VendorPayment> VendorPayments { get; set; }
    public DbSet<CarrierPayment> CarrierPayments { get; set; }
    public DbSet<CustomerMaterialPrice> CustomerMaterialPrices { get; set; }
    public DbSet<LoadingOrder>        LoadingOrders        { get; set; }
    public DbSet<LoadingOrderItem>    LoadingOrderItems    { get; set; }
    public DbSet<BreakEvenConfig>   BreakEvenConfigs  { get; set; }
    public DbSet<BreakEvenSettings> BreakEvenSettings { get; set; }
    public DbSet<SandDestination>     SandDestinations     { get; set; }
    public DbSet<EquipmentCompany>    EquipmentCompanies   { get; set; }
    public DbSet<Equipment>           Equipments           { get; set; }
    public DbSet<EquipmentCard>       EquipmentCards       { get; set; }
    public DbSet<EquipmentCardDay>    EquipmentCardDays    { get; set; }
    public DbSet<Location>                  Locations                  { get; set; }
    public DbSet<EquipmentCompanyPayment>   EquipmentCompanyPayments   { get; set; }
    public DbSet<KpiTarget>                 KpiTargets                 { get; set; }
    public DbSet<Employee>                  Employees                  { get; set; }
    public DbSet<EmployeeAdvance>           EmployeeAdvances           { get; set; }
    public DbSet<DailyReport>              DailyReports               { get; set; }
    public DbSet<DailyReportTask>          DailyReportTasks           { get; set; }
    public DbSet<WeeklyReport>             WeeklyReports              { get; set; }
    public DbSet<AccountNode>              AccountNodes               { get; set; }
    public DbSet<JournalEntry>             JournalEntries             { get; set; }
    public DbSet<JournalEntryLine>         JournalEntryLines          { get; set; }
    public DbSet<FixedAsset>               FixedAssets                { get; set; }
    public DbSet<FixedAssetDepreciation>   FixedAssetDepreciations    { get; set; }
    public DbSet<Bank>                     Banks                      { get; set; }
    public DbSet<CostCenter>               CostCenters                { get; set; }
    public DbSet<SystemSettings>           SystemSettings             { get; set; }
    public DbSet<PartyImportedBalance>     PartyImportedBalances      { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<KpiTarget>(e =>
        {
            e.HasKey(k => k.Key);
            e.Property(k => k.Key).HasMaxLength(60);
        });

        modelBuilder.Entity<Vendor>(e =>
        {
            e.HasKey(v => v.Id);
            e.Property(v => v.Name).IsRequired().HasMaxLength(200);
            e.Property(v => v.TaxId).HasMaxLength(50);
            e.HasIndex(v => v.Name);
        });

        modelBuilder.Entity<Carrier>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).IsRequired().HasMaxLength(200);
            e.Property(c => c.NationalId).HasMaxLength(50);
            e.HasIndex(c => c.Name);
            e.HasOne(c => c.Vendor)
             .WithMany()
             .HasForeignKey(c => c.VendorId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Vehicle>(e =>
        {
            e.HasKey(v => v.Id);
            e.Property(v => v.PlateNumber).IsRequired().HasMaxLength(50);
            e.HasIndex(v => new { v.PlateNumber, v.CarrierId }).IsUnique();
            e.HasOne(v => v.Carrier)
             .WithMany(c => c.Vehicles)
             .HasForeignKey(v => v.CarrierId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Customer>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).IsRequired().HasMaxLength(200);
            e.Property(c => c.TaxId).HasMaxLength(50);
            e.HasIndex(c => c.Name);
        });

        modelBuilder.Entity<Invoice>(e =>
        {
            e.HasKey(i => i.Id);
            e.Property(i => i.InvoiceNumber).IsRequired().HasMaxLength(100);
            e.Property(i => i.Weight).HasColumnType("decimal(18,3)");
            e.Property(i => i.UnitPrice).HasColumnType("decimal(18,2)");
            e.Property(i => i.Total).HasColumnType("decimal(18,2)");
            e.Property(i => i.Tax).HasColumnType("decimal(18,2)");
            e.Property(i => i.TotalAfterTax).HasColumnType("decimal(18,2)");
            e.Property(i => i.TransportPrice).HasColumnType("decimal(18,2)");
            e.Property(i => i.PlateNumber).HasMaxLength(100);
            e.Property(i => i.Status).HasConversion<string>();
            e.Property(i => i.InvoiceType).HasConversion<string>();
            e.Property(i => i.MaterialType).HasConversion<string>();

            e.HasIndex(i => i.InvoiceNumber);
            e.HasIndex(i => i.Status);
            e.HasIndex(i => i.InvoiceType);
            e.HasIndex(i => i.VendorId);
            e.HasIndex(i => i.CarrierId);
            e.HasIndex(i => i.VehicleId);
            e.HasIndex(i => i.CustomerId);

            e.HasOne(i => i.Vendor)
             .WithMany(v => v.Invoices)
             .HasForeignKey(i => i.VendorId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(i => i.Carrier)
             .WithMany(c => c.Invoices)
             .HasForeignKey(i => i.CarrierId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(i => i.Vehicle)
             .WithMany(v => v.Invoices)
             .HasForeignKey(i => i.VehicleId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(i => i.Customer)
             .WithMany(c => c.Invoices)
             .HasForeignKey(i => i.CustomerId)
             .OnDelete(DeleteBehavior.Restrict);

            e.Property(i => i.BuyPrice).HasColumnType("decimal(18,2)");
            e.Property(i => i.SalePrice).HasColumnType("decimal(18,2)");

            e.HasOne(i => i.BuyFromCustomer)
             .WithMany()
             .HasForeignKey(i => i.BuyFromCustomerId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(i => i.SellToCustomer)
             .WithMany()
             .HasForeignKey(i => i.SellToCustomerId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(i => i.Destination)
             .WithMany(d => d.Invoices)
             .HasForeignKey(i => i.DestinationId)
             .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(i => i.ParentInvoice)
             .WithOne(i => i.CarrierInvoice)
             .HasForeignKey<Invoice>(i => i.ParentInvoiceId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SandDestination>(e =>
        {
            e.HasKey(d => d.Id);
            e.Property(d => d.Name).IsRequired().HasMaxLength(200);
            e.HasIndex(d => d.Name).IsUnique();
        });

        modelBuilder.Entity<MatchingLog>(e =>
        {
            e.HasKey(m => m.Id);
            e.HasOne(m => m.Invoice)
             .WithOne(i => i.MatchingLog)
             .HasForeignKey<MatchingLog>(m => m.InvoiceId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditLog>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.UserId).HasMaxLength(450);
            e.Property(a => a.UserEmail).HasMaxLength(256);
            e.Property(a => a.UserName).HasMaxLength(256);
            e.Property(a => a.Action).HasMaxLength(50);
            e.Property(a => a.EntityType).HasMaxLength(100);
            e.Property(a => a.EntityId).HasMaxLength(100);
            e.Property(a => a.EntityName).HasMaxLength(256);
            e.HasIndex(a => a.Timestamp);
            e.HasIndex(a => a.UserId);
        });

        modelBuilder.Entity<CashReceipt>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.ReferenceNumber).IsRequired().HasMaxLength(100);
            e.Property(r => r.Amount).HasColumnType("decimal(18,2)");
            e.Property(r => r.Notes).HasMaxLength(500);
            e.Property(r => r.PaymentMethod).HasConversion<string>();
            e.HasIndex(r => r.CustomerId);
            e.HasIndex(r => r.Date);
            e.HasOne(r => r.Customer)
             .WithMany()
             .HasForeignKey(r => r.CustomerId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<VendorPayment>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.ReferenceNumber).IsRequired().HasMaxLength(100);
            e.Property(p => p.Amount).HasColumnType("decimal(18,2)");
            e.Property(p => p.Notes).HasMaxLength(500);
            e.Property(p => p.PaymentMethod).HasConversion<string>();
            e.HasIndex(p => p.VendorId);
            e.HasIndex(p => p.Date);
            e.HasOne(p => p.Vendor)
             .WithMany()
             .HasForeignKey(p => p.VendorId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CarrierPayment>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.ReferenceNumber).IsRequired().HasMaxLength(100);
            e.Property(p => p.Amount).HasColumnType("decimal(18,2)");
            e.Property(p => p.Notes).HasMaxLength(500);
            e.Property(p => p.PaymentMethod).HasConversion<string>();
            e.HasIndex(p => p.CarrierId);
            e.HasIndex(p => p.Date);
            e.HasOne(p => p.Carrier)
             .WithMany()
             .HasForeignKey(p => p.CarrierId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LoadingOrder>(e =>
        {
            e.HasKey(o => o.Id);
            e.Property(o => o.OrderNumber).IsRequired().HasMaxLength(100);
            e.Property(o => o.SupplierName).HasMaxLength(200);
            e.Property(o => o.SupplierRef).HasMaxLength(100);
            e.Property(o => o.ReceiptNumber).HasMaxLength(100);
            e.Property(o => o.CrusherName).HasMaxLength(200);
            e.Property(o => o.ScreenNumber).HasMaxLength(50);
            e.Property(o => o.Notes).HasMaxLength(500);
            e.HasIndex(o => o.OrderNumber).IsUnique();
            e.HasIndex(o => o.Date);
        });

        modelBuilder.Entity<LoadingOrderItem>(e =>
        {
            e.HasKey(i => i.Id);
            e.Property(i => i.MaterialType).HasConversion<string>().HasMaxLength(50);
            e.Property(i => i.Unit).HasMaxLength(50);
            e.Property(i => i.Quantity).HasColumnType("decimal(18,3)");
            e.Property(i => i.Price).HasColumnType("decimal(18,2)");
            e.Property(i => i.Total).HasColumnType("decimal(18,2)");
            e.HasOne(i => i.LoadingOrder)
             .WithMany(o => o.Items)
             .HasForeignKey(i => i.LoadingOrderId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CustomerMaterialPrice>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.SalePrice).HasColumnType("decimal(18,2)");
            e.Property(p => p.MaterialType).HasConversion<string>();
            e.HasIndex(p => new { p.CustomerId, p.MaterialType }).IsUnique();
            e.HasOne(p => p.Customer)
             .WithMany()
             .HasForeignKey(p => p.CustomerId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BreakEvenConfig>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.FixedCost).HasColumnType("decimal(18,2)");
            e.Property(c => c.MaterialType).HasConversion<string>().HasMaxLength(50);
            e.HasIndex(c => new { c.CustomerId, c.MaterialType }).IsUnique();
            e.HasOne(c => c.Customer)
             .WithMany()
             .HasForeignKey(c => c.CustomerId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BreakEvenSettings>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.TruckCapacity).HasColumnType("decimal(18,2)");
        });

        modelBuilder.Entity<EquipmentCompany>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).IsRequired().HasMaxLength(200);
            e.Property(c => c.TradeName).HasMaxLength(200);
            e.Property(c => c.TaxId).HasMaxLength(50);
            e.Property(c => c.MonthlyContractValue).HasColumnType("decimal(18,2)");
            e.Property(c => c.HourlyRate).HasColumnType("decimal(18,2)");
            e.Property(c => c.PreviousBalance).HasColumnType("decimal(18,2)");
            e.Property(c => c.Notes).HasMaxLength(1000);
            e.HasIndex(c => c.Name);
        });

        modelBuilder.Entity<Equipment>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.DriverName).HasMaxLength(200);
            e.Property(x => x.PlateNumber).HasMaxLength(100);
            e.Property(x => x.MonthlyContractValue).HasColumnType("decimal(18,2)");
            e.Property(x => x.HourlyRate).HasColumnType("decimal(18,2)");
            e.HasIndex(x => x.EquipmentCompanyId);
            e.HasOne(x => x.Company)
             .WithMany()
             .HasForeignKey(x => x.EquipmentCompanyId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Location>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.Name).IsRequired().HasMaxLength(200);
            e.HasIndex(l => l.Name);
        });

        modelBuilder.Entity<EquipmentCard>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.CardNumber).IsRequired().HasMaxLength(50);
            e.Property(c => c.Note).HasMaxLength(1000);
            e.Property(c => c.HourPrice).HasColumnType("decimal(18,2)");
            e.Property(c => c.TotalHours).HasColumnType("decimal(18,2)");
            e.Property(c => c.NetAmount).HasColumnType("decimal(18,2)");
            e.Property(c => c.TaxAmount).HasColumnType("decimal(18,2)");
            e.Property(c => c.TotalDue).HasColumnType("decimal(18,2)");
            e.HasIndex(c => c.EquipmentId);
            e.HasOne(c => c.Equipment)
             .WithMany()
             .HasForeignKey(c => c.EquipmentId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EquipmentCardDay>(d =>
        {
            d.HasKey(x => x.Id);
            d.Property(x => x.DayName).HasMaxLength(20);
            d.Property(x => x.WorkingHours).HasColumnType("decimal(18,2)");
            d.HasIndex(x => x.EquipmentCardId);
            d.HasOne(x => x.Card)
             .WithMany(c => c.Days)
             .HasForeignKey(x => x.EquipmentCardId)
             .OnDelete(DeleteBehavior.Cascade);
            d.HasOne(x => x.Location)
             .WithMany()
             .HasForeignKey(x => x.LocationId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<EquipmentCompanyPayment>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.ReferenceNumber).IsRequired().HasMaxLength(100);
            e.Property(p => p.Amount).HasColumnType("decimal(18,2)");
            e.Property(p => p.Notes).HasMaxLength(500);
            e.Property(p => p.PaymentMethod).HasConversion<string>();
            e.HasIndex(p => p.EquipmentCompanyId);
            e.HasIndex(p => p.Date);
            e.HasOne(p => p.EquipmentCompany)
             .WithMany()
             .HasForeignKey(p => p.EquipmentCompanyId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Employee>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.MonthlySalary).HasPrecision(18, 2);
            e.Property(x => x.OpeningBalance).HasPrecision(18, 2);
        });

        modelBuilder.Entity<EmployeeAdvance>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasOne(x => x.Employee)
             .WithMany(x => x.Advances)
             .HasForeignKey(x => x.EmployeeId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DailyReport>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.UserDisplayName).HasMaxLength(200);
            e.HasIndex(x => x.UserId);
            e.HasOne(x => x.Employee)
             .WithMany()
             .HasForeignKey(x => x.EmployeeId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<DailyReportTask>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasOne(x => x.DailyReport)
             .WithMany(x => x.Tasks)
             .HasForeignKey(x => x.DailyReportId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WeeklyReport>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.CreatedByUserId).HasMaxLength(450);
            e.Property(x => x.CreatedByDisplayName).HasMaxLength(200);
            e.Property(x => x.PreparedByName).HasMaxLength(200);
            e.Property(x => x.Status).HasConversion<int>();
            e.HasIndex(x => x.CreatedByUserId);
            e.HasIndex(x => x.PeriodFrom);
            e.HasIndex(x => x.Status);
        });

        modelBuilder.Entity<AccountNode>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.Code).IsRequired().HasMaxLength(20);
            e.Property(a => a.NameAr).IsRequired().HasMaxLength(200);
            e.Property(a => a.NameEn).IsRequired().HasMaxLength(200);
            e.Property(a => a.AccountType).HasConversion<int>();
            e.Property(a => a.OpeningBalance).HasColumnType("decimal(18,2)");
            e.HasIndex(a => a.Code).IsUnique();
            e.HasOne(a => a.Parent)
             .WithMany(a => a.Children)
             .HasForeignKey(a => a.ParentId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<JournalEntry>(e =>
        {
            e.HasKey(j => j.Id);
            e.Property(j => j.EntryNumber).IsRequired().HasMaxLength(50);
            e.Property(j => j.DescriptionAr).HasMaxLength(500);
            e.Property(j => j.DescriptionEn).HasMaxLength(500);
            e.Property(j => j.Source).HasMaxLength(200);
            e.Property(j => j.CreatedByUserId).HasMaxLength(450);
            e.HasIndex(j => j.EntryNumber).IsUnique();
            e.HasIndex(j => j.Date);
            e.HasIndex(j => j.Source);
        });

        modelBuilder.Entity<JournalEntryLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.Debit).HasColumnType("decimal(18,2)");
            e.Property(l => l.Credit).HasColumnType("decimal(18,2)");
            e.Property(l => l.Notes).HasMaxLength(500);
            e.HasOne(l => l.JournalEntry)
             .WithMany(j => j.Lines)
             .HasForeignKey(l => l.JournalEntryId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(l => l.AccountNode)
             .WithMany(a => a.Lines)
             .HasForeignKey(l => l.AccountNodeId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FixedAsset>(e =>
        {
            e.HasKey(f => f.Id);
            e.Property(f => f.Name).IsRequired().HasMaxLength(200);
            e.Property(f => f.PurchasePrice).HasColumnType("decimal(18,2)");
            e.Property(f => f.Category).HasConversion<string>().HasMaxLength(50);
            e.Property(f => f.CreatedByUserId).HasMaxLength(450);
            e.HasIndex(f => f.PurchaseDate);
            e.HasIndex(f => f.Category);
        });

        modelBuilder.Entity<FixedAssetDepreciation>(e =>
        {
            e.HasKey(d => d.Id);
            e.Property(d => d.Amount).HasColumnType("decimal(18,2)");
            e.HasIndex(d => new { d.FixedAssetId, d.PeriodYear, d.PeriodMonth }).IsUnique();
            e.HasOne(d => d.FixedAsset)
             .WithMany(f => f.Depreciations)
             .HasForeignKey(d => d.FixedAssetId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CostCenter>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Code).IsRequired().HasMaxLength(20);
            e.Property(c => c.NameAr).IsRequired().HasMaxLength(200);
            e.Property(c => c.NameEn).IsRequired().HasMaxLength(200);
            e.HasIndex(c => c.Code).IsUnique();
        });

        modelBuilder.Entity<JournalEntryLine>(e =>
        {
            e.HasOne(l => l.CostCenter)
             .WithMany()
             .HasForeignKey(l => l.CostCenterId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<SystemSettings>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.VatRate).HasColumnType("decimal(5,2)");
            e.Property(s => s.TruckCapacity).HasColumnType("decimal(10,2)");
            e.Property(s => s.TotalFixedCost).HasColumnType("decimal(18,2)");
        });

        modelBuilder.Entity<PartyImportedBalance>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.PartyType).IsRequired().HasMaxLength(20);
            e.Property(p => p.PartyName).IsRequired().HasMaxLength(300);
            e.Property(p => p.Amount).HasColumnType("decimal(18,2)");
            e.Property(p => p.FileName).HasMaxLength(300);
            e.HasIndex(p => p.PartyType);
        });
    }
}
