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

    public int     FourEighthsCount  { get; set; }
    public decimal FourEighthsWeight { get; set; }
    public decimal FourEighthsTotal  { get; set; }

    public int     OneEighthCount  { get; set; }
    public decimal OneEighthWeight { get; set; }
    public decimal OneEighthTotal  { get; set; }

    public int     SandCount  { get; set; }
    public decimal SandWeight { get; set; }
    public decimal SandTotal  { get; set; }

    public int     TotalCount  => ThreeFourthsCount  + ThreeEighthsCount  + ThreeSixteenthsCount  + FourEighthsCount  + OneEighthCount  + SandCount;
    public decimal TotalWeight => ThreeFourthsWeight + ThreeEighthsWeight + ThreeSixteenthsWeight + FourEighthsWeight + OneEighthWeight + SandWeight;
    public decimal TotalAmount => ThreeFourthsTotal  + ThreeEighthsTotal  + ThreeSixteenthsTotal  + FourEighthsTotal  + OneEighthTotal  + SandTotal;
}
