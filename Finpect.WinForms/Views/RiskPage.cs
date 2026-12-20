using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Finpect.Core.Models;
using Finpect.Core.Reports;
using Finpect.Core.Risk;
using Finpect.WinForms.UI;

namespace Finpect.WinForms.Views
{
    // Risk Simülatörü ekranı: kullanıcı girdileri alır, hesabı Finpect.Core'daki sınıflara yaptırır.
    public sealed class RiskPage : UserControl
    {
        private readonly TextBox capitalBox = StyledBox("10000");
        private readonly TextBox priceBox = StyledBox("50");
        private readonly ComboBox levelBox = new ComboBox();
        private readonly Label summary = Ui.Label("", 11);
        private readonly DataGridView grid = new DataGridView();
        private readonly PositionCalculator calculator = new PositionCalculator();
        private readonly Simulator simulator = new Simulator();
        private readonly ComboBox companyBox = new ComboBox();
        private readonly List<Company> companies;
        private SqliteStorage? storage;
        // Kaydet butonu için son geçerli hesaplamanın sonuçları.
        private IReadOnlyList<ScenarioResult>? lastResults;
        private string? lastCompanyCode;
        private decimal lastCapital, lastPrice;
        private RiskLevel lastLevel;

        public RiskPage(IReadOnlyList<Company> companyData)
        {
            companies = new List<Company>(companyData);
            Dock = DockStyle.Fill;
            BackColor = Ui.Background;

            levelBox.Items.AddRange(new object[] { "Düşük", "Orta", "Yüksek" });
            levelBox.SelectedIndex = 1;
            Ui.StyleCombo(levelBox);
            levelBox.Dock = DockStyle.Top;

            var calculate = Ui.Button("Hesapla", true);
            calculate.Click += (s, e) => Calculate();
            var buttonHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 24, 0, 0) };
            buttonHost.Controls.Add(calculate);

