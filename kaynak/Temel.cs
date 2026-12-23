// PC Röntgeni - ortak model ve yardımcılar. C# 5 (Windows ile gelen csc) ile derlenir.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;

namespace PCRontgeni
{
    enum Durum { Yok, Iyi, Bilgi, Uyari, Kotu }

    class Satir { public string Ad, Deger; public Durum D; public bool Gizli; }

    class Kart
    {
        public string Baslik, Alt, OranYazi;
        public double Oran = -1;
        public Durum D;
        public List<Satir> S = new List<Satir>();
        public List<string[]> Dugmeler = new List<string[]>();      // ad, eylem
        public Kart Dugme(string ad, string eylem) { Dugmeler.Add(new[] { ad, eylem }); return this; }
        public Kart(string baslik, string alt = null) { Baslik = baslik; Alt = alt; }
        public Kart Ekle(string ad, object deger, Durum d = Durum.Yok, bool gizli = false)
        {
            string s = Y.Yazi(deger);
            if (!string.IsNullOrWhiteSpace(s)) S.Add(new Satir { Ad = ad, Deger = s.Trim(), D = d, Gizli = gizli });
            return this;
        }
        public Kart Olcu(double oran, string yazi, Durum d = Durum.Bilgi) { Oran = Math.Max(0, Math.Min(1, oran)); OranYazi = yazi; D = d; return this; }
    }

    class Hucre
    {
        public string M { get; set; }
        public IComparable S;
        public Durum D;
        public bool G;
        public string GM;      // gizli raporda tümüyle silmek yerine gösterilecek hâli (örn. seri numarası çıkarılmış)
        public override string ToString() { return M ?? ""; }
        public static Hucre Tarih(DateTime? t) { return new Hucre { M = t.HasValue ? Y.Tarih(t.Value) : "", S = t.HasValue ? t.Value.Ticks : 0L }; }
        public static Hucre Gun(DateTime? t) { return new Hucre { M = t.HasValue ? t.Value.ToString("dd.MM.yyyy") : "", S = t.HasValue ? t.Value.Ticks : 0L }; }
        public static Hucre Boyut(double b) { return new Hucre { M = b > 0 ? Y.Boyut(b) : "", S = b }; }
        public static Hucre Sure(TimeSpan? s) { return new Hucre { M = s.HasValue ? Y.Sure(s.Value) : "", S = s.HasValue ? s.Value.TotalSeconds : 0.0 }; }
        public static Hucre Sayi(double v, string bicim = "N0") { return new Hucre { M = v.ToString(bicim, Y.TR), S = v }; }
        public static Hucre Dr(string m, Durum d) { return new Hucre { M = m, D = d }; }
        public static Hucre Gizli(string m) { return new Hucre { M = m, G = true }; }
    }

    class Tablo
    {
        public string Baslik, Aciklama, Bos = "Kayıt yok.";
        public string[] Kolon;
        public double[] En;
        public List<Hucre[]> Satirlar = new List<Hucre[]>();
        public Tablo(string baslik, params string[] kolon) { Baslik = baslik; Kolon = kolon; }
        public Tablo Genislik(params double[] en) { En = en; return this; }
        public Tablo Ekle(params object[] h)
        {
            var r = new Hucre[Kolon.Length];
            for (int i = 0; i < r.Length; i++)
            {
                object o = i < h.Length ? h[i] : null;
                var hc = o as Hucre;
                if (hc == null)
                {
                    if (o is DateTime) hc = Hucre.Tarih((DateTime)o);
                    else if (o is int || o is long || o is uint || o is double) hc = Hucre.Sayi(Convert.ToDouble(o), o is double ? "N1" : "N0");
                    else hc = new Hucre { M = Y.Yazi(o) };
                }
                r[i] = hc;
            }
            Satirlar.Add(r);
            return this;
        }
    }

    class Not { public string Metin, Dugme, Eylem; public Durum D = Durum.Bilgi; }

    class Aralik { public DateTime Bas, Son; public Durum D; public string Ipucu; }

    class Grafik
    {
        public string Baslik, Aciklama, Birim = "", Tur = "cubuk";   // cubuk, serit, cizgi
        public List<string> Etiket = new List<string>();
        public List<string> Ipucu = new List<string>();
        public List<double> Deger = new List<double>();
        public List<Aralik> Araliklar = new List<Aralik>();
        public int Gun = 30;
        public double EnAzUst = 0;
    }

