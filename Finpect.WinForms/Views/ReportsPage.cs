using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Finpect.Core.Reports;
using Finpect.Core.Risk;
using Finpect.WinForms.Charts;
using Finpect.WinForms.UI;

namespace Finpect.WinForms.Views
{
    // Raporlar ekranı: SQLite'a kaydedilen kararları ve analizleri listeler, özet çıkarır.
    public sealed class ReportsPage : UserControl
    {
        private readonly ComboBox periodBox = new ComboBox();
        private readonly Button deleteDecisionButton = Ui.Button("Seçili Kararı Sil");
        private readonly Label summary = Ui.Label("", 11);
        private readonly DataGridView decisionGrid = new DataGridView();
        private readonly DataGridView scenarioGrid = new DataGridView();
        private readonly DataGridView analysisGrid = new DataGridView();
        private readonly BarChart scoreChart = new BarChart();
        private readonly BarChart scenarioChart = new BarChart();
        private SqliteStorage? storage;

        public ReportsPage()
        {
            Dock = DockStyle.Fill;
            BackColor = Ui.Background;

            periodBox.Items.AddRange(new object[] { "Son 7 gün", "Son 30 gün", "Tümü" });
            periodBox.SelectedIndex = 0;
            Ui.StyleCombo(periodBox);
            periodBox.Dock = DockStyle.Top;
            periodBox.SelectedIndexChanged += (s, e) => LoadData();

            var refresh = Ui.Button("Yenile", true);
            refresh.Click += (s, e) => LoadData();
            var buttonHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 24, 0, 0) };
            buttonHost.Controls.Add(refresh);