            Ui.StyleCombo(companyBox);
            companyBox.Dock = DockStyle.Top;
            companyBox.DataSource = companies;
            companyBox.DisplayMember = nameof(Company.DisplayName);
            priceBox.ReadOnly = true;
            priceBox.TabStop = false;
            companyBox.SelectedIndexChanged += (s, e) =>
            {
                if (companyBox.SelectedItem is Company c)
                    priceBox.Text = c.Price.ToString("0.##");
                InvalidateCalculation();
            };
            if (companies.Count > 0)
                priceBox.Text = companies[0].Price.ToString("0.##");
            var save = Ui.Button("Kararı Kaydet");
            save.Click += (s, e) => SaveDecision();
            var saveHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 24, 0, 0) };
            saveHost.Controls.Add(save);

            var inputs = Ui.Table(6);
            Ui.Cols(inputs, 15, 15, 24, 16, 15, 15);
            inputs.Controls.Add(Field("Sermaye (USD)", capitalBox), 0, 0);
            inputs.Controls.Add(Field("Alış fiyatı (USD)", priceBox), 1, 0);
            inputs.Controls.Add(Field("Şirket", companyBox), 2, 0);
            inputs.Controls.Add(Field("Risk seviyesi", levelBox), 3, 0);
            inputs.Controls.Add(buttonHost, 4, 0);
            inputs.Controls.Add(saveHost, 5, 0);

            summary.AutoEllipsis = false;
            summary.TextAlign = ContentAlignment.TopLeft;

            SetupGrid();

            var wrapper = Ui.Table(1, 3);
            wrapper.Padding = new Padding(32, 24, 32, 16);
            Ui.Rows(wrapper, 80, 70, 0);
            wrapper.RowStyles[2] = new RowStyle(SizeType.Percent, 100);
            wrapper.Controls.Add(inputs, 0, 0);
            wrapper.Controls.Add(summary, 0, 1);
            wrapper.Controls.Add(grid, 0, 2);
            Controls.Add(wrapper);

            capitalBox.TextChanged += (s, e) => InvalidateCalculation();
            levelBox.SelectedIndexChanged += (s, e) => InvalidateCalculation();
            Calculate();
        }

        private void SetupGrid()
        {
            Ui.StyleGrid(grid);
            AddColumn("Senaryo fiyatı (USD)", nameof(ScenarioResult.ScenarioPrice), "N2");
            AddColumn("Hisse adedi", nameof(ScenarioResult.Shares), "N0");
            AddColumn("Kâr / Zarar (USD)", nameof(ScenarioResult.ProfitLoss), "N2");
            AddColumn("Değişim", nameof(ScenarioResult.ChangePercent), "P1");

            // Kâr yeşil, zarar kırmızı görünsün.
            grid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || e.CellStyle == null) return;
                string property = grid.Columns[e.ColumnIndex].DataPropertyName;
                bool colored = property == nameof(ScenarioResult.ProfitLoss)
                            || property == nameof(ScenarioResult.ChangePercent);
                if (colored && grid.Rows[e.RowIndex].DataBoundItem is ScenarioResult row)
                {
                    e.CellStyle.ForeColor = row.ProfitLoss > 0 ? Ui.Green
                                          : row.ProfitLoss < 0 ? Ui.Red : Ui.Text;
                }
            };
        }

        private void AddColumn(string header, string property, string format)
        {
            var column = new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                DataPropertyName = property
            };
            column.DefaultCellStyle.Format = format;
            grid.Columns.Add(column);
        }

        private void InvalidateCalculation()
        {
            lastResults = null;
            lastCompanyCode = null;
            grid.DataSource = null;
            summary.ForeColor = Ui.Text;
            summary.Text = "Girdiler değişti. Yeni sonuç için Hesapla düğmesine basın.";
        }

        private void Calculate()
        {
            if (companyBox.SelectedItem is not Company company || levelBox.SelectedIndex < 0
                || !decimal.TryParse(capitalBox.Text, out decimal capital) || capital <= 0
                || !decimal.TryParse(priceBox.Text, out decimal price) || price <= 0)
            {
                summary.ForeColor = Ui.Red;
                summary.Text = "Sermaye ve alış fiyatı sıfırdan büyük bir sayı olmalı.";
                grid.DataSource = null;
                lastResults = null;
                lastCompanyCode = null;
                return;
            }

            var level = (RiskLevel)levelBox.SelectedIndex;
            var profile = RiskProfile.For(level);
            decimal amount = calculator.GetInvestmentAmount(capital, profile);
            int shares = calculator.GetShareCount(amount, price);
            decimal stopLoss = calculator.GetStopLossPrice(price, profile);
            decimal takeProfit = calculator.GetTakeProfitPrice(price, profile);

            // Senaryolar: alış fiyatının %80, %90, %100, %110 ve %120'si.
            var scenarioPrices = new[] { 0.8m, 0.9m, 1m, 1.1m, 1.2m }.Select(f => price * f);
            var results = simulator.Run(capital, price, level, scenarioPrices);

            summary.ForeColor = Ui.Text;
            summary.Text =
                $"Yatırılacak tutar: {amount:N2} USD  ({shares} hisse)\n" +
                $"Zarar eşiği fiyatı: {stopLoss:N2} USD    Hedef fiyat: {takeProfit:N2} USD    " +
                $"Risk/getiri oranı: 1 : {profile.RiskRewardRatio:0.##}";
            var list = results.ToList();
            lastResults = list;
            lastCompanyCode = company.Code;
            lastCapital = capital;
            lastPrice = price;
            lastLevel = level;
            grid.DataSource = list;
        }

        // Son hesaplanan kararı ve senaryolarını SQLite'a kaydeder (Raporlar ekranında görünür).
        private void SaveDecision()
        {
            if (lastResults == null || lastCompanyCode == null)
            {
                MessageBox.Show("Önce geçerli değerlerle hesaplama yapın.", "FINPECT",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                storage ??= new SqliteStorage();
                storage.SaveDecision(lastCompanyCode, lastCapital, lastPrice, lastLevel, lastResults, "USD");
                MessageBox.Show("Karar kaydedildi. Raporlar ekranında görebilirsiniz.", "FINPECT",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Karar kaydedilemedi: " + ex.Message, "FINPECT",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static TextBox StyledBox(string text) => new TextBox
        {
            Text = text,
            Dock = DockStyle.Top,
            BackColor = Color.FromArgb(30, 36, 37),
            ForeColor = Ui.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 11)
        };

        // Üstte küçük başlık, altta giriş kutusu olan bir alan.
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
