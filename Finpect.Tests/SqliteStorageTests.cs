using Finpect.Core.Models;
using Finpect.Core.Data;
using Finpect.Core.Reports;
using Finpect.Core.Risk;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Finpect.Tests;

public class SqliteStorageTests : IDisposable
{
    private readonly string _path =
        Path.Combine(Path.GetTempPath(), "finpect-test-" + Guid.NewGuid().ToString("N") + ".db");
    private readonly SqliteStorage _storage;

    public SqliteStorageTests()
    {
        _storage = new SqliteStorage(_path);
    }

    // Her test kendi geçici veritabanı dosyasını kullanır ve sonunda siler.
    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_path)) File.Delete(_path);
    }

    private static Company SampleCompany(string code = "NVDA", double price = 120) => new Company
    {
        Name = "NVIDIA",
        Code = code,
        Sector = "Yarı iletken",
        Price = price,
        EarningsPerShare = 3,
        EarningsGrowthPercent = 42,
        RevenueGrowthPercent = 50,
        DebtToEquity = 0.3,
        ReturnOnEquityPercent = 35,
        NetMarginPercent = 28,
        CurrentRatio = 2.5,
        BookValuePerShare = 20,
        PositiveFreeCashFlow = true,
        ProfitableYears = 8,
        DividendYears = 5
    };

    private static IReadOnlyList<ScenarioResult> SampleScenarios() =>
        new Simulator().Run(10000m, 50m, RiskLevel.Medium, new[] { 40m, 50m, 60m });

    [Fact]
    public void NewDatabase_HasNoRecords()
    {
        Assert.Empty(_storage.GetCompanies());
        Assert.Empty(_storage.GetAnalyses());
        Assert.Empty(_storage.GetDecisions());
    }

    [Fact]
    public void SaveCompanies_ThenGet_ReturnsSameValues()
    {
        _storage.SaveCompanies(new[] { SampleCompany() });

        Company loaded = Assert.Single(_storage.GetCompanies());
        Assert.Equal("NVDA", loaded.Code);
        Assert.Equal("NVIDIA", loaded.Name);
        Assert.Equal("Yarı iletken", loaded.Sector);
        Assert.Equal(120, loaded.Price);
        Assert.Equal(0.3, loaded.DebtToEquity);
        Assert.True(loaded.PositiveFreeCashFlow);
        Assert.Equal(8, loaded.ProfitableYears);
        Assert.Equal(5, loaded.DividendYears);
    }

    [Fact]
    public void SaveCompanies_SameCode_UpdatesInsteadOfDuplicating()
    {
        _storage.SaveCompanies(new[] { SampleCompany(price: 120) });
        _storage.SaveCompanies(new[] { SampleCompany(price: 130) });

        Company loaded = Assert.Single(_storage.GetCompanies());
        Assert.Equal(130, loaded.Price);
    }

    [Fact]
    public void ImportFromCsv_UsesDatabaseAndDoesNotDuplicateOrDeleteHistory()
    {
        string csvPath = Path.GetTempFileName();
        try
        {
            File.WriteAllText(csvPath,
                "Name,Code,Sector,Price,EarningsPerShare,EarningsGrowthPercent,RevenueGrowthPercent,DebtToEquity,ReturnOnEquityPercent,NetMarginPercent,CurrentRatio,BookValuePerShare,PositiveFreeCashFlow,ProfitableYears,DividendYears\n" +
                "NVIDIA,NVDA,IT,141.93,3.85,125.12,61.4,0.4113,36.6451,36.2339,6.6503,10.51,true,12,0");
            _storage.SaveCompanies(new[] { SampleCompany("OLD"), SampleCompany() });
            long decisionId = _storage.SaveDecision("OLD", 10000m, 50m, RiskLevel.Medium, SampleScenarios());

            Company first = Assert.Single(CompanyDataSource.ImportFromCsv(csvPath, _storage));
            Company second = Assert.Single(CompanyDataSource.ImportFromCsv(csvPath, _storage));

            Assert.Equal("NVDA", first.Code);
            Assert.Equal(141.93, first.Price);
            Assert.Equal(first.Price, second.Price);
            Assert.Equal(2, _storage.GetCompanies().Count);
            Assert.Equal(141.93, _storage.GetCompanies().Single(c => c.Code == "NVDA").Price);
            Assert.Equal(decisionId, Assert.Single(_storage.GetDecisions()).Id);
        }
        finally
        {
            File.Delete(csvPath);
        }
    }

    [Fact]
    public void SaveAnalysis_ThenGet_ReturnsSavedValues()
    {
        var analysis = new ProfileAnalysis("Warren Buffett", "Açıklama", 83,
            "Bu örnek kriterlerin çoğunu karşılıyor.", new List<CriterionResult>());

        _storage.SaveAnalysis("NVDA", analysis);

        SavedAnalysis saved = Assert.Single(_storage.GetAnalyses());
        Assert.Equal("NVDA", saved.CompanyCode);
        Assert.Equal("Warren Buffett", saved.ProfileName);
        Assert.Equal(83, saved.Score);
        Assert.Equal("Bu örnek kriterlerin çoğunu karşılıyor.", saved.Comment);
        Assert.True(Math.Abs((saved.CreatedAt - DateTime.Now).TotalMinutes) < 1);
    }

    [Fact]
    public void GetAnalyses_WithSince_FiltersByDate()
    {
        var analysis = new ProfileAnalysis("Peter Lynch", "Açıklama", 60, "Yorum",
            new List<CriterionResult>());
        _storage.SaveAnalysis("AAPL", analysis);

        Assert.Single(_storage.GetAnalyses(DateTime.Now.AddDays(-1)));
        Assert.Empty(_storage.GetAnalyses(DateTime.Now.AddDays(1)));
    }

    [Fact]
    public void SaveAnalysis_EmptyCompanyCode_Throws()
    {
        var analysis = new ProfileAnalysis("Peter Lynch", "Açıklama", 60, "Yorum",
            new List<CriterionResult>());

        Assert.Throws<ArgumentException>(() => _storage.SaveAnalysis("  ", analysis));
    }

    [Fact]
    public void SaveDecision_ThenGet_ReturnsDecisionAndScenarios()
    {
        var scenarios = SampleScenarios();

        long id = _storage.SaveDecision("NVDA", 10000m, 50m, RiskLevel.Medium, scenarios);

        SavedDecision decision = Assert.Single(_storage.GetDecisions());
        Assert.Equal(id, decision.Id);
        Assert.Equal("NVDA", decision.CompanyCode);
        Assert.Equal(10000m, decision.Capital);
        Assert.Equal(50m, decision.BuyPrice);
        Assert.Equal(RiskLevel.Medium, decision.Level);
        Assert.Equal(20, decision.Shares);
        Assert.Equal("TRY", decision.Currency);

        var loaded = _storage.GetScenarios(id);
        Assert.Equal(3, loaded.Count);
        Assert.Equal(new[] { -200m, 0m, 200m }, loaded.Select(s => s.ProfitLoss).ToArray());
        Assert.Equal(new[] { 40m, 50m, 60m }, loaded.Select(s => s.ScenarioPrice).ToArray());
    }

    [Fact]
    public void SaveDecision_PreservesBothCurrencies()
    {
        long oldId = _storage.SaveDecision("NVDA", 10000m, 50m, RiskLevel.Medium, SampleScenarios());
        long newId = _storage.SaveDecision("AAPL", 5000m, 50m, RiskLevel.Medium, SampleScenarios(), "USD");

        var decisions = _storage.GetDecisions();
        Assert.Equal("TRY", decisions.Single(d => d.Id == oldId).Currency);
        Assert.Equal("USD", decisions.Single(d => d.Id == newId).Currency);
    }

    [Fact]
    public void LegacyDatabase_MigratesExistingTlDecisionsWithoutChangingValues()
    {
        string legacyPath = _path + ".legacy";
        try
        {
            using (var connection = new SqliteConnection("Data Source=" + legacyPath))
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = @"
                    CREATE TABLE Decisions (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT, CreatedAt TEXT NOT NULL,
                        CompanyCode TEXT NOT NULL, Capital TEXT NOT NULL, BuyPrice TEXT NOT NULL,
                        RiskLevel INTEGER NOT NULL, Shares INTEGER NOT NULL);
                    INSERT INTO Decisions (CreatedAt, CompanyCode, Capital, BuyPrice, RiskLevel, Shares)
                    VALUES ('2026-12-19 12:00:00', 'NVDA', '10000', '50', 0, 10);";
                command.ExecuteNonQuery();
            }

            var migrated = new SqliteStorage(legacyPath);
            SavedDecision decision = Assert.Single(migrated.GetDecisions());
            Assert.Equal("TRY", decision.Currency);
            Assert.Equal(10000m, decision.Capital);
            Assert.Equal(50m, decision.BuyPrice);
            Assert.Equal("TRY", Assert.Single(new SqliteStorage(legacyPath).GetDecisions()).Currency);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(legacyPath)) File.Delete(legacyPath);
        }
    }

    [Fact]
    public void SaveDecision_NoScenarios_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            _storage.SaveDecision("NVDA", 10000m, 50m, RiskLevel.Low, new List<ScenarioResult>()));
    }

    [Fact]
    public void DeleteDecision_AlsoRemovesItsScenarios()
    {
        long id = _storage.SaveDecision("NVDA", 10000m, 50m, RiskLevel.Medium, SampleScenarios());

        _storage.DeleteDecision(id);

        Assert.Empty(_storage.GetDecisions());
        Assert.Empty(_storage.GetScenarios(id));
    }

    [Fact]
    public void DeleteDecision_RemovesOnlySelectedLegacyRecord()
    {
        long oldId = _storage.SaveDecision("AIG", 10000m, 50m, RiskLevel.Medium, SampleScenarios());
        long usdId = _storage.SaveDecision("AIG", 10000m, 50m, RiskLevel.Medium, SampleScenarios(), "USD");
        var analysis = new ProfileAnalysis("Warren Buffett", "Açıklama", 83,
            "Örnek analiz", new List<CriterionResult>());
        _storage.SaveAnalysis("AIG", analysis);

        _storage.DeleteDecision(oldId);

        SavedDecision remaining = Assert.Single(_storage.GetDecisions());
        Assert.Equal(usdId, remaining.Id);
        Assert.Equal("USD", remaining.Currency);
        Assert.Empty(_storage.GetScenarios(oldId));
        Assert.Equal(3, _storage.GetScenarios(usdId).Count);
        Assert.Single(_storage.GetAnalyses());
    }

    [Fact]
    public void GetScenarios_OnlyReturnsScenariosOfThatDecision()
    {
        long first = _storage.SaveDecision("NVDA", 10000m, 50m, RiskLevel.Medium, SampleScenarios());
        long second = _storage.SaveDecision("AAPL", 5000m, 50m, RiskLevel.Low,
            new Simulator().Run(5000m, 50m, RiskLevel.Low, new[] { 45m, 55m }));

        Assert.Equal(3, _storage.GetScenarios(first).Count);
        Assert.Equal(2, _storage.GetScenarios(second).Count);
    }
}
