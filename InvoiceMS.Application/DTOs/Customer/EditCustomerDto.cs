using System.ComponentModel.DataAnnotations;

namespace InvoiceMS.Application.DTOs.Customer;

public class EditCustomerDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Name is required")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(50)]
    public string TaxId { get; set; } = string.Empty;

    [RegularExpression(@"^(\d{15})?$", ErrorMessage = "Tax Number must be exactly 15 digits")]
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
}
