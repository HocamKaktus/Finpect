using System;
using System.Collections.Generic;
using System.IO;
using Finpect.Core.Models;
using Finpect.Core.Risk;
using Microsoft.Data.Sqlite;

namespace Finpect.Core.Reports;

// Simülatörde kaydedilen bir karar.
public record SavedDecision(
    long Id,
    DateTime CreatedAt,
    string CompanyCode,
    decimal Capital,
    decimal BuyPrice,
    RiskLevel Level,
    int Shares,
    string Currency = "TRY");

// Kaydedilmiş bir analiz özeti.
public record SavedAnalysis(
    long Id,
    DateTime CreatedAt,
    string CompanyCode,
    string ProfileName,
    int Score,
    string Comment);

public class SqliteStorage
{
    private readonly string _connectionString;

    // Yol verilmezse %LocalAppData%\Finpect\finpect.db kullanılır.
    public SqliteStorage(string? databasePath = null)
    {
        string path = databasePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Finpect", "finpect.db");

        string? folder = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            ForeignKeys = true
        }.ToString();

        CreateTables();
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private void CreateTables()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS Companies (
                Code TEXT PRIMARY KEY,
                Name TEXT NOT NULL,
                Sector TEXT NOT NULL,
                Price REAL NOT NULL,
                EarningsPerShare REAL NOT NULL,
                EarningsGrowthPercent REAL NOT NULL,
                RevenueGrowthPercent REAL NOT NULL,
                DebtToEquity REAL NOT NULL,
                ReturnOnEquityPercent REAL NOT NULL,
                NetMarginPercent REAL NOT NULL,
                CurrentRatio REAL NOT NULL,
                BookValuePerShare REAL NOT NULL,
                PositiveFreeCashFlow INTEGER NOT NULL,
                ProfitableYears INTEGER NOT NULL,
                DividendYears INTEGER NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Analyses (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CreatedAt TEXT NOT NULL,
                CompanyCode TEXT NOT NULL,
                ProfileName TEXT NOT NULL,
                Score INTEGER NOT NULL,
                Comment TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Decisions (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CreatedAt TEXT NOT NULL,
                CompanyCode TEXT NOT NULL,
                Capital TEXT NOT NULL,
                BuyPrice TEXT NOT NULL,
                RiskLevel INTEGER NOT NULL,
                Shares INTEGER NOT NULL,
                Currency TEXT NOT NULL DEFAULT 'TRY'
            );

            CREATE TABLE IF NOT EXISTS Scenarios (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                DecisionId INTEGER NOT NULL REFERENCES Decisions(Id) ON DELETE CASCADE,
                ScenarioPrice TEXT NOT NULL,
                Shares INTEGER NOT NULL,
                ProfitLoss TEXT NOT NULL,
                ChangePercent TEXT NOT NULL
            );";
        command.ExecuteNonQuery();

        // Eski sürümlerin TL cinsinden kayıtlarını silmeden para birimi bilgisini ekle.
        command.CommandText = "PRAGMA table_info(Decisions);";
        bool hasCurrency = false;
        using (var columns = command.ExecuteReader())
        {
            while (columns.Read())
                if (string.Equals(columns.GetString(1), "Currency", StringComparison.OrdinalIgnoreCase))
                    hasCurrency = true;
        }
        if (!hasCurrency)
        {
            command.CommandText = "ALTER TABLE Decisions ADD COLUMN Currency TEXT NOT NULL DEFAULT 'TRY';";
            command.ExecuteNonQuery();
        }
    }

    // ---------- Şirketler ----------

    // Aynı koda sahip şirket varsa günceller, yoksa ekler.
    public void SaveCompanies(IEnumerable<Company> companies)
    {
        ArgumentNullException.ThrowIfNull(companies);

        using var connection = Open();
        using var transaction = connection.BeginTransaction();

        foreach (var c in companies)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"
                INSERT INTO Companies (Code, Name, Sector, Price, EarningsPerShare,
                    EarningsGrowthPercent, RevenueGrowthPercent, DebtToEquity,
                    ReturnOnEquityPercent, NetMarginPercent, CurrentRatio,
                    BookValuePerShare, PositiveFreeCashFlow, ProfitableYears, DividendYears)
                VALUES ($code, $name, $sector, $price, $eps, $earningsGrowth, $revenueGrowth,
                    $debt, $roe, $margin, $currentRatio, $bookValue, $cashFlow,
                    $profitableYears, $dividendYears)
                ON CONFLICT(Code) DO UPDATE SET
                    Name = excluded.Name,
                    Sector = excluded.Sector,
                    Price = excluded.Price,
                    EarningsPerShare = excluded.EarningsPerShare,
                    EarningsGrowthPercent = excluded.EarningsGrowthPercent,
                    RevenueGrowthPercent = excluded.RevenueGrowthPercent,
                    DebtToEquity = excluded.DebtToEquity,
                    ReturnOnEquityPercent = excluded.ReturnOnEquityPercent,
                    NetMarginPercent = excluded.NetMarginPercent,
                    CurrentRatio = excluded.CurrentRatio,
                    BookValuePerShare = excluded.BookValuePerShare,
                    PositiveFreeCashFlow = excluded.PositiveFreeCashFlow,
                    ProfitableYears = excluded.ProfitableYears,
                    DividendYears = excluded.DividendYears;";

            var p = command.Parameters;
            p.AddWithValue("$code", c.Code);
            p.AddWithValue("$name", c.Name);
            p.AddWithValue("$sector", c.Sector);
            p.AddWithValue("$price", c.Price);
            p.AddWithValue("$eps", c.EarningsPerShare);
            p.AddWithValue("$earningsGrowth", c.EarningsGrowthPercent);
            p.AddWithValue("$revenueGrowth", c.RevenueGrowthPercent);
            p.AddWithValue("$debt", c.DebtToEquity);
            p.AddWithValue("$roe", c.ReturnOnEquityPercent);
            p.AddWithValue("$margin", c.NetMarginPercent);
            p.AddWithValue("$currentRatio", c.CurrentRatio);
            p.AddWithValue("$bookValue", c.BookValuePerShare);
            p.AddWithValue("$cashFlow", c.PositiveFreeCashFlow);
            p.AddWithValue("$profitableYears", c.ProfitableYears);
            p.AddWithValue("$dividendYears", c.DividendYears);
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public List<Company> GetCompanies()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT Code, Name, Sector, Price, EarningsPerShare, EarningsGrowthPercent,
                RevenueGrowthPercent, DebtToEquity, ReturnOnEquityPercent, NetMarginPercent,
                CurrentRatio, BookValuePerShare, PositiveFreeCashFlow, ProfitableYears,
                DividendYears
            FROM Companies ORDER BY Name;";

        var list = new List<Company>();
        using var r = command.ExecuteReader();
        while (r.Read())
        {
            list.Add(new Company
            {
                Code = r.GetString(0),
                Name = r.GetString(1),
                Sector = r.GetString(2),
                Price = r.GetDouble(3),
                EarningsPerShare = r.GetDouble(4),
                EarningsGrowthPercent = r.GetDouble(5),
                RevenueGrowthPercent = r.GetDouble(6),
                DebtToEquity = r.GetDouble(7),
                ReturnOnEquityPercent = r.GetDouble(8),
                NetMarginPercent = r.GetDouble(9),
                CurrentRatio = r.GetDouble(10),
                BookValuePerShare = r.GetDouble(11),
                PositiveFreeCashFlow = r.GetBoolean(12),
                ProfitableYears = r.GetInt32(13),
                DividendYears = r.GetInt32(14)
            });
        }
        return list;
    }

    // ---------- Analizler ----------

    public void SaveAnalysis(string companyCode, ProfileAnalysis analysis)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(companyCode);
        ArgumentNullException.ThrowIfNull(analysis);

        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO Analyses (CreatedAt, CompanyCode, ProfileName, Score, Comment)
            VALUES ($date, $code, $profile, $score, $comment);";
        command.Parameters.AddWithValue("$date", DateTime.Now);
        command.Parameters.AddWithValue("$code", companyCode);
        command.Parameters.AddWithValue("$profile", analysis.ProfileName);
        command.Parameters.AddWithValue("$score", analysis.Score);
        command.Parameters.AddWithValue("$comment", analysis.Comment);
        command.ExecuteNonQuery();
    }

