using System.Collections.Generic;
using Finpect.Core.Models;

namespace Finpect.Core.Data
{
    public static class DemoCompanies
    {
        // Şirket adları ve borsa kodları gerçektir; TÜM finansal sayılar kurgusal eğitim verisidir.
        // Fiyat, EPS ve hisse başına defter değeri örnek USD cinsindendir; canlı piyasa verisi değildir.
        // Data/companies.csv aynı örnek veri setini içerir.
        public static List<Company> GetAll()
        {
            return new List<Company>
            {
                new Company { Name = "NVIDIA", Code = "NVDA", Sector = "Yarı iletken",
                    Price = 120, EarningsPerShare = 3, EarningsGrowthPercent = 42,
                    RevenueGrowthPercent = 50, DebtToEquity = 0.3,
                    ReturnOnEquityPercent = 35, NetMarginPercent = 28,
                    CurrentRatio = 2.5, BookValuePerShare = 20,
                    PositiveFreeCashFlow = true, ProfitableYears = 8, DividendYears = 5 },
                new Company { Name = "Microsoft", Code = "MSFT", Sector = "Yazılım",
                    Price = 375, EarningsPerShare = 15, EarningsGrowthPercent = 16,
                    RevenueGrowthPercent = 14, DebtToEquity = 0.45,
                    ReturnOnEquityPercent = 28, NetMarginPercent = 30,
                    CurrentRatio = 1.8, BookValuePerShare = 85,
                    PositiveFreeCashFlow = true, ProfitableYears = 10, DividendYears = 10 },
                new Company { Name = "Exxon Mobil", Code = "XOM", Sector = "Enerji",
                    Price = 90, EarningsPerShare = 7.5, EarningsGrowthPercent = 8,
                    RevenueGrowthPercent = 5, DebtToEquity = 0.55,
                    ReturnOnEquityPercent = 14, NetMarginPercent = 10,
                    CurrentRatio = 1.4, BookValuePerShare = 60,
                    PositiveFreeCashFlow = true, ProfitableYears = 9, DividendYears = 10 },
                new Company { Name = "Coca-Cola", Code = "KO", Sector = "Tüketim",
                    Price = 60, EarningsPerShare = 3, EarningsGrowthPercent = 10,
                    RevenueGrowthPercent = 8, DebtToEquity = 1.4,
                    ReturnOnEquityPercent = 25, NetMarginPercent = 20,
                    CurrentRatio = 1.1, BookValuePerShare = 14,
                    PositiveFreeCashFlow = true, ProfitableYears = 10, DividendYears = 10 },
                new Company { Name = "Tesla", Code = "TSLA", Sector = "Otomotiv",
                    Price = 230, EarningsPerShare = 4, EarningsGrowthPercent = 30,
                    RevenueGrowthPercent = 25, DebtToEquity = 0.65,
                    ReturnOnEquityPercent = 12, NetMarginPercent = 8,
                    CurrentRatio = 1.8, BookValuePerShare = 50,
                    PositiveFreeCashFlow = true, ProfitableYears = 5, DividendYears = 0 },
                new Company { Name = "Apple", Code = "AAPL", Sector = "Teknoloji",
                    Price = 200, EarningsPerShare = 7, EarningsGrowthPercent = 12,
                    RevenueGrowthPercent = 10, DebtToEquity = 1.2,
                    ReturnOnEquityPercent = 35, NetMarginPercent = 24,
                    CurrentRatio = 1.2, BookValuePerShare = 35,
                    PositiveFreeCashFlow = true, ProfitableYears = 10, DividendYears = 10 },
                new Company { Name = "Moderna", Code = "MRNA", Sector = "Biyoteknoloji",
                    Price = 55, EarningsPerShare = -2, EarningsGrowthPercent = 0,
                    RevenueGrowthPercent = 22, DebtToEquity = 0.8,
                    ReturnOnEquityPercent = -9, NetMarginPercent = -8,
                    CurrentRatio = 1.9, BookValuePerShare = 18,
                    PositiveFreeCashFlow = false, ProfitableYears = 0, DividendYears = 0 },
                new Company { Name = "Amazon", Code = "AMZN", Sector = "E-ticaret / bulut",
                    Price = 190, EarningsPerShare = 6, EarningsGrowthPercent = 24,
                    RevenueGrowthPercent = 18, DebtToEquity = 0.7,
                    ReturnOnEquityPercent = 17, NetMarginPercent = 9,
                    CurrentRatio = 1.1, BookValuePerShare = 30,
                    PositiveFreeCashFlow = true, ProfitableYears = 6, DividendYears = 0 },
                new Company { Name = "Alphabet", Code = "GOOGL", Sector = "Teknoloji",
                    Price = 175, EarningsPerShare = 9, EarningsGrowthPercent = 18,
                    RevenueGrowthPercent = 15, DebtToEquity = 0.15,
                    ReturnOnEquityPercent = 25, NetMarginPercent = 25,
                    CurrentRatio = 2, BookValuePerShare = 40,
                    PositiveFreeCashFlow = true, ProfitableYears = 10, DividendYears = 2 },
                new Company { Name = "Meta Platforms", Code = "META", Sector = "Teknoloji",
                    Price = 550, EarningsPerShare = 22, EarningsGrowthPercent = 22,
                    RevenueGrowthPercent = 19, DebtToEquity = 0.35,
                    ReturnOnEquityPercent = 27, NetMarginPercent = 30,
                    CurrentRatio = 2.1, BookValuePerShare = 85,
                    PositiveFreeCashFlow = true, ProfitableYears = 10, DividendYears = 2 },
                new Company { Name = "Advanced Micro Devices", Code = "AMD", Sector = "Yarı iletken",
                    Price = 150, EarningsPerShare = 3, EarningsGrowthPercent = 25,
                    RevenueGrowthPercent = 22, DebtToEquity = 0.25,
                    ReturnOnEquityPercent = 10, NetMarginPercent = 8,
                    CurrentRatio = 2.2, BookValuePerShare = 35,
                    PositiveFreeCashFlow = true, ProfitableYears = 5, DividendYears = 0 }
            };
        }
    }
}
