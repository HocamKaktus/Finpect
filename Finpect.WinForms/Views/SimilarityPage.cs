using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Finpect.Core.Data;
using Finpect.WinForms.UI;

namespace Finpect.WinForms.Views
{
    // Şirket Benzerliği ekranı: şirketleri kümeler halinde gösterir
    public sealed class SimilarityPage : UserControl
    {
        private readonly ComboBox clusterBox = new ComboBox();
        private readonly DataGridView grid = new DataGridView();
        private List<ClusteredCompany> clustered = new List<ClusteredCompany>();

        public SimilarityPage()
        {
            Dock = DockStyle.Fill;
            BackColor = Ui.Background;
            Padding = new Padding(32, 24, 32, 16);

            Ui.StyleCombo(clusterBox);
            clusterBox.Dock = DockStyle.Top;
            clusterBox.SelectedIndexChanged += (s, e) => ShowSelectedCluster();

            Ui.StyleGrid(grid);
            AddColumn("Şirket", nameof(ClusteredCompany.Name), "");
            AddColumn("Sektör", nameof(ClusteredCompany.Sector), "");
            AddColumn("Gelir büyümesi (%)", nameof(ClusteredCompany.RevenueGrowthPercent), "N1");
            AddColumn("Özkaynak kârlılığı (%)", nameof(ClusteredCompany.ReturnOnEquityPercent), "N1");
            AddColumn("Borç / Özkaynak", nameof(ClusteredCompany.DebtToEquity), "N2");
            AddColumn("Küme", nameof(ClusteredCompany.ClusterName), "");

            Controls.Add(grid);
            Controls.Add(clusterBox);

            LoadData();
        }

        // CSV'yi okur, şirketleri 3 kümeye ayırır ve seçim kutusunu doldurur
        private void LoadData()
        {
            try
            {
                string path = Path.Combine(AppContext.BaseDirectory, "Data", "companies.csv");
                clustered = CompanyClusterer.Cluster(CsvCompanyLoader.Load(path), 3);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Veri okunamadı: " + ex.Message, "FINPECT");
                return;
            }

            clusterBox.Items.Add("Tüm kümeler");
            foreach (int number in clustered.Select(c => c.ClusterNumber).Distinct().OrderBy(n => n))
                clusterBox.Items.Add("Küme " + number);
            clusterBox.SelectedIndex = 0;
        }

        // Seçilen kümedeki şirketleri tabloya koyar
        private void ShowSelectedCluster()
        {
            string selected = clusterBox.SelectedItem?.ToString() ?? "";
            if (selected == "Tüm kümeler")
                grid.DataSource = clustered.OrderBy(c => c.ClusterNumber).ToList();
            else
                grid.DataSource = clustered.Where(c => c.ClusterName == selected).ToList();
        }

        private void AddColumn(string header, string property, string format)
        {
            var column = new DataGridViewTextBoxColumn { HeaderText = header, DataPropertyName = property };
            column.DefaultCellStyle.Format = format;
            grid.Columns.Add(column);
        }
    }
}
