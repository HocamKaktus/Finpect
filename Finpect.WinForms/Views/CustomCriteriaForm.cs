using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Finpect.Core.Models;
using Finpect.Core.Profiles;
using Finpect.Core.Services;
using Finpect.WinForms.UI;

namespace Finpect.WinForms.Views
{
    // Kriterlerin seçildiği ve sonuçların gösterildiği ayrı pencere.
    internal sealed class CustomCriteriaForm : Form
    {
        private readonly Company company;
        private readonly List<CustomCriterion> criteria;
        private readonly InvestorAnalysisService service;
        private readonly ComboBox metricBox = new ComboBox();
        private readonly ComboBox operatorBox = new ComboBox();
        private readonly NumericUpDown thresholdBox = new NumericUpDown();
        private readonly DataGridView grid = new DataGridView();
        private readonly Label summary = Ui.Title("", 14);
        private readonly Label detail = Ui.Label("", 10, color: Ui.Muted);
        private readonly FinancialMetric[] metrics = Enum.GetValues<FinancialMetric>();
        private readonly CriterionOperator[] operators = Enum.GetValues<CriterionOperator>();

        public CustomCriteriaForm(Company company, List<CustomCriterion> criteria, InvestorAnalysisService service)
        {
            this.company = company;
            this.criteria = criteria;
            this.service = service;

            Text = "FINPECT | Özel Kriter Analizi";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(960, 590);
            MinimumSize = new Size(820, 520);
            BackColor = Ui.Background;
            ForeColor = Ui.Text;
            Font = new Font("Segoe UI", 10);
            AutoScaleMode = AutoScaleMode.Dpi;
            ShowInTaskbar = false;
            MinimizeBox = false;

            var layout = Ui.Table(1, 7);
            layout.Padding = new Padding(25, 16, 25, 18);
            Ui.Cols(layout, 100);
            Ui.Rows(layout, 44, 30, 80, 46, 0, 52, 40);
            layout.RowStyles[4] = new RowStyle(SizeType.Percent, 100);
            Controls.Add(layout);
            layout.Controls.Add(Ui.Title("Kendi kriterlerinle analiz et", 21), 0, 0);
            layout.Controls.Add(Ui.Label(company.DisplayName + "  |  Örnek şirket verileri", 10, color: Ui.Muted), 0, 1);

            // Açılır listeler finansal göstergeyi ve matematiksel operatörü belirler.
            Ui.StyleCombo(metricBox);
            Ui.StyleCombo(operatorBox);
            foreach (FinancialMetric metric in metrics) metricBox.Items.Add(CustomCriterion.MetricName(metric));
            foreach (CriterionOperator op in operators) operatorBox.Items.Add(CustomCriterion.OperatorText(op));
            metricBox.SelectedIndex = 0;
            operatorBox.SelectedIndex = 1;
            metricBox.Dock = DockStyle.Fill;
            operatorBox.Dock = DockStyle.Fill;
            metricBox.Margin = new Padding(0, 3, 12, 3);
            operatorBox.Margin = new Padding(0, 3, 12, 3);

            thresholdBox.DecimalPlaces = 4;
            thresholdBox.Minimum = -1000000000m;
            thresholdBox.Maximum = 1000000000m;
            thresholdBox.Value = 15;
            thresholdBox.Increment = 0.1m;
            thresholdBox.BackColor = Color.FromArgb(30, 36, 37);
            thresholdBox.ForeColor = Ui.Text;
            thresholdBox.BorderStyle = BorderStyle.FixedSingle;
            thresholdBox.Dock = DockStyle.Fill;
            thresholdBox.Margin = new Padding(0, 3, 12, 3);

            var inputs = Ui.Table(4, 2);
            Ui.Cols(inputs, 43, 14, 23, 20);
            Ui.Rows(inputs, 26, 38);
            inputs.Controls.Add(Ui.Label("FİNANSAL GÖSTERGE", 9, true, Ui.Muted), 0, 0);
            inputs.Controls.Add(Ui.Label("KOŞUL", 9, true, Ui.Muted), 1, 0);
            inputs.Controls.Add(Ui.Label("SINIR DEĞER", 9, true, Ui.Muted), 2, 0);
            inputs.Controls.Add(metricBox, 0, 1);
            inputs.Controls.Add(operatorBox, 1, 1);
            inputs.Controls.Add(thresholdBox, 2, 1);
            var add = Ui.Button("+ Kriter Ekle", true);
            add.Click += (s, e) => AddCriterion();
            inputs.Controls.Add(add, 3, 1);
            layout.Controls.Add(inputs, 0, 2);

            var actions = Ui.Table(3);
            Ui.Cols(actions, 44, 28, 28);
            actions.Controls.Add(Ui.Title("Seçilen kriterler ve sonuçlar", 13), 0, 0);
            var remove = Ui.Button("Seçili kriteri sil");
            remove.Click += (s, e) =>
            {
                if (grid.SelectedRows.Count == 0) return;
                int index = grid.SelectedRows[0].Index;
                if (index >= 0 && index < criteria.Count) criteria.RemoveAt(index);
                RefreshResults();
            };
            var clear = Ui.Button("Tümünü temizle");
            clear.Click += (s, e) => { criteria.Clear(); RefreshResults(); };
            actions.Controls.Add(remove, 1, 0);
            actions.Controls.Add(clear, 2, 0);
            layout.Controls.Add(actions, 0, 3);

            Ui.StyleGrid(grid);
            grid.Columns.Add("Rule", "KRİTER");
            grid.Columns.Add("Status", "DURUM");
            grid.Columns.Add("Actual", "ŞİRKET DEĞERİ / AÇIKLAMA");
            grid.Columns[0].FillWeight = 45;
            grid.Columns[1].FillWeight = 19;
            grid.Columns[2].FillWeight = 36;
            foreach (DataGridViewColumn column in grid.Columns)
                column.SortMode = DataGridViewColumnSortMode.NotSortable;
            layout.Controls.Add(grid, 0, 4);

            var bottom = Ui.Table(2);
            Ui.Cols(bottom, 78, 22);
            bottom.Controls.Add(summary, 0, 0);
            var close = Ui.Button("Kapat");
            close.Click += (s, e) => Close();
            bottom.Controls.Add(close, 1, 0);
            layout.Controls.Add(bottom, 0, 5);
            detail.AutoEllipsis = false;
            layout.Controls.Add(detail, 0, 6);

            RefreshResults();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            WindowTitleBar.Apply(Handle);
        }

