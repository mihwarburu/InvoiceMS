using System.ComponentModel.DataAnnotations;

namespace InvoiceMS.Application.DTOs.Customer;

public class EditCustomerDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Name is required")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public string? TaxId { get; set; }
    public string? TaxNumber { get; set; }
    public string? ContactInfo { get; set; }
    public string? Address { get; set; }

    public string? AddressCountry { get; set; }
    public string? AddressState { get; set; }
    public string? AddressDistrict { get; set; }
    public string? AddressStreet { get; set; }
    public string? AddressPostalCode { get; set; }

    public string? ShippingCountry { get; set; }
    public string? ShippingState { get; set; }
    public string? ShippingDistrict { get; set; }
    public string? ShippingStreet { get; set; }
    public string? ShippingPostalCode { get; set; }

    public string? AttachmentPath { get; set; }
}
