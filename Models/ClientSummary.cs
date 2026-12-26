namespace EstateBoard.Models;

public class ClientSummary
{
    public string BuyerName { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;
    public int UnitsCount { get; set; }
    public string UnitsList { get; set; } = string.Empty;
    public decimal TotalValueDisplay { get; set; }
    public decimal TotalCollectedDisplay { get; set; }
    public decimal RemainingBalanceDisplay { get; set; }
    public int OverdueCount { get; set; }
    public string DisplayCurrency { get; set; } = "USD";
}
