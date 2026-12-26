namespace EstateBoard.Services;

public static class CurrencyService
{
    public static readonly string[] SupportedCurrencies = { "USD", "EUR", "SYP", "TRY" };

    // Exchange rates expressed as: 1 USD = X units of currency
    private static readonly Dictionary<string, decimal> RatesPerUsd = new(StringComparer.OrdinalIgnoreCase)
    {
        ["USD"] = 1.0m,
        ["EUR"] = 0.92m,
        ["SYP"] = 13000.0m,
        ["TRY"] = 35.0m
    };

    public static string DisplayCurrency { get; set; } = "USD";

    public static decimal GetRatePerUsd(string? code)
    {
        string normalized = Normalize(code);
        return RatesPerUsd.TryGetValue(normalized, out var rate) && rate > 0 ? rate : 1.0m;
    }

    public static void SetRatePerUsd(string code, decimal rate)
    {
        string normalized = Normalize(code);
        if (normalized == "USD")
        {
            RatesPerUsd["USD"] = 1.0m;
            return;
        }
        if (rate > 0)
        {
            RatesPerUsd[normalized] = rate;
        }
    }

    public static decimal Convert(decimal amount, string? fromCode, string? toCode)
    {
        string from = Normalize(fromCode);
        string to = Normalize(toCode);
        if (from == to || amount == 0m) return amount;

        decimal fromRate = GetRatePerUsd(from);
        decimal toRate = GetRatePerUsd(to);
        decimal inUsd = amount / fromRate;
        return Math.Round(inUsd * toRate, to == "SYP" ? 0 : 2);
    }

    public static decimal ToDisplayCurrency(decimal amount, string? fromCode) =>
        Convert(amount, fromCode, DisplayCurrency);

    public static string Normalize(string? code) =>
        string.IsNullOrWhiteSpace(code) ? "USD" : code.Trim().ToUpperInvariant();

    public static string GetSymbol(string? code) => Normalize(code) switch
    {
        "USD" => "$",
        "EUR" => "€",
        "SYP" => "ل.س",
        "TRY" => "₺",
        var other => other
    };

    public static string Format(decimal amount, string? code = "USD", bool includeDecimals = false)
    {
        string normalized = Normalize(code);
        string fmt = (includeDecimals && normalized != "SYP") ? "N2" : "N0";
        string number = amount.ToString(fmt);

        return normalized switch
        {
            "USD" => $"${number}",
            "EUR" => $"€{number}",
            "TRY" => $"₺{number}",
            "SYP" => $"{number} ل.س",
            _ => $"{number} {normalized}"
        };
    }

    public static string GetExcelFormat(string? code) => Normalize(code) switch
    {
        "USD" => "$#,##0.00",
        "EUR" => "€#,##0.00",
        "TRY" => "₺#,##0.00",
        "SYP" => "#,##0 \"ل.س\"",
        _ => "#,##0.00"
    };
}
