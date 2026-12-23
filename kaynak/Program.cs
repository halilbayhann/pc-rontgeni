// Giriş noktası
using System;
using System.Collections.Generic;
using System.Diagnostics;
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
[assembly: AssemblyVersion("1.2.1.0")]
[assembly: AssemblyFileVersion("1.2.1.0")]

namespace PCRontgeni
{
    static class Program
    {
        public static readonly string Exe = Assembly.GetExecutingAssembly().Location; static Mutex kilit; static AnaPencere pencere; static EventWaitHandle acIsareti; static string ilkBolum; static int hataSayisi; public static volatile bool PencereGorunur; static volatile bool oturumBitiyor;
        // Yönetici iznini başka bir hesap verdiyse bu pencere o hesabın verisini görür
        public static bool BaskaHesap;

        [STAThread]
        static int Main(string[] a)
        {
            AppDomain.CurrentDomain.AssemblyResolve += Srum.KitaplikBul; AppDomain.CurrentDomain.UnhandledException += (s, e) => HataYaz(e.ExceptionObject as Exception); Thread.CurrentThread.CurrentCulture = Y.TR; Thread.CurrentThread.CurrentUICulture = Y.TR; return Calistir(a);
        }
        static string Arg(string[] a, string ad) { int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        static int Calistir(string[] a)
        {
            string r = Arg(a, "--rapor"); if (r != null) { bool g = a.Contains("--gizle"), ge = a.Contains("--gecmis"); File.WriteAllText(r, a.Contains("--servis") ? Rapor.Servis(g, false, s => { }) : r.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) ? Rapor.Metin(g, ge, s => { }) : Rapor.Html(g, ge, s => { }), new UTF8Encoding(true)); if (Y.Hatalar.Count > 0) File.AppendAllLines(Path.Combine(Y.VeriKlasoru, "hata.txt"), Y.Hatalar.ToArray()); return Y.Hatalar.Count; }
            bool arka = a.Contains("--arkaplan"), test = false;
#if TEST
            test = Arg(a, "--ekran") != null;
#endif
            if (arka && !ArkaPlan.Gerek) return 0; if (!test && !KilitAl(a.Contains("--yukseltildi"))) { if (!arka) OtekiniGoster(); return 0; } ilkBolum = Arg(a, "--bolum");
            string ks = Arg(a, "--kullanici"); if (ks != null) try { BaskaHesap = !ks.Equals(System.Security.Principal.WindowsIdentity.GetCurrent().User.Value, StringComparison.OrdinalIgnoreCase); } catch { }
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; app.DispatcherUnhandledException += (s, e) => { HataYaz(e.Exception); e.Handled = true; if (!test && hataSayisi++ < 2) MessageBox.Show("Beklenmeyen bir hata oldu, program çalışmaya devam ediyor.\n\n" + e.Exception.Message, "PC Röntgeni", MessageBoxButton.OK, MessageBoxImage.Warning); };
            Arayuz.StilYukle(); Arayuz.TemaBaslat(); Arayuz.OlcekBaslat();
#if TEST
            if (test) { Deneme.Ekranlar(a, Arg(a, "--ekran")); return app.Run(); }
#endif
            // Windows kapanırken WPF programı hemen kapatır; kayıt Exit'te durur. Kapatma iptal edilirse aşağıda yeniden başlarız.
            app.Exit += (s, e) => { Kayitci.Durdur(); Nobetci.Kapat(); }; app.SessionEnding += (s, e) => { oturumBitiyor = true; if (pencere != null) pencere.GercektenKapat = true; };
            Nobetci.Baslat(); if (!BaskaHesap) { ArkaPlan.YoluDuzelt(); Kayitci.Baslat(); } new Thread(AcilisTemizligi) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start();
            if (BaskaHesap) MessageBox.Show("Yönetici iznini başka bir hesap (" + Environment.UserName + ") verdi.\n\nBu pencere o hesabın bilgilerini gösterir: son açılan dosyalar, ekran süresi, kara kutu, başlangıç programları ve ayarlar. Sizin hesabınızdaki kara kutu ve ekran süresi kaydı durdu.\n\nİşiniz bitince bu pencereyi kapatıp PC Röntgeni'ni kendi hesabınızla yeniden açın; kayıtlarınız o zaman sürer.", "PC Röntgeni", MessageBoxButton.OK, MessageBoxImage.Information);
            if (!arka) PencereAc(); IsaretBekle(app.Dispatcher); int sonuc = app.Run();
            if (oturumBitiyor && ArkaPlan.Gerek && !BaskaHesap)
            {
                // Windows gerçekten kapanıyorsa bu süreç birazdan sonlandırılır; kapatma iptal edildiyse kayda devam etmek için yeniden başlarız
                KilidiBirak(); Thread.Sleep(45000); try { Process.Start(new ProcessStartInfo(Exe, "--arkaplan") { UseShellExecute = false }); } catch { }
            }
            return sonuc;
        }
        static void AcilisTemizligi()
        {
            try { Thread.Sleep(15000); Kayitci.Temizle(); Srum.ArtikSil(); Y.Kirp(Path.Combine(Y.VeriKlasoru, "hata.txt"), 512 * 1024); Y.Kirp(Nobetci.Dosya, 1024 * 1024); } catch (Exception e) { Y.Gunluk("açılış temizliği", e); }
            // Disk geçmişi: pencere hiç açılmasa da (yalnız simgede çalışırken) günde bir satır düşsün
            // Diskler yalnız gün değişince yeniden okunur (uyuyan diski boşuna uyandırmamak için)
            for (var gun = DateTime.MinValue; ; Thread.Sleep(TimeSpan.FromHours(1))) { if (gun == DateTime.Today) continue; try { if (gun != DateTime.MinValue) Veri.Disk.Yenile(); DiskGecmisi.Kaydet(); gun = DateTime.Today; } catch (Exception e) { Y.Gunluk("disk geçmişi", e); gun = DateTime.Today; } }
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
