namespace InvoiceMS.Application.DTOs.Carrier;

public class CarrierDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public string ContactInfo { get; set; } = string.Empty;
    public string VehicleNumber { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}