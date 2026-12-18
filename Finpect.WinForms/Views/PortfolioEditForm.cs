using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Finpect.Core.Portfolio;
using Finpect.WinForms.UI;

namespace Finpect.WinForms.Views;

internal sealed class PortfolioEditForm : Form
{
    private readonly TextBox name = new();
    private readonly ComboBox category = new();
    private readonly NumericUpDown amount = Number(0.0001m);
    private readonly NumericUpDown buyPrice = Number(0.0001m);
    private readonly NumericUpDown currentPrice = Number(0m);
    public PortfolioPosition? Position { get; private set; }

    public PortfolioEditForm(PortfolioPosition? position)
    {
        Text = position == null ? "FINPECT | Varlık ekle" : "FINPECT | Varlığı düzenle";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ClientSize = new Size(500, 360);
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Ui.Background;
        ForeColor = Ui.Text;
        Font = new Font("Segoe UI", 10);

        var layout = Ui.Table(2, 7);
        layout.Padding = new Padding(22, 12, 22, 12);
        Ui.Cols(layout, 43, 57);
        Ui.Rows(layout, 40, 46, 46, 46, 46, 46, 46);
        Controls.Add(layout);

        var heading = Ui.Title(position == null ? "Portföye varlık ekle" : "Portföyü düzenle", 16);
        layout.Controls.Add(heading, 0, 0);
        layout.SetColumnSpan(heading, 2);

        name.MaxLength = 80;
        name.BackColor = Color.FromArgb(30, 36, 37);
        name.ForeColor = Ui.Text;
        name.BorderStyle = BorderStyle.FixedSingle;
        Ui.StyleCombo(category);
        category.Items.AddRange(PortfolioPosition.Categories.Cast<object>().ToArray());
        category.SelectedIndex = 0;
        name.Text = position?.Name ?? "";
        category.SelectedItem = position?.Category ?? "Hisse";
        amount.Value = position?.Amount ?? 1m;
        buyPrice.Value = position?.BuyPrice ?? 1m;
        currentPrice.Value = position?.CurrentPrice ?? 1m;

        AddRow(layout, 1, "Varlık / sembol", name);
        AddRow(layout, 2, "Tür", category);
        AddRow(layout, 3, "Adet / miktar", amount);
        AddRow(layout, 4, "Alış fiyatı (USD)", buyPrice);
        AddRow(layout, 5, "Güncel fiyat (USD)", currentPrice);

        var cancel = Ui.Button("Vazgeç");
        cancel.DialogResult = DialogResult.Cancel;
        var save = Ui.Button("Kaydet", true);
        save.Click += (_, _) =>
        {
            var updated = new PortfolioPosition(name.Text.Trim(), category.Text,
                amount.Value, buyPrice.Value, currentPrice.Value);
            if (!updated.IsValid())
            {
                MessageBox.Show(this, "Varlık adı, türü, pozitif miktar ve alış fiyatı gerekli.", "Finpect",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Position = updated;
            DialogResult = DialogResult.OK;
            Close();
        };
        layout.Controls.Add(cancel, 0, 6);
        layout.Controls.Add(save, 1, 6);
        AcceptButton = save;
        CancelButton = cancel;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowTitleBar.Apply(Handle);
    }

    private static NumericUpDown Number(decimal minimum) => new()
    {
        DecimalPlaces = 4,
        Minimum = minimum,
        Maximum = PortfolioPosition.MaximumInput,
        Increment = 0.1m,
        ThousandsSeparator = true,
        BackColor = Color.FromArgb(30, 36, 37),
        ForeColor = Ui.Text,
        BorderStyle = BorderStyle.FixedSingle
    };

    private static void AddRow(TableLayoutPanel layout, int row, string caption, Control control)
    {
        layout.Controls.Add(Ui.Label(caption, 10, color: Ui.Muted), 0, row);
        control.Dock = DockStyle.Fill;
        control.Margin = new Padding(0, 8, 0, 8);
        layout.Controls.Add(control, 1, row);
    }
}
