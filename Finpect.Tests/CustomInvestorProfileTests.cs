using System;
using Finpect.Core.Models;
using Finpect.Core.Profiles;
using Finpect.Core.Services;
using Xunit;

namespace Finpect.Tests;

public class CustomInvestorProfileTests
{
    private static Company Example() => new Company
    {
        Price = 100, EarningsPerShare = 5, EarningsGrowthPercent = 20,
        BookValuePerShare = 50, DebtToEquity = 0.4, ReturnOnEquityPercent = 18
    };

    // F/K = 20: sınır değerindeki eşitlik ve dört operatör kontrol edilir.
    [Theory]
    [InlineData(CriterionOperator.LessThan, 20, false)]
    [InlineData(CriterionOperator.LessOrEqual, 20, true)]
    [InlineData(CriterionOperator.GreaterThan, 20, false)]
    [InlineData(CriterionOperator.GreaterOrEqual, 20, true)]
    public void ComparisonOperatorsWork(CriterionOperator op, double threshold, bool expected)
    {
        var result = new CustomCriterion(FinancialMetric.PriceToEarnings, op, threshold).Evaluate(Example());
        Assert.Equal((bool?)expected, result.Passed);
    }

    [Fact]
    public void MultipleCustomCriteriaUseExistingScore()
    {
        var profile = new CustomInvestorProfile(new[]
        {
            new CustomCriterion(FinancialMetric.PriceToEarnings, CriterionOperator.LessOrEqual, 25),
            new CustomCriterion(FinancialMetric.ReturnOnEquity, CriterionOperator.GreaterOrEqual, 15),
            new CustomCriterion(FinancialMetric.DebtToEquity, CriterionOperator.LessThan, 0.3)
        });
        var service = new InvestorAnalysisService();
        var result = service.Analyze(Example(), profile);
        Assert.Equal(3, result.Criteria.Count);
        Assert.Equal(67, result.Score);
        Assert.Equal(3, service.Profiles.Count);
        Assert.Equal(3, service.Compare(Example()).Count);
    }

    [Fact]
    public void MissingRatioDoesNotReduceScore()
    {
        var company = Example();
        company.EarningsPerShare = -1;
        var profile = new CustomInvestorProfile(new[]
        {
            new CustomCriterion(FinancialMetric.PriceToEarnings, CriterionOperator.LessThan, 20),
            new CustomCriterion(FinancialMetric.DebtToEquity, CriterionOperator.LessOrEqual, 0.5)
        });
        var result = new InvestorAnalysisService().Analyze(company, profile);
        Assert.Null(result.Criteria[0].Passed);
        Assert.Equal(100, result.Score);
    }

    [Fact]
    public void AllMissingCriteriaReturnZeroWithNoUsableData()
    {
        var company = Example();
        company.EarningsPerShare = 0;
        var profile = new CustomInvestorProfile(new[]
        {
            new CustomCriterion(FinancialMetric.PriceToEarnings, CriterionOperator.LessThan, 20)
        });
        var result = new InvestorAnalysisService().Analyze(company, profile);
        Assert.Equal(0, result.Score);
        Assert.Null(result.Criteria[0].Passed);
        Assert.Contains("yeterli veri yok", result.Comment);
    }

    [Fact]
    public void EmptyProfileIsRejected()
    {
        Assert.Throws<ArgumentException>(() => new CustomInvestorProfile(Array.Empty<CustomCriterion>()));
    }

    [Fact]
    public void DuplicateRuleIsRejected()
    {
        var rule = new CustomCriterion(FinancialMetric.PegRatio, CriterionOperator.LessOrEqual, 1);
        Assert.Throws<ArgumentException>(() => new CustomInvestorProfile(new[] { rule, rule }));
    }

    [Fact]
    public void InvalidThresholdIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CustomCriterion(FinancialMetric.PriceToEarnings, CriterionOperator.LessThan, double.NaN));
    }

    [Fact]
    public void PegAndBookRatiosUseCompanyCalculations()
    {
        var company = Example();
        Assert.True(new CustomCriterion(FinancialMetric.PegRatio, CriterionOperator.LessOrEqual, 1)
            .Evaluate(company).Passed == true);
        Assert.True(new CustomCriterion(FinancialMetric.PriceToBook, CriterionOperator.GreaterOrEqual, 2)
            .Evaluate(company).Passed == true);
    }
}
