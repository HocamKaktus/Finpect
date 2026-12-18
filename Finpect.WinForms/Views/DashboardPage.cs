using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Finpect.Core.Portfolio;
using Finpect.WinForms.Charts;
using Finpect.WinForms.UI;

namespace Finpect.WinForms.Views
{
    // Ana panel: Görsel tasarımın çalışan WinForms karşılığı.
    // Portföy manuel düzenlenir; performans ve piyasa grafikleri demo verileridir.
    public sealed class DashboardPage : UserControl
    {
        private readonly Panel scroll = new Panel();
        private readonly TableLayoutPanel layout = Ui.Table(1, 3);
        private readonly MiniChart performanceChart = new MiniChart();
        private readonly DataGridView holdingsGrid = new DataGridView();
        private readonly Dictionary<string, Button> rangeButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, Button> filterButtons = new Dictionary<string, Button>();
        private readonly PortfolioStore portfolioStore = new PortfolioStore();
        private List<PortfolioPosition> holdings = PortfolioPosition.Demo();
        private readonly DonutChart allocationChart = new DonutChart { Dock = DockStyle.Fill, Margin = Padding.Empty };
        private readonly Dictionary<int, (Label Value, Label Difference)> metrics = new();
        private readonly Label[] allocationPercentages = new Label[5];
        private string activeFilter = "Tümü";
        private bool persistenceAvailable = true;

        public DashboardPage()
        {
            BackColor = Ui.Background;
            Dock = DockStyle.Fill;
            scroll.Dock = DockStyle.Fill;
            scroll.AutoScroll = true;
            scroll.BackColor = Ui.Background;
            Controls.Add(scroll);

            layout.Dock = DockStyle.None;
            layout.Padding = new Padding(24, 5, 24, 10);
            layout.Height = 880;
            Ui.Cols(layout, 100);
            Ui.Rows(layout, 135, 353, 347);
            scroll.Controls.Add(layout);
            scroll.Resize += (s, e) =>
            {
                layout.Width = Math.Max(1080, scroll.ClientSize.Width - 2);
            };
            layout.Width = 1400;

            LoadPortfolio();
            BuildKpis();
            BuildUpperContent();
            BuildLowerContent();
            SetRange("3A");
            RefreshPortfolio();
        }

        private void BuildKpis()
        {
            var line = Ui.Table(4);
            Ui.Cols(line, 25, 25, 25, 25);
            line.Padding = new Padding(0, 8, 0, 18);
            line.Margin = Padding.Empty;
            layout.Controls.Add(line, 0, 0);

            AddMetric(line, 0, "Portföy Değeri (USD)", "", "", false);
            AddMetric(line, 1, "Toplam Getiri", "", "", false);
            AddMetric(line, 2, "Günlük Değişim (Demo)", "+$14.360", "+%4,72", true);
            AddMetric(line, 3, "Nakit Bakiye", "", "", false);
        }

        private void AddMetric(TableLayoutPanel parent, int index, string caption,
            string value, string difference, bool green)
        {
            var metric = Ui.Table(1, 3);
            metric.Padding = new Padding(index == 0 ? 6 : 25, 8, 8, 4);
            metric.Margin = new Padding(0, 0, 8, 0);
            Ui.Cols(metric, 100);
            Ui.Rows(metric, 35, 46, 28);
            metric.Controls.Add(Ui.Label(caption, 10.2f, color: Ui.Muted), 0, 0);
            var valueLabel = Ui.Label(value, 21, true, green ? Ui.Green : Ui.Text);
            var differenceLabel = Ui.Label(difference, 9.5f, true, Ui.Green);
            metric.Controls.Add(valueLabel, 0, 1);
            metric.Controls.Add(differenceLabel, 0, 2);
            metrics[index] = (valueLabel, differenceLabel);
            if (index > 0)
            {
                metric.Paint += (s, e) =>
                {
                    using var separator = new Pen(Ui.Divider);
                    e.Graphics.DrawLine(separator, 1, 8, 1, metric.Height - 9);
                };
            }
            parent.Controls.Add(metric, index, 0);
        }

