using InvoiceMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Vendor> Vendors { get; set; }
    public DbSet<Carrier> Carriers { get; set; }
    public DbSet<Customer> Customers { get; set; }
    public DbSet<Invoice> Invoices { get; set; }
    public DbSet<MatchingLog> MatchingLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Vendor
        modelBuilder.Entity<Vendor>(e =>
        {
            e.HasKey(v => v.Id);
            e.Property(v => v.Name).IsRequired().HasMaxLength(200);
            e.Property(v => v.TaxId).HasMaxLength(50);
            e.HasIndex(v => v.Name);
        });

        // Carrier
        modelBuilder.Entity<Carrier>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).IsRequired().HasMaxLength(200);
            e.Property(c => c.NationalId).HasMaxLength(50);
            e.HasIndex(c => c.Name);
        });

        // Customer
        modelBuilder.Entity<Customer>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).IsRequired().HasMaxLength(200);
            e.Property(c => c.TaxId).HasMaxLength(50);
            e.HasIndex(c => c.Name);
        });

        // Invoice
        modelBuilder.Entity<Invoice>(e =>
        {
            e.HasKey(i => i.Id);
            e.Property(i => i.InvoiceNumber).IsRequired().HasMaxLength(100);
            e.Property(i => i.TotalAmount).HasColumnType("decimal(18,2)");
            e.Property(i => i.Status).HasConversion<string>();

            e.HasIndex(i => i.InvoiceNumber);
            e.HasIndex(i => i.Status);
            e.HasIndex(i => i.VendorId);
            e.HasIndex(i => i.CarrierId);
            e.HasIndex(i => i.CustomerId);

            e.HasOne(i => i.Vendor)
             .WithMany(v => v.Invoices)
             .HasForeignKey(i => i.VendorId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(i => i.Carrier)
             .WithMany(c => c.Invoices)
             .HasForeignKey(i => i.CarrierId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(i => i.Customer)
             .WithMany(c => c.Invoices)
             .HasForeignKey(i => i.CustomerId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // MatchingLog — one-to-one with Invoice
        modelBuilder.Entity<MatchingLog>(e =>
        {
            e.HasKey(m => m.Id);
            e.HasOne(m => m.Invoice)
             .WithOne(i => i.MatchingLog)
             .HasForeignKey<MatchingLog>(m => m.InvoiceId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}