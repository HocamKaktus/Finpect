using System;

namespace Finpect.Core.Models
{
    // Kullanıcının seçebileceği sayısal finansal göstergeler.
    public enum FinancialMetric
    {
        PriceToEarnings, PegRatio, PriceToBook, ReturnOnEquity,
        NetMargin, DebtToEquity, CurrentRatio, EarningsGrowth,
        RevenueGrowth, Price, EarningsPerShare, ProfitableYears, DividendYears
    }

    public enum CriterionOperator
    {
        LessThan, LessOrEqual, GreaterThan, GreaterOrEqual
    }

    // Bir özel kriter, gösterge + karşılaştırma operatörü + sınır değerinden oluşur.
    public sealed class CustomCriterion
    {
        public FinancialMetric Metric { get; }
        public CriterionOperator Operator { get; }
        public double Threshold { get; }

        public CustomCriterion(FinancialMetric metric, CriterionOperator comparison, double threshold)
        {
            if (!Enum.IsDefined(metric)) throw new ArgumentOutOfRangeException(nameof(metric));
            if (!Enum.IsDefined(comparison)) throw new ArgumentOutOfRangeException(nameof(comparison));
            if (!double.IsFinite(threshold)) throw new ArgumentOutOfRangeException(nameof(threshold));
            Metric = metric;
            Operator = comparison;
            Threshold = threshold;
        }

        public static string MetricName(FinancialMetric metric) => metric switch
        {
            FinancialMetric.PriceToEarnings => "F/K",
            FinancialMetric.PegRatio => "PEG",
            FinancialMetric.PriceToBook => "PD/DD",
            FinancialMetric.ReturnOnEquity => "Özkaynak kârlılığı (%)",
            FinancialMetric.NetMargin => "Net kâr marjı (%)",
            FinancialMetric.DebtToEquity => "Borç / özkaynak",
            FinancialMetric.CurrentRatio => "Cari oran",
            FinancialMetric.EarningsGrowth => "Kâr büyümesi (%)",
            FinancialMetric.RevenueGrowth => "Ciro büyümesi (%)",
            FinancialMetric.Price => "Hisse fiyatı",
            FinancialMetric.EarningsPerShare => "Hisse başına kâr",
            FinancialMetric.ProfitableYears => "Kârlı yıl sayısı",
            FinancialMetric.DividendYears => "Temettü yılı sayısı",
            _ => throw new ArgumentOutOfRangeException(nameof(metric))
        };

        public static string OperatorText(CriterionOperator comparison) => comparison switch
        {
            CriterionOperator.LessThan => "<",
            CriterionOperator.LessOrEqual => "<=",
            CriterionOperator.GreaterThan => ">",
            CriterionOperator.GreaterOrEqual => ">=",
            _ => throw new ArgumentOutOfRangeException(nameof(comparison))
        };

        public string Title => MetricName(Metric) + " " + OperatorText(Operator) + " " + Threshold.ToString("0.####");

        // Şirket modelindeki gerçek alanı veya hesaplanan oranı okur.
        // F/K, PEG ve PD/DD hesaplanamadığında null dönebilir.
        private double? ReadValue(Company c) => Metric switch
        {
            FinancialMetric.PriceToEarnings => c.PriceToEarnings,
            FinancialMetric.PegRatio => c.PegRatio,
            FinancialMetric.PriceToBook => c.PriceToBook,
            FinancialMetric.ReturnOnEquity => c.ReturnOnEquityPercent,
            FinancialMetric.NetMargin => c.NetMarginPercent,
            FinancialMetric.DebtToEquity => c.DebtToEquity,
            FinancialMetric.CurrentRatio => c.CurrentRatio,
            FinancialMetric.EarningsGrowth => c.EarningsGrowthPercent,
            FinancialMetric.RevenueGrowth => c.RevenueGrowthPercent,
            FinancialMetric.Price => c.Price,
            FinancialMetric.EarningsPerShare => c.EarningsPerShare,
            FinancialMetric.ProfitableYears => c.ProfitableYears,
            FinancialMetric.DividendYears => c.DividendYears,
            _ => throw new ArgumentOutOfRangeException()
        };

        public CriterionResult Evaluate(Company company)
        {
            ArgumentNullException.ThrowIfNull(company);
            double? actual = ReadValue(company);
            if (!actual.HasValue || !double.IsFinite(actual.Value))
                return new CriterionResult(Title, null, "Gösterge hesaplanamadı.");

            // Seçilen operatöre göre şirketin değerini kullanıcının sınırıyla karşılaştırır.
            bool passed = Operator switch
            {
                CriterionOperator.LessThan => actual.Value < Threshold,
                CriterionOperator.LessOrEqual => actual.Value <= Threshold,
                CriterionOperator.GreaterThan => actual.Value > Threshold,
                CriterionOperator.GreaterOrEqual => actual.Value >= Threshold,
                _ => throw new ArgumentOutOfRangeException()
            };

            return new CriterionResult(Title, passed,
                MetricName(Metric) + ": " + actual.Value.ToString("0.####"));
        }
    }
}