    class Bolum
    {
        public string Kod, Ad, Grup, Aciklama;
        public bool Agir;                 // yalnız açılınca okunur
        public bool Ozel;                 // arayüzde özel sayfası var (özet, canlı, testler...)
        public Func<List<object>> Oku;
        public volatile List<object> Icerik;
        public string Hata;
        public long Ms;
        readonly object kilit = new object();
        public List<object> Getir(bool yenile = false)
        {
            if (Oku == null) return new List<object>();
            lock (kilit)
            {
                if (Icerik != null && !yenile) return Icerik;
                var sw = Stopwatch.StartNew();
                List<object> l;
                try { l = Oku(); Hata = null; }
                catch (Exception e)
                {
                    Hata = e.Message; Y.Gunluk("bölüm " + Kod, e);
                    l = new List<object> { new Not { Metin = "Bu bölüm okunamadı: " + e.Message, D = Durum.Uyari } };
                }
                Ms = sw.ElapsedMilliseconds;
                Icerik = l;
                return l;
            }
        }
    }

    class W
    {
        public Dictionary<string, object> D = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        public object O(string k) { object v; return D.TryGetValue(k, out v) ? v : null; }
        public string S(string k)
        {
            object v = O(k); if (v == null) return "";
            var a = v as Array;
            if (a != null) return string.Join(", ", a.Cast<object>().Select(x => Convert.ToString(x, Y.TR)).ToArray());
            return Convert.ToString(v, Y.TR).Trim();
        }
        public double N(string k)
        {
            object v = O(k); if (v == null) return 0;
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); } catch { return 0; }
        }
        public bool B(string k) { object v = O(k); return v is bool && (bool)v; }
        public DateTime? T(string k)
        {
            string s = O(k) as string; if (string.IsNullOrEmpty(s)) return null;
            try { return ManagementDateTimeConverter.ToDateTime(s); } catch { return null; }
        }
    }

    static class Y
    {
        public static readonly CultureInfo TR = YapTR();
        static CultureInfo YapTR() { try { return new CultureInfo("tr-TR"); } catch { return CultureInfo.InvariantCulture; } }
        public const string Surum = "1.2.1";      // Program.cs'teki AssemblyVersion ile birlikte değişir
        public static readonly bool Yonetici = YoneticiMi();
        static bool YoneticiMi()
        {
            try { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); } catch { return false; }
        }
        public static string VeriKlasoru
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PC Rontgeni");
#if TEST
                var ar = Environment.GetCommandLineArgs(); int vi = Array.IndexOf(ar, "--veri"); d = vi > 0 ? ar[vi + 1] : Environment.GetEnvironmentVariable("PCR_VERI") ?? Path.Combine(Path.GetTempPath(), "PC Rontgeni Deneme");
