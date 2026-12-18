using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Finpect.Core.Portfolio;

// Manuel USD portföyündeki tek bir varlık. Gerçek işlem emri oluşturmaz.
public sealed record PortfolioPosition(string Name, string Category, decimal Amount,
    decimal BuyPrice, decimal CurrentPrice)
{
    public static IReadOnlyList<string> Categories { get; } =
        Array.AsReadOnly(new[] { "Hisse", "Kripto", "Emtia", "Nakit", "ETF" });
    public const decimal MaximumInput = 1000000000m;

    [JsonIgnore] public decimal Value => Amount * CurrentPrice;
    [JsonIgnore] public decimal Cost => Amount * BuyPrice;
    [JsonIgnore] public decimal ReturnPercent => Cost == 0 ? 0 : (Value - Cost) / Cost * 100;

    public bool IsValid() => !string.IsNullOrWhiteSpace(Name) && Name.Length <= 80
        && Categories.Contains(Category)
        && Amount >= 0.0001m && Amount <= MaximumInput
        && BuyPrice >= 0.0001m && BuyPrice <= MaximumInput
        && CurrentPrice >= 0 && CurrentPrice <= MaximumInput;

    public static decimal[] Allocation(IEnumerable<PortfolioPosition> positions)
    {
        var list = positions.ToList();
        decimal total = list.Sum(p => p.Value);
        return Categories.Select(category => total == 0 ? 0m :
            list.Where(p => p.Category == category).Sum(p => p.Value) / total * 100).ToArray();
    }

    public static List<PortfolioPosition> Demo() => new()
    {
        Example("NVIDIA (NVDA)", "Hisse", 800m, 120m, 4.8m),
        Example("Microsoft (MSFT)", "Hisse", 100.4m, 375m, 1.9m),
        Example("Coca-Cola (KO)", "Hisse", 285m, 60m, 3.1m),
        Example("Bitcoin (BTC)", "Kripto", 1.314m, 60000m, -2.3m),
        Example("Ons altın (XAU)", "Emtia", 12m, 2680m, 0.6m),
        Example("Nakit (USD)", "Nakit", 1m, 27400m, 0m),
        Example("S&P 500 ETF (SPY)", "ETF", 50m, 586m, 1.2m)
    };

    private static PortfolioPosition Example(string name, string category, decimal amount,
        decimal current, decimal returnPercent) =>
        new(name, category, amount, Math.Round(current / (1 + returnPercent / 100), 4), current);
}
