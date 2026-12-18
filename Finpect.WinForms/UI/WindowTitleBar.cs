using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Finpect.WinForms.UI
{
    // Yalnızca Windows'un çizdiği başlık çubuğunu temaya uyarlar.
    internal static class WindowTitleBar
    {
        private const uint UseImmersiveDarkMode = 20;
        private const uint CaptionColor = 35;
        private const uint TextColor = 36;
        private const uint AttributeSize = sizeof(int);

        [DllImport("dwmapi.dll", ExactSpelling = true)]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd, uint attribute, ref int value, uint size);

        public static void Apply(IntPtr handle)
        {
            // Desteklenmeyen sistemlerde veya yüksek karşıtlık modunda
            // Windows'un standart başlık çubuğu korunur.
            if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763) ||
                SystemInformation.HighContrast)
                return;

            int dark = 1;
            DwmSetWindowAttribute(handle, UseImmersiveDarkMode, ref dark, AttributeSize);

            // Windows 11'de sistem teması açık olsa bile Finpect'in renklerini kullan.
            if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
                return;

            int background = ColorTranslator.ToWin32(Ui.Background);
            if (DwmSetWindowAttribute(handle, CaptionColor, ref background, AttributeSize) == 0)
            {
                int text = ColorTranslator.ToWin32(Ui.Text);
                DwmSetWindowAttribute(handle, TextColor, ref text, AttributeSize);
            }
        }
    }
}
