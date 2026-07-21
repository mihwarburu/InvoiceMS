namespace InvoiceMS.Application.DTOs.Reports;

public class MaterialReportRowDto
{
    public string EntityName { get; set; } = string.Empty;
    public decimal ThreeFourthsWeight { get; set; }
    public decimal ThreeFourthsTotal { get; set; }
    public decimal ThreeEighthsWeight { get; set; }
    public decimal ThreeEighthsTotal { get; set; }
    public decimal ThreeSixteenthsWeight { get; set; }
    public decimal ThreeSixteenthsTotal { get; set; }
    public decimal TotalWeight => ThreeFourthsWeight + ThreeEighthsWeight + ThreeSixteenthsWeight;
    public decimal TotalAmount => ThreeFourthsTotal + ThreeEighthsTotal + ThreeSixteenthsTotal;
}