        private void BuildUpperContent()
        {
            var upper = Ui.Table(3, 1);
            Ui.Cols(upper, 48, 30, 22);
            upper.Padding = new Padding(0, 17, 0, 13);
            upper.Margin = Padding.Empty;
            layout.Controls.Add(upper, 0, 1);

            // 1: Büyük performans grafiği
            var perf = Ui.Table(1, 2);
            Ui.Rows(perf, 44, 270);
            perf.Padding = new Padding(5, 0, 24, 0);
            perf.Margin = Padding.Empty;
            var pHead = Ui.Table(2);
            Ui.Cols(pHead, 43, 57);
            pHead.Controls.Add(Ui.Title("Performans (Demo)", 14), 0, 0);
            var choices = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false, BackColor = Ui.Background, Margin = Padding.Empty
            };
            foreach (string range in new[] { "Tümü", "1Y", "3A", "1A", "1H", "1G" })
            {
                string picked = range;
                var b = Ui.Button(range);
                b.Dock = DockStyle.None;
                b.Width = range == "Tümü" ? 58 : 43;
                b.Height = 32;
                b.Font = new Font("Segoe UI", 9.5f);
                b.Click += (s, e) => SetRange(picked);
                rangeButtons.Add(range, b);
                choices.Controls.Add(b);
            }
            pHead.Controls.Add(choices, 1, 0);
            perf.Controls.Add(pHead, 0, 0);
            performanceChart.Dock = DockStyle.Fill;
            perf.Controls.Add(performanceChart, 0, 1);
            upper.Controls.Add(perf, 0, 0);

            // 2: Donut ve dağılım legend'ı
            var allocation = Ui.Table(1, 2);
            Ui.Rows(allocation, 44, 270);
            allocation.Padding = new Padding(14, 0, 13, 0);
            allocation.Controls.Add(Ui.Title("Portföy Dağılımı", 14), 0, 0);
            var allocBody = Ui.Table(2);
            Ui.Cols(allocBody, 56, 44);
            allocBody.Controls.Add(allocationChart, 0, 0);
            var legends = Ui.Table(1, 5);
            Ui.Cols(legends, 100);
            Ui.Rows(legends, 43, 43, 43, 43, 43);
            var names = PortfolioPosition.Categories;
            var colors = allocationChart.Colors;
            for (int i = 0; i < names.Count; i++)
            {
                var row = Ui.Table(3);
                Ui.Cols(row, 12, 60, 28);
                var square = new Panel
                {
                    Width = 10, Height = 10, BackColor = colors[i], Anchor = AnchorStyles.Left,
                    Margin = new Padding(1, 0, 0, 0)
                };
                row.Controls.Add(square, 0, 0);
                row.Controls.Add(Ui.Label(names[i], 9.2f), 1, 0);
                allocationPercentages[i] = Ui.Label("", 9.2f, alignment: ContentAlignment.MiddleRight);
                row.Controls.Add(allocationPercentages[i], 2, 0);
                legends.Controls.Add(row, 0, i);
            }
            allocBody.Controls.Add(legends, 1, 0);
            allocation.Controls.Add(allocBody, 0, 1);
            upper.Controls.Add(allocation, 1, 0);

            // 3: İzleme listesi; sadece demo veri
            var watch = Ui.Table(1, 2);
            Ui.Rows(watch, 44, 270);
            watch.Padding = new Padding(24, 0, 4, 0);
            var watchHeading = Ui.Title("İzleme Listesi (Demo)", 14);
            watch.Controls.Add(watchHeading, 0, 0);
            var watchRows = Ui.Table(1, 6);
            Ui.Cols(watchRows, 100);
            Ui.Rows(watchRows, 31, 42, 42, 42, 42, 42);
            watchRows.Controls.Add(CreateListRow("Sembol", "Örnek USD", "Değişim", true), 0, 0);
            watchRows.Controls.Add(CreateListRow("NVDA", "$120,00", "+%4,8"), 0, 1);
            watchRows.Controls.Add(CreateListRow("MSFT", "$375,00", "+%1,9"), 0, 2);
            watchRows.Controls.Add(CreateListRow("AAPL", "$200,00", "-%2,3"), 0, 3);
            watchRows.Controls.Add(CreateListRow("KO", "$60,00", "+%3,1"), 0, 4);
            watchRows.Controls.Add(CreateListRow("TSLA", "$230,00", "+%7,2"), 0, 5);
            watch.Controls.Add(watchRows, 0, 1);
            upper.Controls.Add(watch, 2, 0);
        }

        private static TableLayoutPanel CreateListRow(string a, string b, string c, bool heading = false)
        {
            var row = Ui.Table(3);
            Ui.Cols(row, 25, 43, 32);
            row.Controls.Add(Ui.Label(a, heading ? 8.5f : 10,
                !heading, heading ? Ui.Muted : Ui.Text), 0, 0);
            row.Controls.Add(Ui.Label(b, 9.5f, color: heading ? Ui.Muted : Ui.Text,
                alignment: ContentAlignment.MiddleRight), 1, 0);
            row.Controls.Add(Ui.Label(c, 9.5f, !heading,
                heading ? Ui.Muted : c.StartsWith("-") ? Ui.Red : Ui.Green,
                ContentAlignment.MiddleRight), 2, 0);
            return row;
        }

