namespace EstateBoard.Models;

public class Unit
{
    public int Id { get; set; }
    public int BuildingId { get; set; }
    public int Level { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string Status { get; set; } = "Available"; // "Available", "Reserved", "Sold"
    public string UnitType { get; set; } = "Apartment"; // "Apartment", "Duplex", "Penthouse", "Shop", "Office"
    public int Rooms { get; set; } = 3;
    public double AreaSqm { get; set; }
    public decimal Price { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public string BuyerName { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;
    public DateTime? SaleDate { get; set; }
    public decimal DownPayment { get; set; }
    public string Notes { get; set; } = string.Empty;

    // Populated by aggregate queries for card progress display (not stored as column)
    public decimal PaidInstallmentsTotal { get; set; }
    public int OverdueInstallmentsCount { get; set; }

    public decimal TotalCollected => DownPayment + PaidInstallmentsTotal;
    public decimal RemainingBalance => Math.Max(0m, Price - TotalCollected);
    public double CollectionPercent => Price > 0 ? Math.Clamp((double)(TotalCollected / Price) * 100.0, 0.0, 100.0) : 0.0;
}