        private void AddCriterion()
        {
            if (metricBox.SelectedIndex < 0 || operatorBox.SelectedIndex < 0) return;
            var rule = new CustomCriterion(metrics[metricBox.SelectedIndex],
                operators[operatorBox.SelectedIndex], (double)thresholdBox.Value);

            if (criteria.Any(c => c.Metric == rule.Metric && c.Operator == rule.Operator && c.Threshold == rule.Threshold))
            {
                MessageBox.Show(this, "Bu kriter zaten ekli.", "FINPECT", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            criteria.Add(rule);
            RefreshResults();
        }

        // Puanlama arayüzde yeniden yazılmaz; mevcut analiz servisi kullanılır.
        private void RefreshResults()
        {
            grid.Rows.Clear();
            if (criteria.Count == 0)
            {
                summary.Text = "Uyum puanı: — / 100";
                summary.ForeColor = Ui.Text;
                detail.Text = "Bir gösterge, koşul ve sınır değeri seçerek ilk kriterini ekle.";
                return;
            }

            var result = service.Analyze(company, new CustomInvestorProfile(criteria));
            foreach (CriterionResult item in result.Criteria)
            {
                int row = grid.Rows.Add(item.Title, item.Status, item.Explanation);
                grid.Rows[row].Cells[1].Style.ForeColor = item.Passed == true
                    ? Ui.Green : item.Passed == false ? Ui.Red : Ui.Gold;
            }

            int used = result.Criteria.Count(c => c.Passed.HasValue);
            int passed = result.Criteria.Count(c => c.Passed == true);
            summary.Text = used == 0 ? "Uyum puanı: — / 100" : "Uyum puanı: " + result.Score + " / 100";
            summary.ForeColor = used == 0 ? Ui.Muted : Ui.Green;
            detail.Text = passed + "/" + used + " değerlendirilebilir kriter uygun. "
                + (criteria.Count - used) + " veri yok. Puan yatırım getirisi tahmini değildir.";
            grid.ClearSelection();
        }
    }
}
