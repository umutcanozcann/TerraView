using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MapsApp
{
    static class Program
    {
        // Yüksek-DPI farkındalığı: süreç DPI-aware olmazsa Windows tüm pencereyi
        // (gömülü WebView2 haritası dahil) bitmap olarak büyütür ve her şey bulanık görünür.
        static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);

        [DllImport("user32.dll")]
        static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("shcore.dll")]
        static extern int SetProcessDpiAwareness(int value); // 2 = Process_Per_Monitor_DPI_Aware

        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        static void EnableHiDpi()
        {
            // En yeniden en eskiye: Win10 1607+ -> Win8.1+ -> Vista+
            try { if (SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2)) return; }
            catch { }
            try { if (SetProcessDpiAwareness(2) == 0) return; }
            catch { }
            try { SetProcessDPIAware(); }
            catch { }
        }

        [STAThread]
        static void Main()
        {
            // Pencere oluşturulmadan ÖNCE çağrılmalı
            EnableHiDpi();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Loc.Load(); // Kayıtlı dili UI oluşturulmadan önce yükle
            Application.Run(new MainForm());
        }
    }
}
