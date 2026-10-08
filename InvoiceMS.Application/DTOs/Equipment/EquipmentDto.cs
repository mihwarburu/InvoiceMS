namespace InvoiceMS.Application.DTOs.Equipment;

public class EquipmentDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DriverName { get; set; } = string.Empty;
    public string PlateNumber { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public Guid EquipmentCompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public decimal MonthlyContractValue { get; set; }
    public int     MonthlyHours         { get; set; }
    public decimal PricePerHour         { get; set; }
}