#endif
                try { Directory.CreateDirectory(d); } catch { }
                return d;
            }
        }
        static readonly object gk = new object();
        public static readonly List<string> Hatalar = new List<string>();
        public static void Gunluk(string nerede, Exception e)
        {
            string s = DateTime.Now.ToString("HH:mm:ss ") + nerede + ": " + e.GetType().Name + " " + e.Message;
            lock (gk) { if (Hatalar.Count < 400) Hatalar.Add(s); }
        }
        public static bool HataVar(Func<string, bool> f) { lock (gk) return Hatalar.Any(f); }
        public static string[] HataListesi() { lock (gk) return Hatalar.ToArray(); }

        // Aramada "intel" ile "Intel", "bios" ile "BIOS" eşleşsin: Türkçe kural i'yi yalnız İ ile eşler
        public static bool Icerir(string s, string q) { return s != null && q != null && (TR.CompareInfo.IndexOf(s, q, CompareOptions.IgnoreCase) >= 0 || CultureInfo.InvariantCulture.CompareInfo.IndexOf(s, q, CompareOptions.IgnoreCase) >= 0); }
        // Önce yan dosyaya yazıp diske indirir, sonra yerine koyar: elektrik kesilse de eski ya da yeni hali kalır
        public static void GuvenliYaz(string f, IEnumerable<string> satirlar)
        {
            string g = f + ".yeni"; var b = new UTF8Encoding(false).GetBytes(string.Join("\r\n", satirlar.ToArray()) + "\r\n");
            using (var s = new FileStream(g, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough)) { s.Write(b, 0, b.Length); s.Flush(true); }
            if (File.Exists(f)) File.Replace(g, f, null); else File.Move(g, f);
        }
        // Büyüyen günlük dosyalarının son kısmını tutar
        public static void Kirp(string f, long enCok)
        {
            try { var i = new FileInfo(f); if (!i.Exists || i.Length <= enCok) return; var l = File.ReadAllLines(f, Encoding.UTF8); var k = new List<string>(); long t = 0; for (int j = l.Length - 1; j >= 0 && t < enCok / 2; j--) { k.Add(l[j]); t += Encoding.UTF8.GetByteCount(l[j]) + 2; } k.Reverse(); GuvenliYaz(f, k); } catch (Exception e) { Gunluk("kırp " + Path.GetFileName(f), e); }
        }
        public static bool Win10 { get { return Yapi >= 10240; } }
        // ms-settings: bağlantıları Windows 10'dan önce yok; orada Denetim Masası karşılığı açılır
        public static void AyarAc(string ms, string eski) { if (Win10 || string.IsNullOrEmpty(eski)) Ac(ms); else { var p = eski.Split('|'); Ac(p[0], p.Length > 1 ? p[1] : ""); } }

        public static string Yazi(object o)
        {
            if (o == null) return "";
            if (o is DateTime) return Tarih((DateTime)o);
            if (o is TimeSpan) return Sure((TimeSpan)o);
            if (o is bool) return (bool)o ? "Evet" : "Hayır";
            return Convert.ToString(o, TR);
        }
        public static string Tarih(DateTime t) { return t.ToString("dd.MM.yyyy HH:mm"); }
        static string Olcekle(double b, double taban)
        {
            string[] u = { "B", "KB", "MB", "GB", "TB", "PB" };
            int i = 0; while (b >= taban && i < u.Length - 1) { b /= taban; i++; }
            return b.ToString(i == 0 || b >= 100 ? "0" : (b >= 10 ? "0.#" : "0.##"), TR) + " " + u[i];
        }
        public static string Boyut(double b) { return Olcekle(b, 1024); }
        public static string SatisBoyut(double b) { return Olcekle(b, 1000); }      // disk kutusunda yazan boyut
        public static string Sure(TimeSpan s)
        {
            if (s.TotalSeconds < 0) return "";
            if (s.TotalSeconds < 60) return ((int)s.TotalSeconds) + " sn";
            if (s.TotalMinutes < 60) return ((int)s.TotalMinutes) + " dk";
            if (s.TotalHours < 24) return (int)s.TotalHours + " sa" + (s.Minutes > 0 ? " " + s.Minutes + " dk" : "");
            return (int)s.TotalDays + " gün" + (s.Hours > 0 ? " " + s.Hours + " sa" : "");
        }
        public static string SaatDk(double sn) { return sn < 60 ? (int)sn + " sn" : sn < 3600 ? (int)(sn / 60) + " dk" : (int)(sn / 3600) + " sa" + ((int)(sn / 60) % 60 > 0 ? " " + (int)(sn / 60) % 60 + " dk" : ""); }
        public static string Once(DateTime t)
        {
            var s = DateTime.Now - t;
            if (s.TotalSeconds < 0) return Tarih(t);
            if (s.TotalMinutes < 1) return "az önce";
            if (s.TotalHours < 1) return (int)s.TotalMinutes + " dk önce";
            if (s.TotalHours < 24) return (int)s.TotalHours + " saat önce";
            if (s.TotalDays < 60) return (int)s.TotalDays + " gün önce";
            if (s.TotalDays < 730) return (int)(s.TotalDays / 30.4) + " ay önce";
            return (int)(s.TotalDays / 365.25) + " yıl önce";
        }
        public static DateTime? Ft(long ft) { try { if (ft <= 0) return null; return DateTime.FromFileTimeUtc(ft).ToLocalTime(); } catch { return null; } }
        public static string Temiz(string s) { return s == null ? "" : new string(s.Where(c => c >= ' ' && c != '\u200e' && c != '\u200f').ToArray()).Trim(); }

        // --- WMI
        public static List<W> Wmi(string ad, string sorgu, int saniye = 25)
        {
            var l = new List<W>();
            try
            {
                var sc = new ManagementScope(@"\\.\" + ad, new ConnectionOptions { Timeout = TimeSpan.FromSeconds(saniye) });
                var op = new System.Management.EnumerationOptions { Timeout = TimeSpan.FromSeconds(saniye), ReturnImmediately = true, Rewindable = false };
                using (var ar = new ManagementObjectSearcher(sc, new ObjectQuery(sorgu), op))
                using (var son = ar.Get())
                    foreach (ManagementBaseObject o in son)
                    {
                        var w = new W();
                        foreach (PropertyData p in o.Properties) w.D[p.Name] = p.Value;
                        l.Add(w); o.Dispose();
                    }
            }
            catch (Exception e) { Gunluk("WMI " + sorgu, e); }
            return l;
        }
        public static List<W> Wmi(string sorgu) { return Wmi(@"root\cimv2", sorgu); }

        // --- Kayıt defteri (64 bit görünüm)
        public static RegistryKey Kok(RegistryHive h)
        {
            return RegistryKey.OpenBaseKey(h, Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default);
        }
        public static object Reg(string yol, string ad, bool kullanici = false)
        {
            try { using (var k = Kok(kullanici ? RegistryHive.CurrentUser : RegistryHive.LocalMachine)) using (var a = k.OpenSubKey(yol)) return a == null ? null : a.GetValue(ad); }
            catch (Exception e) { Gunluk("kayıt " + yol, e); return null; }
        }
        public static string RegS(string yol, string ad, bool kullanici = false) { return Temiz(Convert.ToString(Reg(yol, ad, kullanici), CultureInfo.InvariantCulture)); }
        public static long RegL(string yol, string ad, long yoksa = 0, bool kullanici = false)
        {
            object o = Reg(yol, ad, kullanici); if (o == null) return yoksa;
            try { return Convert.ToInt64(o, CultureInfo.InvariantCulture); } catch { return yoksa; }
        }
        public static string[] RegAlt(string yol, bool kullanici = false)
        {
            try { using (var k = Kok(kullanici ? RegistryHive.CurrentUser : RegistryHive.LocalMachine)) using (var a = k.OpenSubKey(yol)) return a == null ? new string[0] : a.GetSubKeyNames(); }
            catch (Exception e) { Gunluk("kayıt " + yol, e); return new string[0]; }
        }

        // --- Komut
        public static string Komut(string exe, string arg, int ms = 60000)
        {
            var b = new ProcessStartInfo(exe, arg) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            using (var p = Process.Start(b))
            {
                var sb = new StringBuilder();
                p.OutputDataReceived += (s, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
                p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
                p.BeginOutputReadLine(); p.BeginErrorReadLine();
                if (!p.WaitForExit(ms)) { try { p.Kill(); } catch { } throw new TimeoutException(exe + " yanıt vermedi"); }
                p.WaitForExit();
                lock (sb) return sb.ToString();
            }
        }
        public static string System32(string ad)
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), Environment.Is64BitOperatingSystem && !Environment.Is64BitProcess ? "Sysnative" : "System32", ad);
        }
        public static void Ac(string dosya, string arg = "") { Process.Start(new ProcessStartInfo(dosya, arg) { UseShellExecute = true }); }
        public static int Yapi { get { int b; int.TryParse(RegS(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuild"), out b); return b; } }
    }

    static class Win32
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr CreateFile(string ad, uint erisim, uint paylasim, IntPtr guv, uint acma, uint bayrak, IntPtr sablon);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool DeviceIoControl(IntPtr h, uint kod, byte[] gir, int girN, byte[] cik, int cikN, out int donen, IntPtr ov);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")] public static extern bool GetSystemTimes(out long bos, out long cekirdek, out long kul);
        [DllImport("kernel32.dll")] public static extern ulong GetTickCount64();
        [DllImport("kernel32.dll")] public static extern bool GetFirmwareType(out int tur);
        [DllImport("ntdll.dll")] public static extern int NtQuerySystemInformation(int sinif, IntPtr buf, int n, out int gereken);
        [DllImport("kernel32.dll")] public static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX m);
        [DllImport("kernel32.dll")] public static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS s);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern bool ReadFile(IntPtr h, IntPtr b, int n, out int r, IntPtr ov);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern bool WriteFile(IntPtr h, IntPtr b, int n, out int r, IntPtr ov);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern bool SetFilePointerEx(IntPtr h, long uz, IntPtr yeni, int yontem);
        [DllImport("kernel32.dll")] public static extern IntPtr VirtualAlloc(IntPtr a, IntPtr n, uint t, uint p);
        [DllImport("kernel32.dll")] public static extern bool VirtualFree(IntPtr a, IntPtr n, uint t);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool EnumDisplayDevices(string ad, uint no, ref DISPLAY_DEVICE d, uint b);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool EnumDisplaySettings(string ad, int mod, ref DEVMODE d);
        [DllImport("tbs.dll")] public static extern uint Tbsi_GetDeviceInfo(uint n, byte[] b);

        public static readonly IntPtr GECERSIZ = new IntPtr(-1);
        public static IntPtr AcAygit(string yol, uint erisim) { return CreateFile(yol, erisim, 3, IntPtr.Zero, 3, 0, IntPtr.Zero); }
        public static byte[] Io(IntPtr h, uint kod, byte[] gir, int cikN, out int donen)
        {
            var cik = new byte[cikN];
            if (!DeviceIoControl(h, kod, gir, gir == null ? 0 : gir.Length, cik, cikN, out donen, IntPtr.Zero)) { donen = -1; return null; }
            return cik;
        }

        [StructLayout(LayoutKind.Sequential)]
        public class MEMORYSTATUSEX
        {
            public uint Boy = 64, Yuk; public ulong TopFiz, BosFiz, TopSayfa, BosSayfa, TopSanal, BosSanal, Ek;
        }
        [StructLayout(LayoutKind.Sequential)]
        public struct SYSTEM_POWER_STATUS { public byte AC, Bayrak, Yuzde, Sistem; public int Kalan, Tam; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct DISPLAY_DEVICE
        {
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra; public int dmFields;
            public int dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
            public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels; public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
            public int a, b, c, d, e, f, g, h;
        }
    }
}
