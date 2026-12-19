using System;
using System.Collections.Generic;
using System.Linq;
using Finpect.Core.Models;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace Finpect.Core.Data
{
    // Bir şirketi ve hangi kümeye girdiğini tutar, tablo bunu gösterir
    public class ClusteredCompany
    {
        public Company Company { get; set; } = new Company();
        public int ClusterNumber { get; set; }

        public string Name => Company.Name;
        public string Sector => Company.Sector;
        public double RevenueGrowthPercent => Company.RevenueGrowthPercent;
        public double ReturnOnEquityPercent => Company.ReturnOnEquityPercent;
        public double DebtToEquity => Company.DebtToEquity;
        public string ClusterName => "Küme " + ClusterNumber;
    }

    // ML.NET'e verilen veri: büyüme, kârlılık ve borç olmak üzere 3 sayı
    public class CompanyFeatures
    {
        [VectorType(3)]
        public float[] Features { get; set; } = new float[3];
    }

    // ML.NET'in döndürdüğü sonuç: şirketin küme numarası
    public class ClusterPrediction
    {
        [ColumnName("PredictedLabel")]
        public uint PredictedClusterId { get; set; }
    }

    // Finansal özellikleri benzeyen şirketleri K-Means ile aynı kümeye koyar
    public static class CompanyClusterer
    {
        public static List<ClusteredCompany> Cluster(List<Company> companies, int clusterCount)
        {
            List<ClusteredCompany> result = new List<ClusteredCompany>();
            if (companies.Count == 0)
                return result;

            // şirket sayısından fazla küme olamaz
            clusterCount = Math.Min(clusterCount, companies.Count);

            // her şirketi 3 sayıdan oluşan bir satıra çevir
            List<CompanyFeatures> rows = new List<CompanyFeatures>();
            foreach (Company company in companies)
            {
                CompanyFeatures row = new CompanyFeatures();
                row.Features = new float[]
                {
                    (float)company.RevenueGrowthPercent,
                    (float)company.ReturnOnEquityPercent,
                    (float)company.DebtToEquity
                };
                rows.Add(row);
            }

            MLContext ml = new MLContext(seed: 0);
            IDataView data = ml.Data.LoadFromEnumerable(rows);

            // önce değerleri 0-1 arasına ölçekle, sonra K-Means ile kümele
            var pipeline = ml.Transforms.NormalizeMinMax("Features")
                .Append(ml.Clustering.Trainers.KMeans("Features", numberOfClusters: clusterCount));
            var model = pipeline.Fit(data);

            // her şirket için modelin seçtiği kümeyi al
            IDataView output = model.Transform(data);
            List<ClusterPrediction> predictions =
                ml.Data.CreateEnumerable<ClusterPrediction>(output, reuseRowObject: false).ToList();

            for (int i = 0; i < companies.Count; i++)
            {
                ClusteredCompany item = new ClusteredCompany();
                item.Company = companies[i];
                item.ClusterNumber = (int)predictions[i].PredictedClusterId;
                result.Add(item);
            }

            return result;
        }
    }
}
