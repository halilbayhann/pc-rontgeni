// Giriş noktası
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

[assembly: AssemblyTitle("PC Röntgeni")]
[assembly: AssemblyProduct("PC Röntgeni")]
[assembly: AssemblyDescription("Bilgisayarın parçaları, sağlığı ve geçmişi")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace PCRontgeni
{
    static class Program
    {
        public static readonly string Exe = Assembly.GetExecutingAssembly().Location; static Mutex kilit; static AnaPencere pencere; static EventWaitHandle acIsareti; static string ilkBolum; static int hataSayisi; public static volatile bool PencereGorunur;

        [STAThread]
        static int Main(string[] a)
        {
            AppDomain.CurrentDomain.AssemblyResolve += Srum.KitaplikBul; AppDomain.CurrentDomain.UnhandledException += (s, e) => HataYaz(e.ExceptionObject as Exception); Thread.CurrentThread.CurrentCulture = Y.TR; Thread.CurrentThread.CurrentUICulture = Y.TR; return Calistir(a);
        }
        static string Arg(string[] a, string ad) { int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        static int Calistir(string[] a)
        {
            string r = Arg(a, "--rapor"); if (r != null) { bool g = a.Contains("--gizle"), ge = a.Contains("--gecmis"); File.WriteAllText(r, r.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) ? Rapor.Metin(g, ge, s => { }) : Rapor.Html(g, ge, s => { }), new UTF8Encoding(true)); if (Y.Hatalar.Count > 0) File.AppendAllLines(Path.Combine(Y.VeriKlasoru, "hata.txt"), Y.Hatalar.ToArray()); return Y.Hatalar.Count; }
            bool arka = a.Contains("--arkaplan"), test = false;
#if TEST
            test = Arg(a, "--ekran") != null;
#endif
            if (arka && !ArkaPlan.Gerek) return 0; if (!test && !KilitAl(a.Contains("--yukseltildi"))) { if (!arka) OtekiniGoster(); return 0; } ilkBolum = Arg(a, "--bolum");
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; app.DispatcherUnhandledException += (s, e) => { HataYaz(e.Exception); e.Handled = true; if (!test && hataSayisi++ < 2) MessageBox.Show("Beklenmeyen bir hata oldu, program çalışmaya devam ediyor.\n\n" + e.Exception.Message, "PC Röntgeni", MessageBoxButton.OK, MessageBoxImage.Warning); };
            Arayuz.StilYukle(); string t = Ayar.Al("tema"); Arayuz.Tema(t == "" ? Arayuz.SistemKoyu() : t == "koyu");
#if TEST
            if (test) { Deneme.Ekranlar(a, Arg(a, "--ekran")); return app.Run(); }
#endif
            app.Exit += (s, e) => { Kayitci.Durdur(); Nobetci.Kapat(); }; app.SessionEnding += (s, e) => { if (pencere != null) pencere.GercektenKapat = true; Kayitci.Durdur(); Nobetci.Kapat(); }; Nobetci.Baslat(); ArkaPlan.YoluDuzelt(); Kayitci.Baslat(); if (!arka) PencereAc(); IsaretBekle(app.Dispatcher); return app.Run();
        }
        public static void PencereAc()
        {
            if (pencere == null) { pencere = new AnaPencere(); Application.Current.MainWindow = pencere; if (ilkBolum != null && Bolumler.L.Any(b => b.Kod == ilkBolum)) pencere.Loaded += (s, e) => pencere.Ui(() => pencere.Ac(ilkBolum)); } PencereGorunur = true; pencere.Show(); pencere.YenidenGoster(); if (pencere.WindowState == WindowState.Minimized) pencere.WindowState = WindowState.Normal; pencere.Activate();
        }
        public static void Kapat() { if (pencere != null) { pencere.GercektenKapat = true; pencere.Close(); } else Application.Current.Shutdown(); }
        public static void Olay(List<string[]> l) { if (pencere != null) pencere.AygitDegisti(); }

        // ------------------------------------------------------------ tek kopya
        static bool KilitAl(bool bekle) { try { kilit = new Mutex(false, @"Local\PC_Rontgeni_tek"); try { return kilit.WaitOne(bekle ? 8000 : 0); } catch (AbandonedMutexException) { return true; } } catch (UnauthorizedAccessException) { kilit = null; return false; } }
        public static void KilidiBirak() { try { if (kilit != null) { kilit.ReleaseMutex(); kilit.Close(); kilit = null; } } catch { } }
        static void IsaretBekle(Dispatcher d) { try { acIsareti = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\PC_Rontgeni_ac"); } catch { return; } new Thread(() => { while (acIsareti.WaitOne()) d.BeginInvoke(new Action(PencereAc)); }) { IsBackground = true }.Start(); }
        static void OtekiniGoster() { try { using (var e = EventWaitHandle.OpenExisting(@"Local\PC_Rontgeni_ac")) e.Set(); } catch { MessageBox.Show("PC Röntgeni zaten açık. Görev çubuğundan ya da saatin yanındaki simgeden ulaşabilirsiniz.", "PC Röntgeni", MessageBoxButton.OK, MessageBoxImage.Information); } }
        static void HataYaz(Exception e) { try { File.AppendAllText(Path.Combine(Y.VeriKlasoru, "hata.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + Y.Surum + "\r\n" + e + "\r\n\r\n", Encoding.UTF8); } catch { } }
    }
}
