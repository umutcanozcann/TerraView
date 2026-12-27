using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: AssemblyTitle("TerraView")]
[assembly: AssemblyProduct("TerraView")]
[assembly: AssemblyCompany("HopeTech")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Umut Can ÖZCAN (HopeTech). All rights reserved.")]
[assembly: AssemblyVersion("1.3.1.0")]
[assembly: AssemblyFileVersion("1.3.1.0")]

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

        // Harita sunucularının kullanım kuralları, isteği yapan uygulamanın User-Agent'ta açıkça
        // tanıtılmasını ister.
        internal static void IdentifyApp(Microsoft.Web.WebView2.Core.CoreWebView2 core)
        {
            core.Settings.UserAgent += " TerraView/" +
                Assembly.GetExecutingAssembly().GetName().Version.ToString(3) + " (+https://hopetech.tr)";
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
