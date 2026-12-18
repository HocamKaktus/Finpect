using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Finpect.Core.Portfolio;
using Xunit;

namespace Finpect.Tests;

public class PortfolioTests
{
    [Fact]
    public void DemoTotalAndAllocationAreConsistent()
    {
        var positions = PortfolioPosition.Demo();
        Assert.Equal(318450m, positions.Sum(p => p.Value));
        Assert.InRange(PortfolioPosition.Allocation(positions).Sum(), 99.999m, 100.001m);
    }

    [Fact]
    public void PositionComputesFractionalAmountAndReturn()
    {
        var p = new PortfolioPosition("NVDA", "Hisse", 2.5m, 100m, 120m);
        Assert.True(p.IsValid());
        Assert.Equal(300m, p.Value);
        Assert.Equal(250m, p.Cost);
        Assert.Equal(20m, p.ReturnPercent);
        Assert.False((p with { Amount = 0m }).IsValid());
    }

    [Fact]
    public void EmptyPortfolioHasZeroAllocation()
    {
        Assert.All(PortfolioPosition.Allocation(Array.Empty<PortfolioPosition>()),
            value => Assert.Equal(0m, value));
    }

    [Fact]
    public void SaveAndReloadPreservesEditsAndEmptyPortfolio()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var store = new PortfolioStore(Path.Combine(directory, "portfolio.json"));
            Assert.Null(store.Load());
            var positions = PortfolioPosition.Demo();
            positions.RemoveAt(0);
            positions[0] = positions[0] with { Amount = 2.5m };
            positions.Add(new PortfolioPosition("TEST", "Hisse", 3m, 10m, 12m));
            store.Save(positions);
            Assert.Equal<PortfolioPosition>(positions, store.Load()!);
            store.Save(new List<PortfolioPosition>());
            Assert.Empty(store.Load()!);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
