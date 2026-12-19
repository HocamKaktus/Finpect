using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Finpect.WinForms.UI;

namespace Finpect.WinForms.Charts
{
    // Harici grafik paketi gerektirmeyen sütun grafiği.
    // Negatif değerleri sıfır çizgisinin altına çizer (kâr/zarar için uygundur).
    internal sealed class BarChart : Control
    {
        private string[] labels = Array.Empty<string>();
        private double[] values = Array.Empty<double>();

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color BarColor { get; set; } = Ui.Gold;

        // true ise pozitif sütunlar yeşil, negatifler kırmızı çizilir.
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ColorBySign { get; set; }

        // Verilirse (örneğin puanlar için 100) eksenin üst sınırı en az bu değer olur.
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double? FixedMax { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string ValueFormat { get; set; } = "0.#";

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string EmptyText { get; set; } = "Veri yok";

        public BarChart()
        {
            DoubleBuffered = true;
            BackColor = Ui.Background;
            ForeColor = Ui.Muted;
            Font = new Font("Segoe UI", 9);
        }

        public void SetData(string[]? categoryLabels, double[]? source)
        {
            int count = Math.Min(categoryLabels?.Length ?? 0, source?.Length ?? 0);
            labels = categoryLabels?.Take(count).ToArray() ?? Array.Empty<string>();
            values = source?.Take(count).ToArray() ?? Array.Empty<double>();
            Invalidate();
        }

        public void Clear() => SetData(Array.Empty<string>(), Array.Empty<double>());

        // Paint olayında her değeri ekrandaki bir dikdörtgene çevirip çizeriz.
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (values.Length == 0)
            {
                using var emptyBrush = new SolidBrush(Ui.Muted);
                using var middle = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                g.DrawString(EmptyText, Font, emptyBrush, ClientRectangle, middle);
                return;
            }

            float left = 8;
            float right = Width - 8;
            float top = 24;
            float bottom = Height - 40;
            if (right <= left + 20 || bottom <= top + 20) return;

            double min = Math.Min(0, values.Min());
            double max = Math.Max(0, values.Max());
            if (FixedMax.HasValue) max = Math.Max(max, FixedMax.Value);
            if (max - min < 1e-9) max = min + 1;

            float Y(double v) => top + (float)((max - v) / (max - min) * (bottom - top));
            float zeroY = Y(0);

            using (var basePen = new Pen(Ui.Divider, 1))
                g.DrawLine(basePen, left, zeroY, right, zeroY);

            float slot = (right - left) / values.Length;
            float barWidth = Math.Min(slot * 0.55f, 56f);

            using var centered = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Near,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            };
            using var textBrush = new SolidBrush(Ui.Text);
            using var mutedBrush = new SolidBrush(Ui.Muted);

            for (int i = 0; i < values.Length; i++)
            {
                float centerX = left + slot * (i + 0.5f);
                float valueY = Y(values[i]);
                float barTop = Math.Min(zeroY, valueY);
                float barHeight = Math.Max(2f, Math.Abs(valueY - zeroY));
                var bar = new RectangleF(centerX - barWidth / 2, barTop, barWidth, barHeight);

                Color color = ColorBySign
                    ? (values[i] > 0 ? Ui.Green : values[i] < 0 ? Ui.Red : Ui.Muted)
                    : BarColor;
                using (var brush = new SolidBrush(color))
                    g.FillRectangle(brush, bar);

                // Değer: pozitif sütunun üstünde, negatif sütunun altında.
                string valueText = values[i].ToString(ValueFormat, CultureInfo.CurrentCulture);
                float valueLabelY = values[i] >= 0 ? barTop - 18 : barTop + barHeight + 2;
                g.DrawString(valueText, Font, textBrush,
                    new RectangleF(centerX - slot / 2, valueLabelY, slot, 18), centered);

                g.DrawString(labels[i], Font, mutedBrush,
                    new RectangleF(centerX - slot / 2, Height - 22, slot, 20), centered);
            }
        }
    }
}