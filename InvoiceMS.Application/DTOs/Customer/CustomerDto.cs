namespace InvoiceMS.Application.DTOs.Customer;

public class CustomerDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TaxId { get; set; } = string.Empty;
    public string TaxNumber { get; set; } = string.Empty;
    public string ContactInfo { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    public string AddressCountry { get; set; } = string.Empty;
    public string AddressState { get; set; } = string.Empty;
    public string AddressDistrict { get; set; } = string.Empty;
    public string AddressStreet { get; set; } = string.Empty;
    public string AddressPostalCode { get; set; } = string.Empty;

    public string ShippingCountry { get; set; } = string.Empty;
    public string ShippingState { get; set; } = string.Empty;
    public string ShippingDistrict { get; set; } = string.Empty;
    public string ShippingStreet { get; set; } = string.Empty;
    public string ShippingPostalCode { get; set; } = string.Empty;

    public string AttachmentPath { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public decimal OpeningBalance { get; set; }
}
