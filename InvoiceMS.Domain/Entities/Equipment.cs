namespace InvoiceMS.Domain.Entities;

public class Equipment
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DriverName { get; set; } = string.Empty;
    public string PlateNumber { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public decimal MonthlyContractValue { get; set; }
    public int     MonthlyHours         { get; set; }
    public decimal HourlyRate           { get; set; }

    public Guid EquipmentCompanyId { get; set; }
    public EquipmentCompany Company { get; set; } = null!;
}
