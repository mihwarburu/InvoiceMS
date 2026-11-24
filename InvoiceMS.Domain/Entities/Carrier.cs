namespace InvoiceMS.Domain.Entities;

public class Carrier
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public string TaxNumber { get; set; } = string.Empty;
    public string ContactInfo { get; set; } = string.Empty;

    // National Address
    public string AddressCountry { get; set; } = string.Empty;
    public string AddressState { get; set; } = string.Empty;
    public string AddressDistrict { get; set; } = string.Empty;
    public string AddressStreet { get; set; } = string.Empty;
    public string AddressPostalCode { get; set; } = string.Empty;

    // Shipping Address
    public string ShippingCountry { get; set; } = string.Empty;
    public string ShippingState { get; set; } = string.Empty;
    public string ShippingDistrict { get; set; } = string.Empty;
    public string ShippingStreet { get; set; } = string.Empty;
    public string ShippingPostalCode { get; set; } = string.Empty;

    public string AttachmentPath { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public decimal OpeningBalance { get; set; } = 0m;
    public bool UseAfterTax { get; set; } = true;

    public Guid? VendorId { get; set; }
    public Vendor? Vendor { get; set; }

    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    public ICollection<Invoice> Invoices  { get; set; } = new List<Invoice>();
}
