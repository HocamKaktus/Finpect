using System.Collections.Generic;
using System.Linq;
using Finpect.Core.Data;
using Finpect.Core.Models;
using Xunit;

namespace Finpect.Tests;

// K-Means kümelemesinin testleri
public class CompanyClustererTests
{
    // test için büyüme, kârlılık ve borç değeri verilen şirket oluşturur
    private static Company Make(string code, double growth, double roe, double debt)
    {
        return new Company
        {
            Name = code,
            Code = code,
            RevenueGrowthPercent = growth,
            ReturnOnEquityPercent = roe,
            DebtToEquity = debt
        };
    }

    [Fact]
    public void EveryCompanyGetsACluster()
    {
        List<Company> companies = new List<Company>
        {
            Make("A", 5, 10, 0.2),
            Make("B", 40, 25, 1.5),
            Make("C", 6, 11, 0.3)
        };

        var result = CompanyClusterer.Cluster(companies, 2);

        Assert.Equal(3, result.Count);
    }

    [Fact]
    public void SimilarCompaniesAreInTheSameCluster()
    {
        List<Company> companies = new List<Company>
        {
            Make("A1", 5, 10, 0.2),
            Make("A2", 6, 11, 0.3),
            Make("B1", 40, 30, 1.5),
            Make("B2", 42, 31, 1.4)
        };

        var result = CompanyClusterer.Cluster(companies, 2);

        int clusterA = result.First(c => c.Company.Code == "A1").ClusterNumber;
        int clusterB = result.First(c => c.Company.Code == "B1").ClusterNumber;

        Assert.NotEqual(clusterA, clusterB);
        Assert.Equal(clusterA, result.First(c => c.Company.Code == "A2").ClusterNumber);
        Assert.Equal(clusterB, result.First(c => c.Company.Code == "B2").ClusterNumber);
    }

    [Fact]
    public void EmptyListGivesEmptyResult()
    {
        var result = CompanyClusterer.Cluster(new List<Company>(), 3);

        Assert.Empty(result);
    }
}