        private void BuildLowerContent()
        {
            var bottom = Ui.Table(2);
            Ui.Cols(bottom, 73, 27);
            bottom.Padding = new Padding(0, 8, 0, 0);
            bottom.Margin = Padding.Empty;
            layout.Controls.Add(bottom, 0, 2);

            var holdingsSection = Ui.Table(1, 3);
            Ui.Rows(holdingsSection, 45, 40, 235);
            holdingsSection.Padding = new Padding(5, 0, 26, 0);
            var titleRow = Ui.Table(2);
            Ui.Cols(titleRow, 32, 68);
            titleRow.Controls.Add(Ui.Title("Portföy Detayı", 14), 0, 0);
            var filterBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false, BackColor = Ui.Background, Margin = Padding.Empty
            };
            foreach (string filter in new[] { "ETF", "Nakit", "Emtia", "Kripto", "Hisse", "Tümü" })
            {
                string picked = filter;
                var b = Ui.Button(filter);
                b.Dock = DockStyle.None;
                b.Width = filter == "Tümü" ? 65 : 62;
                b.Height = 31;
                b.Font = new Font("Segoe UI", 9.3f);
                b.Click += (s, e) => RefreshHoldings(picked);
                filterButtons.Add(filter, b);
                filterBar.Controls.Add(b);
            }
            titleRow.Controls.Add(filterBar, 1, 0);
            holdingsSection.Controls.Add(titleRow, 0, 0);
            var actions = Ui.Table(4);
            Ui.Cols(actions, 49, 17, 18, 16);
            actions.Controls.Add(Ui.Label("USD · Manuel fiyatlar; canlı veri değil", 8.7f, color: Ui.Muted), 0, 0);
            var add = Ui.Button("+ Ekle", true);
            add.Click += (s, e) => EditHolding(null);
            actions.Controls.Add(add, 1, 0);
            var edit = Ui.Button("Düzenle");
            edit.Click += (s, e) => { if (SelectedIndex() is int index) EditHolding(index); };
            actions.Controls.Add(edit, 2, 0);
            var remove = Ui.Button("Sil");
            remove.Click += (s, e) => RemoveHolding();
            actions.Controls.Add(remove, 3, 0);
            holdingsSection.Controls.Add(actions, 0, 1);

