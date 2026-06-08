namespace InvoiceMS.Application.DTOs.Reports;

public class MaterialReportRowDto
{
    public string EntityName { get; set; } = string.Empty;
    public decimal ThreeEighthsWeight { get; set; }
    public decimal ThreeEighthsTotal { get; set; }
    public decimal FourEighthsWeight { get; set; }
    public decimal FourEighthsTotal { get; set; }
    public decimal OneEighthWeight { get; set; }
    public decimal OneEighthTotal { get; set; }
    public decimal TotalWeight => ThreeEighthsWeight + FourEighthsWeight + OneEighthWeight;
    public decimal TotalAmount => ThreeEighthsTotal + FourEighthsTotal + OneEighthTotal;
}
