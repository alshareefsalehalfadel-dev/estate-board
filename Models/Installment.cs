namespace EstateBoard.Models;

public class Installment
{
    public int Id { get; set; }
    public int UnitId { get; set; }
    public int InstallmentNumber { get; set; }
    public DateTime DueDate { get; set; } = DateTime.Today.AddMonths(1);
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public bool IsPaid { get; set; }
    public DateTime? PaidDate { get; set; }
    public string PaymentMethod { get; set; } = "Cash"; // Cash, Bank Transfer, Check, Other
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;

    // Optional joined display fields for building-wide / portfolio-wide views
    public string ProjectName { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public string UnitNumber { get; set; } = string.Empty;
    public string BuyerName { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = "USD";

    public decimal EffectivePaidAmount => IsPaid && PaidAmount <= 0 ? Amount : Math.Min(Amount, Math.Max(0m, PaidAmount));
    public decimal RemainingAmount => Math.Max(0m, Amount - EffectivePaidAmount);
    public bool IsPartiallyPaid => !IsPaid && EffectivePaidAmount > 0 && EffectivePaidAmount < Amount;
    public bool IsOverdue => !IsPaid && DueDate.Date < DateTime.Today;
}