            Ui.StyleGrid(holdingsGrid);
            holdingsGrid.Columns.Add("Name", "Varlık");
            holdingsGrid.Columns.Add("Category", "Tür");
            holdingsGrid.Columns.Add("Amount", "Adet");
            holdingsGrid.Columns.Add("Price", "Güncel Fiyat");
            holdingsGrid.Columns.Add("Value", "Değer");
            holdingsGrid.Columns.Add("Return", "Getiri (%)");
            holdingsGrid.Columns[0].FillWeight = 32;
            holdingsGrid.Columns[1].FillWeight = 13;
            holdingsGrid.Columns[2].FillWeight = 10;
            holdingsGrid.Columns[3].FillWeight = 17;
            holdingsGrid.Columns[4].FillWeight = 14;
            holdingsGrid.Columns[5].FillWeight = 14;
            holdingsGrid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            holdingsGrid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && holdingsGrid.Rows[e.RowIndex].Tag is int index)
                    EditHolding(index);
            };
            holdingsSection.Controls.Add(holdingsGrid, 0, 2);
            bottom.Controls.Add(holdingsSection, 0, 0);

            var market = Ui.Table(1, 2);
            Ui.Rows(market, 45, 250);
            market.Padding = new Padding(22, 0, 2, 0);
            market.Controls.Add(Ui.Title("Piyasa Özeti (Demo)", 14), 0, 0);
            var marketRows = Ui.Table(1, 5);
            Ui.Cols(marketRows, 100);
            Ui.Rows(marketRows, 44, 44, 44, 44, 44);
            marketRows.Controls.Add(CreateListRow("BIST 100*", "9.200", "+%0,8"), 0, 0);
            marketRows.Controls.Add(CreateListRow("S&P 500*", "6.020", "+%1,2"), 0, 1);
            marketRows.Controls.Add(CreateListRow("USD/TRY*", "34,20", "+%0,2"), 0, 2);
            marketRows.Controls.Add(CreateListRow("BTC/USD*", "60.000", "-%2,3"), 0, 3);
            marketRows.Controls.Add(Ui.Label("* Temsili piyasa verisi", 8.5f, color: Ui.Muted), 0, 4);
            market.Controls.Add(marketRows, 0, 1);
            bottom.Controls.Add(market, 1, 0);
        }

        private void SetRange(string selected)
        {
            foreach (var item in rangeButtons)
            {
                item.Value.BackColor = item.Key == selected ? Ui.Selected : Ui.Background;
                item.Value.Font = new Font("Segoe UI", 9.5f,
                    item.Key == selected ? FontStyle.Bold : FontStyle.Regular);
            }
            int count = selected switch
            {
                "1G" => 20, "1H" => 30, "1A" => 42,
                "3A" => 70, "1Y" => 90, _ => 100
            };
            // Aynı aralık seçildiğinde aynı grafik üretilir: test edilebilir demo.
            var random = new Random(42 + count);
            double value = 245000;
            var points = new double[count];
            for (int i = 0; i < count; i++)
            {
                value += 83000.0 / count + (random.NextDouble() - 0.5) * 8500;
                points[i] = value;
            }
            double correction = 318450 - points[count - 1];
            for (int i = 0; i < count; i++)
                points[i] += correction * i / Math.Max(1, count - 1);
            performanceChart.SetValues(points);
        }

        private static string Money(decimal amount) => "$" + amount.ToString("N2");
        private static string Percent(decimal amount) => amount.ToString("+0.##;-0.##;0") + "%";

        private void RefreshPortfolio()
        {
            decimal total = holdings.Sum(h => h.Value);
            decimal cost = holdings.Sum(h => h.Cost);
            decimal gain = total - cost;
            metrics[0].Value.Text = Money(total);
            metrics[1].Value.Text = Money(gain);
            metrics[1].Value.ForeColor = gain < 0 ? Ui.Red : Ui.Green;
            metrics[1].Difference.Text = cost == 0 ? "—" : Percent(gain / cost * 100);
            metrics[1].Difference.ForeColor = gain < 0 ? Ui.Red : Ui.Green;
            metrics[3].Value.Text = Money(holdings.Where(h => h.Category == "Nakit").Sum(h => h.Value));

            decimal[] percentages = PortfolioPosition.Allocation(holdings);
            allocationChart.Percentages = percentages.Select(p => (double)p).ToArray();
            allocationChart.TotalText = total >= 10000000 ? (total / 1000000).ToString("0.#") + "M" : total.ToString("N0");
            allocationChart.Invalidate();
            for (int j = 0; j < percentages.Length; j++)
                allocationPercentages[j].Text = percentages[j].ToString("0.#") + "%";

            RefreshHoldings(activeFilter);
        }

        private void RefreshHoldings(string selected)
        {
            activeFilter = selected;
            foreach (var item in filterButtons)
                item.Value.BackColor = item.Key == selected ? Ui.Selected : Ui.Background;
            holdingsGrid.Rows.Clear();
            for (int i = 0; i < holdings.Count; i++)
            {
                var holding = holdings[i];
                if (selected != "Tümü" && holding.Category != selected) continue;
                int index = holdingsGrid.Rows.Add(holding.Name, holding.Category,
                    holding.Amount.ToString("0.####"), "$" + holding.CurrentPrice.ToString("#,0.00##"),
                    Money(holding.Value), Percent(holding.ReturnPercent));
                holdingsGrid.Rows[index].Tag = i;
                holdingsGrid.Rows[index].Cells[5].Style.ForeColor =
                    holding.ReturnPercent < 0 ? Ui.Red : Ui.Green;
            }
            holdingsGrid.ClearSelection();
        }

        private int? SelectedIndex()
        {
            if (holdingsGrid.SelectedRows.Count > 0 &&
                holdingsGrid.SelectedRows[0].Tag is int index)
                return index;
            MessageBox.Show(this, "Önce portföyden bir varlık seçin.", "Finpect",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return null;
        }

        private void LoadPortfolio()
        {
            try
            {
                var saved = portfolioStore.Load();
                if (saved != null) holdings = saved;
            }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                persistenceAvailable = false;
                MessageBox.Show("Portföy dosyası okunamadı. Demo verileri açıldı; bu oturumda yapılan değişiklikler kaydedilmeyecek.",
                    "Finpect", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void EditHolding(int? index)
        {
            using var dialog = new PortfolioEditForm(index.HasValue ? holdings[index.Value] : null);
            if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Position is not PortfolioPosition position)
                return;

            var updated = new List<PortfolioPosition>(holdings);
            if (index.HasValue) updated[index.Value] = position;
            else updated.Add(position);

            if (ApplyPortfolio(updated))
                RefreshHoldings("Tümü");
        }

        private void RemoveHolding()
        {
            if (SelectedIndex() is not int index) return;
            if (MessageBox.Show(this, holdings[index].Name + " portföyden silinsin mi?",
                "Finpect", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)
                != DialogResult.Yes) return;
            var updated = new List<PortfolioPosition>(holdings);
            updated.RemoveAt(index);
            ApplyPortfolio(updated);
        }

        private bool ApplyPortfolio(List<PortfolioPosition> updated)
        {
            try
            {
                if (persistenceAvailable) portfolioStore.Save(updated);
            }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                MessageBox.Show(this, "Portföy kaydedilemedi. Mevcut portföy değiştirilmedi.", "Finpect",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            holdings = updated;
            RefreshPortfolio();
            return true;
        }
    }
}