            deleteDecisionButton.ForeColor = Ui.Red;
            deleteDecisionButton.Enabled = false;
            deleteDecisionButton.Click += (s, e) => DeleteSelectedDecision();
            var deleteHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 24, 0, 0) };
            deleteHost.Controls.Add(deleteDecisionButton);

            var inputs = Ui.Table(4);
            Ui.Cols(inputs, 25, 15, 18, 42);
            inputs.Controls.Add(Field("Dönem", periodBox), 0, 0);
            inputs.Controls.Add(buttonHost, 1, 0);
            inputs.Controls.Add(deleteHost, 2, 0);

            summary.AutoEllipsis = false;
            summary.TextAlign = ContentAlignment.TopLeft;

            SetupDecisionGrid();
            SetupScenarioGrid();
            SetupAnalysisGrid();

            // Sol taraf: kararlar ve seçilen kararın senaryoları. Sağ taraf: analiz geçmişi.
            scoreChart.Dock = DockStyle.Fill;
            scoreChart.FixedMax = 100;
            scoreChart.BarColor = Ui.Gold;
            scoreChart.EmptyText = "Analiz kaydı yok";
            scenarioChart.Dock = DockStyle.Fill;
            scenarioChart.ColorBySign = true;
            scenarioChart.ValueFormat = "N0";
            scenarioChart.EmptyText = "Karar seçilmedi";

            // Sol taraf: kararlar, altında senaryo tablosu ve kâr/zarar grafiği.
            var scenarioArea = Ui.Table(2);
            Ui.Cols(scenarioArea, 55, 45);
            scenarioArea.Controls.Add(ControlSection("Seçilen kararın senaryoları", scenarioGrid), 0, 0);
            scenarioArea.Controls.Add(ControlSection("Kâr / zarar", scenarioChart), 1, 0);

            var left = Ui.Table(1, 2);
            left.RowStyles.Clear();
            left.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
            left.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
            left.Controls.Add(ControlSection("Kayıtlı kararlar", decisionGrid), 0, 0);
            left.Controls.Add(scenarioArea, 0, 1);

            // Sağ taraf: profil bazında ortalama puan grafiği ve analiz geçmişi.
            var right = Ui.Table(1, 2);
            right.RowStyles.Clear();
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 38));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
            right.Controls.Add(ControlSection("Profil bazında ortalama puan", scoreChart), 0, 0);
            right.Controls.Add(ControlSection("Analiz geçmişi", analysisGrid), 0, 1);

            var content = Ui.Table(2);
            Ui.Cols(content, 55, 45);
            content.Controls.Add(left, 0, 0);
            content.Controls.Add(right, 1, 0);

            var wrapper = Ui.Table(1, 3);
            wrapper.Padding = new Padding(32, 24, 32, 16);
            Ui.Rows(wrapper, 80, 70, 0);
            wrapper.RowStyles[2] = new RowStyle(SizeType.Percent, 100);
            wrapper.Controls.Add(inputs, 0, 0);
            wrapper.Controls.Add(summary, 0, 1);
            wrapper.Controls.Add(content, 0, 2);
            Controls.Add(wrapper);

            // Menüden bu sayfaya her dönüldüğünde kayıtlar yeniden okunur.
            VisibleChanged += (s, e) => { if (Visible) LoadData(); };
            decisionGrid.SelectionChanged += (s, e) =>
            {
                UpdateDeleteButton();
                LoadScenarios();
            };
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                storage ??= new SqliteStorage();

                DateTime? since = periodBox.SelectedIndex switch
                {
                    0 => DateTime.Now.AddDays(-7),
                    1 => DateTime.Now.AddDays(-30),
                    _ => null
                };

                List<SavedDecision> decisions = storage.GetDecisions(since);
                List<SavedAnalysis> analyses = storage.GetAnalyses(since);

                decisionGrid.DataSource = decisions;
                analysisGrid.DataSource = analyses;
                UpdateScoreChart(analyses);
                LoadScenarios();
                ShowSummary(decisions, analyses);
                UpdateDeleteButton();
            }
            catch (Exception ex)
            {
                summary.ForeColor = Ui.Red;
                summary.Text = "Kayıtlar okunamadı: " + ex.Message;
                scoreChart.Clear();
                scenarioChart.Clear();
                decisionGrid.DataSource = null;
                analysisGrid.DataSource = null;
                scenarioGrid.DataSource = null;
                deleteDecisionButton.Enabled = false;
            }
        }

        private SavedDecision? SelectedDecision => decisionGrid.SelectedRows.Count == 1
            ? decisionGrid.SelectedRows[0].DataBoundItem as SavedDecision : null;

        private void UpdateDeleteButton()
        {
            deleteDecisionButton.Enabled = storage != null && SelectedDecision != null;
        }

        private void DeleteSelectedDecision()
        {
            if (storage == null || SelectedDecision is not SavedDecision decision)
                return;

            var answer = MessageBox.Show(
                $"{decision.CompanyCode} — {decision.CreatedAt:dd.MM.yyyy HH:mm}\n" +
                $"Sermaye: {decision.Capital:N2} {CurrencyLabel(decision.Currency)}\n\n" +
                "Seçili karar ve ona ait senaryolar kalıcı olarak silinsin mi?",
                "Kararı Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) return;

            try
            {
                // Yalnızca seçili kararın ID'si silinir; diğer kararlar ve analizler korunur.
                storage.DeleteDecision(decision.Id);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Karar silinemedi: " + ex.Message, "FINPECT",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ShowSummary(List<SavedDecision> decisions, List<SavedAnalysis> analyses)
        {
            summary.ForeColor = Ui.Text;
            if (decisions.Count == 0 && analyses.Count == 0)
            {
                summary.Text = "Bu dönemde kayıt yok. Analiz ve simülatör sonuçları kaydedildikçe burada görünür.";
                return;
            }

            string average = analyses.Count == 0
                ? "-"
                : analyses.Average(a => a.Score).ToString("0.#");
            var topCompany = analyses.GroupBy(a => a.CompanyCode)
                .OrderByDescending(g => g.Count()).FirstOrDefault();
            string invested = decisions.Count == 0 ? "-" : string.Join(" / ",
                decisions.GroupBy(d => d.Currency).OrderBy(g => g.Key)
                    .Select(g => $"{g.Sum(d => d.Capital):N2} {CurrencyLabel(g.Key)}"));

            summary.Text =
                $"Karar sayısı: {decisions.Count}    Toplam simüle edilen sermaye: {invested}\n" +
                $"Analiz sayısı: {analyses.Count}    Ortalama puan: {average}    " +
                $"En çok analiz edilen şirket: {(topCompany == null ? "-" : topCompany.Key)}";
        }

        private void LoadScenarios()
        {
            if (storage == null || decisionGrid.CurrentRow?.DataBoundItem is not SavedDecision decision)
            {
                SetScenarioCurrency(null);
                scenarioGrid.DataSource = null;
                scenarioChart.Clear();
                return;
            }
            List<ScenarioResult> scenarios = storage.GetScenarios(decision.Id);
            SetScenarioCurrency(decision.Currency);
            scenarioGrid.DataSource = scenarios;
            scenarioChart.SetData(
                scenarios.Select(s => s.ScenarioPrice.ToString("0.##")).ToArray(),
                scenarios.Select(s => (double)s.ProfitLoss).ToArray());
        }

        private static string CurrencyLabel(string currency) => currency == "TRY" ? "TL" : currency;

        private void SetScenarioCurrency(string? currency)
        {
            string unit = currency == null ? "" : " (" + CurrencyLabel(currency) + ")";
            foreach (DataGridViewColumn column in scenarioGrid.Columns)
            {
                if (column.DataPropertyName == nameof(ScenarioResult.ScenarioPrice))
                    column.HeaderText = "Senaryo fiyatı" + unit;
                else if (column.DataPropertyName == nameof(ScenarioResult.ProfitLoss))
                    column.HeaderText = "Kâr / Zarar" + unit;
            }
            scenarioChart.ValueFormat = currency == null ? "N0" : "#,##0 '" + CurrencyLabel(currency) + "'";
        }

        // Her yatırımcı profili için kayıtlı analizlerin ortalama puanını çizer.
        private void UpdateScoreChart(List<SavedAnalysis> analyses)
        {
            var groups = analyses.GroupBy(a => a.ProfileName).OrderBy(g => g.Key).ToList();
            scoreChart.SetData(
                groups.Select(g => g.Key).ToArray(),
                groups.Select(g => g.Average(a => (double)a.Score)).ToArray());
        }

        private void SetupDecisionGrid()
        {
            Ui.StyleGrid(decisionGrid);
            AddColumn(decisionGrid, "Tarih", nameof(SavedDecision.CreatedAt), "dd.MM.yyyy HH:mm");
            AddColumn(decisionGrid, "Şirket", nameof(SavedDecision.CompanyCode), "");
            AddColumn(decisionGrid, "Sermaye", nameof(SavedDecision.Capital), "N2");
            AddColumn(decisionGrid, "Alış", nameof(SavedDecision.BuyPrice), "N2");
            AddColumn(decisionGrid, "Para birimi", nameof(SavedDecision.Currency), "");
            AddColumn(decisionGrid, "Risk", nameof(SavedDecision.Level), "");
            AddColumn(decisionGrid, "Adet", nameof(SavedDecision.Shares), "N0");

            // Risk seviyesini Türkçe göster.
            decisionGrid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                if (decisionGrid.Columns[e.ColumnIndex].DataPropertyName == nameof(SavedDecision.Currency)
                    && e.Value is string currency)
                {
                    e.Value = CurrencyLabel(currency);
                    e.FormattingApplied = true;
                    return;
                }
                if (e.Value is not RiskLevel level) return;
                e.Value = level switch
                {
                    RiskLevel.Low => "Düşük",
                    RiskLevel.Medium => "Orta",
                    _ => "Yüksek"
                };
                e.FormattingApplied = true;
            };
        }

        private void SetupScenarioGrid()
        {
            Ui.StyleGrid(scenarioGrid);
            AddColumn(scenarioGrid, "Senaryo fiyatı", nameof(ScenarioResult.ScenarioPrice), "N2");
            AddColumn(scenarioGrid, "Hisse", nameof(ScenarioResult.Shares), "N0");
            AddColumn(scenarioGrid, "Kâr / Zarar", nameof(ScenarioResult.ProfitLoss), "N2");
            AddColumn(scenarioGrid, "Değişim", nameof(ScenarioResult.ChangePercent), "P1");

            // Kâr yeşil, zarar kırmızı (RiskPage ile aynı görünüm).
            scenarioGrid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || e.CellStyle == null) return;
                string property = scenarioGrid.Columns[e.ColumnIndex].DataPropertyName;
                bool colored = property == nameof(ScenarioResult.ProfitLoss)
                            || property == nameof(ScenarioResult.ChangePercent);
                if (colored && scenarioGrid.Rows[e.RowIndex].DataBoundItem is ScenarioResult row)
                {
                    e.CellStyle.ForeColor = row.ProfitLoss > 0 ? Ui.Green
                                          : row.ProfitLoss < 0 ? Ui.Red : Ui.Text;
                }
            };
        }

        private void SetupAnalysisGrid()
        {
            Ui.StyleGrid(analysisGrid);
            AddColumn(analysisGrid, "Tarih", nameof(SavedAnalysis.CreatedAt), "dd.MM.yyyy HH:mm");
            AddColumn(analysisGrid, "Şirket", nameof(SavedAnalysis.CompanyCode), "");
            AddColumn(analysisGrid, "Profil", nameof(SavedAnalysis.ProfileName), "");
            AddColumn(analysisGrid, "Puan", nameof(SavedAnalysis.Score), "N0");
            AddColumn(analysisGrid, "Yorum", nameof(SavedAnalysis.Comment), "");
        }

        private static void AddColumn(DataGridView grid, string header, string property, string format)
        {
            var column = new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                DataPropertyName = property
            };
            if (format.Length > 0) column.DefaultCellStyle.Format = format;
            grid.Columns.Add(column);
        }

        // Başlık + içerik (tablo veya grafik) bölümü. Fill olan içerik en sona (BringToFront) alınır.
        private static Panel ControlSection(string title, Control content)
        {
            Panel section = Ui.Section(title);
            section.Padding = new Padding(0, 0, 16, 8);
            section.Controls.Add(content);
            content.BringToFront();
            return section;
        }

        private static Panel Field(string caption, Control input)
        {
            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 16, 0) };
            panel.Controls.Add(input);
            var label = Ui.Label(caption, 9.5f, false, Ui.Muted);
            label.Dock = DockStyle.Top;
            label.Height = 24;
            panel.Controls.Add(label);
            return panel;
        }
    }
}