    // since: haftalık rapor için DateTime.Now.AddDays(-7) verilebilir.
    public List<SavedAnalysis> GetAnalyses(DateTime? since = null)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT Id, CreatedAt, CompanyCode, ProfileName, Score, Comment
            FROM Analyses WHERE CreatedAt >= $since ORDER BY CreatedAt DESC;";
        command.Parameters.AddWithValue("$since", since ?? DateTime.MinValue);

        var list = new List<SavedAnalysis>();
        using var r = command.ExecuteReader();
        while (r.Read())
        {
            list.Add(new SavedAnalysis(r.GetInt64(0), r.GetDateTime(1), r.GetString(2),
                r.GetString(3), r.GetInt32(4), r.GetString(5)));
        }
        return list;
    }

    // ---------- Simülatör kararları ----------

    // Kararı ve senaryolarını birlikte kaydeder, kararın Id değerini döndürür.
    public long SaveDecision(string companyCode, decimal capital, decimal buyPrice,
        RiskLevel level, IReadOnlyList<ScenarioResult> scenarios, string currency = "TRY")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(companyCode);
        ArgumentNullException.ThrowIfNull(scenarios);
        if (currency != "TRY" && currency != "USD")
            throw new ArgumentException("Para birimi TRY veya USD olmalı.", nameof(currency));
        if (scenarios.Count == 0)
            throw new ArgumentException("En az bir senaryo gerekli.", nameof(scenarios));

        using var connection = Open();
        using var transaction = connection.BeginTransaction();

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"
            INSERT INTO Decisions (CreatedAt, CompanyCode, Capital, BuyPrice, RiskLevel, Shares, Currency)
            VALUES ($date, $code, $capital, $buyPrice, $level, $shares, $currency)
            RETURNING Id;";
        command.Parameters.AddWithValue("$date", DateTime.Now);
        command.Parameters.AddWithValue("$code", companyCode);
        command.Parameters.AddWithValue("$capital", capital);
        command.Parameters.AddWithValue("$buyPrice", buyPrice);
        command.Parameters.AddWithValue("$level", (int)level);
        command.Parameters.AddWithValue("$shares", scenarios[0].Shares);
        command.Parameters.AddWithValue("$currency", currency);
        long id = (long)command.ExecuteScalar()!;

        foreach (var s in scenarios)
        {
            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = @"
                INSERT INTO Scenarios (DecisionId, ScenarioPrice, Shares, ProfitLoss, ChangePercent)
                VALUES ($id, $price, $shares, $profitLoss, $change);";
            insert.Parameters.AddWithValue("$id", id);
            insert.Parameters.AddWithValue("$price", s.ScenarioPrice);
            insert.Parameters.AddWithValue("$shares", s.Shares);
            insert.Parameters.AddWithValue("$profitLoss", s.ProfitLoss);
            insert.Parameters.AddWithValue("$change", s.ChangePercent);
            insert.ExecuteNonQuery();
        }

        transaction.Commit();
        return id;
    }

    public List<SavedDecision> GetDecisions(DateTime? since = null)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT Id, CreatedAt, CompanyCode, Capital, BuyPrice, RiskLevel, Shares, Currency
            FROM Decisions WHERE CreatedAt >= $since ORDER BY CreatedAt DESC;";
        command.Parameters.AddWithValue("$since", since ?? DateTime.MinValue);

        var list = new List<SavedDecision>();
        using var r = command.ExecuteReader();
        while (r.Read())
        {
            list.Add(new SavedDecision(r.GetInt64(0), r.GetDateTime(1), r.GetString(2),
                r.GetDecimal(3), r.GetDecimal(4), (RiskLevel)r.GetInt32(5), r.GetInt32(6), r.GetString(7)));
        }
        return list;
    }

    public List<ScenarioResult> GetScenarios(long decisionId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT ScenarioPrice, Shares, ProfitLoss, ChangePercent
            FROM Scenarios WHERE DecisionId = $id ORDER BY Id;";
        command.Parameters.AddWithValue("$id", decisionId);

        var list = new List<ScenarioResult>();
        using var r = command.ExecuteReader();
        while (r.Read())
        {
            list.Add(new ScenarioResult(r.GetDecimal(0), r.GetInt32(1),
                r.GetDecimal(2), r.GetDecimal(3)));
        }
        return list;
    }

    // Senaryolar ON DELETE CASCADE ile birlikte silinir.
    public void DeleteDecision(long id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Decisions WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }
}
