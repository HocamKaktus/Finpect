using Finpect.Core.Risk;
using Xunit;

namespace Finpect.Tests;

public class RiskTests
{
    private readonly PositionCalculator _calc = new();

    [Fact]
    public void Medium_InvestmentAmount_IsTenPercentOfCapital()
    {
        var profile = RiskProfile.For(RiskLevel.Medium);
        Assert.Equal(1000m, _calc.GetInvestmentAmount(10000m, profile));
    }

    [Fact]
    public void ShareCount_RoundsDown()
    {
        Assert.Equal(20, _calc.GetShareCount(1000m, 50m));
        Assert.Equal(19, _calc.GetShareCount(1000m, 52m));
    }

    [Fact]
    public void RiskRewardRatio_IsTwo_ForMedium()
    {
        Assert.Equal(2m, RiskProfile.For(RiskLevel.Medium).RiskRewardRatio);
    }
    
    [Fact]
    public void ZeroPrice_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(    
            () => _calc.GetShareCount(1000m, 0m));
    }

    [Fact]
    public void Low_AllValues_AreCorrect()
    {
        var profile = RiskProfile.For(RiskLevel.Low);
        Assert.Equal(500m, _calc.GetInvestmentAmount(10000m,profile));
        Assert.Equal(47.5m, _calc.GetStopLossPrice(50m,profile));
        Assert.Equal(55m, _calc.GetTakeProfitPrice(50m,profile));
    }

    [Fact]
    public void High_AllValues_AreCorrect()
    {
        var profile = RiskProfile.For(RiskLevel.High);
        Assert.Equal(2000m, _calc.GetInvestmentAmount(10000m,profile));
        Assert.Equal(40m, _calc.GetStopLossPrice(50m,profile));
        Assert.Equal(70m, _calc.GetTakeProfitPrice(50m,profile));
    }

    [Fact]
    public void Medium_StopLossAndTakeProfit_AreCorrect()
    {
        var profile = RiskProfile.For(RiskLevel.Medium);
        Assert.Equal(45m, _calc.GetStopLossPrice(50m, profile));
        Assert.Equal(60m, _calc.GetTakeProfitPrice(50m, profile));
    }

    [Fact]
    public void NegativeOrZeroCapital_Throws()
    {
        var profile = RiskProfile.For(RiskLevel.Medium);
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _calc.GetInvestmentAmount(-1m, profile));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _calc.GetInvestmentAmount(0m, profile));
    }
}