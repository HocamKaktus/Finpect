using System.Drawing;
using System.Linq;
using System.Windows.Forms;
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

        public RiskPage()
        {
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

            var inputs = Ui.Table(4);
            Ui.Cols(inputs, 25, 25, 25, 25);
            inputs.Controls.Add(Field("Sermaye (TL)", capitalBox), 0, 0);
            inputs.Controls.Add(Field("Alış fiyatı (TL)", priceBox), 1, 0);
            inputs.Controls.Add(Field("Risk seviyesi", levelBox), 2, 0);
            inputs.Controls.Add(buttonHost, 3, 0);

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

            Calculate();
        }

        private void SetupGrid()
        {
            Ui.StyleGrid(grid);
            AddColumn("Senaryo fiyatı (TL)", nameof(ScenarioResult.ScenarioPrice), "N2");
            AddColumn("Hisse adedi", nameof(ScenarioResult.Shares), "N0");
            AddColumn("Kâr / Zarar (TL)", nameof(ScenarioResult.ProfitLoss), "N2");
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

        private void Calculate()
        {
            if (!decimal.TryParse(capitalBox.Text, out decimal capital) || capital <= 0
                || !decimal.TryParse(priceBox.Text, out decimal price) || price <= 0)
            {
                summary.ForeColor = Ui.Red;
                summary.Text = "Sermaye ve alış fiyatı sıfırdan büyük bir sayı olmalı.";
                grid.DataSource = null;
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
                $"Yatırılacak tutar: {amount:N2} TL  ({shares} hisse)\n" +
                $"Zarar eşiği fiyatı: {stopLoss:N2} TL    Hedef fiyat: {takeProfit:N2} TL    " +
                $"Risk/getiri oranı: 1 : {profile.RiskRewardRatio:0.##}";
            grid.DataSource = results.ToList();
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