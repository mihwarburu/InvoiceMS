namespace InvoiceMS.Application.DTOs.Reports;

public class MaterialReportRowDto
{
    public string EntityName { get; set; } = string.Empty;

    public int     ThreeFourthsCount  { get; set; }
    public decimal ThreeFourthsWeight { get; set; }
    public decimal ThreeFourthsTotal  { get; set; }

    public int     ThreeEighthsCount  { get; set; }
    public decimal ThreeEighthsWeight { get; set; }
    public decimal ThreeEighthsTotal  { get; set; }

    public int     ThreeSixteenthsCount  { get; set; }
    public decimal ThreeSixteenthsWeight { get; set; }
    public decimal ThreeSixteenthsTotal  { get; set; }

    public int     TotalCount  => ThreeFourthsCount  + ThreeEighthsCount  + ThreeSixteenthsCount;
    public decimal TotalWeight => ThreeFourthsWeight + ThreeEighthsWeight + ThreeSixteenthsWeight;
    public decimal TotalAmount => ThreeFourthsTotal  + ThreeEighthsTotal  + ThreeSixteenthsTotal;
}
