// Arka plan kayıtları: kara kutu (kapanmadan hemen önceki durum) ve ekran süresi. Hepsi kapalı gelir, yalnız bu bilgisayarda durur.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

namespace PCRontgeni
{
    // Hangi kayıtlar açık, Windows ile başlama, ortak ayar kutusu
    static class ArkaPlan
    {
#if TEST
        public const string RUN = @"SOFTWARE\PC Rontgeni Deneme", RUNAD = "PC Rontgeni", ONAY = @"SOFTWARE\PC Rontgeni Deneme Onay";      // sınama gerçek başlangıç listesine dokunmaz
#else
        const string RUN = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", RUNAD = "PC Rontgeni", ONAY = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
#endif
        public static readonly string[] Anahtarlar = { "arkaplan", "karakutu", "sure", "agizle" };
        public static bool Acik(string k) { string v = Ayar.Al(k); return v != "" && v != "0"; }
        public static bool Gerek { get { return Anahtarlar.Any(Acik); } }
        // Görev Yöneticisi ya da Hızlandır sayfasında kapatılmışsa kayıt durur ama Windows programı açmaz
        public static bool OnayKapali { get { var b = Y.Reg(ONAY, RUNAD, true) as byte[]; return b != null && b.Length > 0 && (b[0] & 1) != 0; } }
        public static bool KayitVar { get { return Y.RegS(RUN, RUNAD, true) != ""; } }
        public static bool Baslangicta { get { return KayitVar && !OnayKapali; } }
        // Kayıt merkezi: bütün kayıtları kapatır, başlangıç kaydını ve simgeyi kaldırır
        public static void HepsiniKapat() { foreach (string a in Anahtarlar) Ayar.Koy(a, "0"); Kayitci.Durdur(); BaslangicaKoy(false); Nobetci.Kapat(); }
        public static void BaslangicaKoy(bool ac)
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RUN)) if (ac) k.SetValue(RUNAD, "\"" + Program.Exe + "\" --arkaplan"); else k.DeleteValue(RUNAD, false);
                using (var o = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(ONAY)) { if (ac) { var b = o.GetValue(RUNAD) as byte[]; if (b != null && b.Length > 0 && (b[0] & 1) != 0) o.SetValue(RUNAD, Gecmis.OnayBayt(b, true), Microsoft.Win32.RegistryValueKind.Binary); } else o.DeleteValue(RUNAD, false); }
            }
            catch (Exception e) { Arayuz.Bildir("Ayar kaydedilemedi: " + e.Message); }
        }
        // Program başka klasöre taşındıysa başlangıç kaydı boşa düşmesin
        public static void YoluDuzelt() { string s = Y.RegS(RUN, RUNAD, true); if (s != "" && Gerek && !File.Exists(Gecmis.ExeBul(s))) try { using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RUN)) k.SetValue(RUNAD, "\"" + Program.Exe + "\" --arkaplan"); } catch (Exception e) { Y.Gunluk("başlangıç yolu", e); } }
        public static void Degis(string anahtar, string deger) { Ayar.Koy(anahtar, deger); if (Gerek) { Nobetci.SimgeGoster(); Kayitci.Baslat(); } else { if (KayitVar) BaslangicaKoy(false); Nobetci.Kapat(); } }
        public static bool UsbBellekten { get { try { return new DriveInfo(Path.GetPathRoot(Program.Exe)).DriveType == DriveType.Removable; } catch { return false; } } }

        // Her özelliğin sayfasının başındaki kutu
        public static UIElement Kutu(string anahtar, string baslik, string aciklama, string onay, Func<string> deger = null)
        {
            var sp = new StackPanel(); sp.Children.Add(Arayuz.Yazi(baslik, 16, "Yazi", true)); sp.Children.Add(Arayuz.Yazi(aciklama, 13.5, "Ikincil", false, new Thickness(0, 0, 0, 12)));
            var c1 = new CheckBox { Content = onay, IsChecked = Acik(anahtar) }; var c2 = new CheckBox { Content = "Windows açılınca kendiliğinden başlasın", IsChecked = Baslangicta, Margin = new Thickness(0, 10, 0, 0), IsEnabled = Gerek }; var n = Arayuz.Yazi("Açıkken pencereyi kapatsanız da program saatin yanındaki simgede çalışmayı sürdürür.", 13, "Ikincil", false, new Thickness(28, 8, 0, 0));
            var u = Arayuz.Yazi("", 13, "Uyari", false, new Thickness(28, 6, 0, 0)); Action uyar = () => { u.Text = Gerek && KayitVar && OnayKapali ? "Windows başlangıcında kapatılmış (Görev Yöneticisi ya da Hızlandır sayfası). Kutuyu işaretlerseniz yeniden açılır." : Gerek && !KayitVar ? "Windows açılınca başlamıyor; bilgisayar yeniden başlayınca kayıt durur." : ""; u.Visibility = u.Text == "" ? Visibility.Collapsed : Visibility.Visible; }; uyar();
            c1.Click += (s, e) => { bool a = c1.IsChecked == true; string d = a ? (deger == null ? "1" : deger()) : "0"; if (a && string.IsNullOrEmpty(d)) { c1.IsChecked = false; Arayuz.Bildir("Önce bir ağa bağlanın."); return; } Degis(anahtar, d); c2.IsEnabled = Gerek; c2.IsChecked = Baslangicta; uyar(); };
            c2.Click += (s, e) => { bool a = c2.IsChecked == true; BaslangicaKoy(a); c2.IsChecked = Baslangicta; uyar(); if (a && UsbBellekten) Arayuz.Bildir("Program USB bellekten çalışıyor. Bellek takılı değilken Windows onu başlatamaz; sürekli kayıt için programı bilgisayara kopyalayıp oradan açın."); };
            if (Program.BaskaHesap) { c1.IsEnabled = c2.IsEnabled = false; n.Text = "Bu pencere yönetici izni veren başka bir hesapla açıldı. Kayıt ayarlarını kendi hesabınızla açtığınız pencereden değiştirin."; }
            sp.Children.Add(c1); sp.Children.Add(c2); sp.Children.Add(u); sp.Children.Add(n); var ku = Arayuz.Kutu(sp); ku.Margin = new Thickness(0, 0, 0, 14); return ku;
        }
    }

    static class Kayitci
    {
        static Thread th; static volatile bool dur; static readonly object k = new object(); [DllImport("kernel32.dll")] static extern bool QueryUnbiasedInterruptTime(out ulong t); [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr h, IntPtr a, IntPtr b);
        public static void Baslat() { lock (k) { if (th != null || !(ArkaPlan.Acik("karakutu") || ArkaPlan.Acik("sure") || ArkaPlan.Acik("agizle"))) return; dur = false; th = new Thread(Dongu) { IsBackground = true, Name = "kayıt" }; th.Start(); } }
        static double Uyanik() { ulong t; return QueryUnbiasedInterruptTime(out t) ? t / 1e7 : Environment.TickCount / 1000.0; }     // uykuda geçen süre sayılmaz
        static void Dongu()
        {
            const int ADIM = 5; var kk = new KaraKutu(); double son = Uyanik(), kkSon = -999, agSon = Uyanik() - 540, bellekSon = son; bool acikti = false;
            while (!dur)
            {
                for (int i = 0; i < ADIM * 4 && !dur; i++) Thread.Sleep(250); if (dur) break; double t = Uyanik(), gecen = t - son; son = t;
                try
                {
                    if (ArkaPlan.Acik("karakutu")) { if (!acikti) { acikti = true; kk.Isaret("#başladı"); } if (gecen > ADIM + 20) kk.Isaret("#takıldı\t" + (gecen - ADIM).ToString("0", CultureInfo.InvariantCulture)); if (t - kkSon >= 30) { kkSon = t; kk.Yaz(); } } else if (acikti) { acikti = false; kk.Isaret("#durdu"); }
                    if (ArkaPlan.Acik("sure")) EkranSuresi.Tik(Math.Min(gecen, ADIM * 2)); else EkranSuresi.Kaydet();
                    if (ArkaPlan.Acik("agizle") && t - agSon > 600) { agSon = t; AgTara.ArkadaTara(); }
                    if (t - bellekSon > 300) { bellekSon = t; if (!Program.PencereGorunur) { GC.Collect(); SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, new IntPtr(-1), new IntPtr(-1)); } }
                }
                catch (Exception e) { Y.Gunluk("kayıt", e); }
            }
            try { if (acikti) kk.Isaret("#kapandı"); EkranSuresi.Kaydet(); } catch { }
        }
        public static void Durdur() { Thread t; lock (k) { t = th; th = null; } if (t == null) return; dur = true; t.Join(3000); }
        public static bool Var(string ad) { string d = Path.Combine(Y.VeriKlasoru, ad); return Directory.Exists(d) && Directory.GetFiles(d, "*.tsv").Length > 0; }
        public static string Klasor(string ad) { string d = Path.Combine(Y.VeriKlasoru, ad); Directory.CreateDirectory(d); return d; }      // yalnız yazarken
        public static string KlasorYolu(string ad) { return Path.Combine(Y.VeriKlasoru, ad); }      // okurken: yoksa oluşturmaz
        public const int KUTU_GUN = 30, SURE_GUN = 365;
        // Saklama süresi kayıt kapalıyken de geçerli: her açılışta eskiler silinir
        public static void Temizle() { foreach (var x in new[] { Tuple.Create("karakutu", KUTU_GUN), Tuple.Create("sure", SURE_GUN) }) { string d = KlasorYolu(x.Item1); if (Directory.Exists(d)) EskiSil(d, x.Item2); } }
        public static void EskiSil(string kl, int gun) { try { foreach (string f in Directory.GetFiles(kl, "????-??-??.tsv")) { DateTime d; if (DateTime.TryParseExact(Path.GetFileNameWithoutExtension(f), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) && d < DateTime.Today.AddDays(-gun)) File.Delete(f); } } catch { } }
    }

    // ---------------------------------------------------------------- kara kutu
    class KutuKaydi { public DateTime T; public string Olay = ""; public int Takilma; public double Cpu, Ram, Bellek, Disk, Isi; public int Fis; public string EnCpu = "", EnRam = "", On = ""; public string Gun; }

    class KaraKutu
    {
        readonly CanliOlcer o = new CanliOlcer(); int n, isiBos; double isi; volatile bool isiVar = true; static readonly CultureInfo C = CultureInfo.InvariantCulture; string sonGun = "";
        // Elektrik o an kesilse bile satır diske inmiş olsun
        static void Satir(string s) { var b = Encoding.UTF8.GetBytes(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", C) + "\t" + s + "\n"); using (var f = new FileStream(Path.Combine(Kayitci.Klasor("karakutu"), DateTime.Now.ToString("yyyy-MM-dd", C) + ".tsv"), FileMode.Append, FileAccess.Write, FileShare.ReadWrite, 4096, FileOptions.WriteThrough)) { f.Write(b, 0, b.Length); f.Flush(true); } }
        public void Isaret(string s) { Satir(s); }
        public void Yaz()
        {
            string g = DateTime.Today.ToString("yyyy-MM-dd", C); if (g != sonGun) { sonGun = g; Kayitci.EskiSil(Kayitci.Klasor("karakutu"), Kayitci.KUTU_GUN); }
            var x = o.Olc(true, false); if (n++ == 0) return; if (isiVar && n % 4 == 2) ThreadPool.QueueUserWorkItem(z => { try { var l = Donanim.Isilar(); if (l.Count > 0) { isi = l.Max(q => q.Value); isiBos = 0; } else if (++isiBos >= 3) { isi = 0; isiVar = false; } } catch { } });      // WMI yavaşsa kaydı bekletmesin
            var m = new Win32.MEMORYSTATUSEX(); Win32.GlobalMemoryStatusEx(m); Win32.SYSTEM_POWER_STATUS p; Win32.GetSystemPowerStatus(out p); int fis = p.AC == 1 ? 1 : p.AC == 0 ? 0 : -1; if (fis == 0 && p.Yuzde <= 100) fis = -10 - p.Yuzde;    // pilde: -10-yüzde
            Func<IEnumerable<Surec>, Func<Surec, string>, string> en = (l, f) => string.Join("|", l.Take(3).Select(f).ToArray()); var gr = x.Surecler.Where(q => q.Ad != "Sistem" && q.Ad != "Memory Compression").GroupBy(q => q.Ad).Select(q => new Surec { Ad = q.Key.Replace('|', ' ').Replace('\t', ' '), Cpu = q.Sum(y => y.Cpu), Ram = q.Sum(y => y.Ram) }).ToList();
            string on = EkranSuresi.OndekiProgram(); on = on == null ? "" : Path.GetFileName(on);
            Satir(string.Join("\t", new[] { x.Cpu.ToString("0", C), x.RamYuzde.ToString("0", C), m.TopSayfa > 0 ? (100.0 * (m.TopSayfa - m.BosSayfa) / m.TopSayfa).ToString("0", C) : "0", x.DiskYuzde.ToString("0", C), isi.ToString("0", C), fis.ToString(C), en(gr.Where(q => q.Cpu >= 1).OrderByDescending(q => q.Cpu), q => q.Ad + " %" + q.Cpu.ToString("0", C)), en(gr.OrderByDescending(q => q.Ram), q => q.Ad + " " + (q.Ram / 1048576).ToString("0", C) + " MB"), on }));
        }
        public static List<KutuKaydi> Oku(DateTime bas, DateTime son)
        {
            var l = new List<KutuKaydi>(); string kl = Kayitci.KlasorYolu("karakutu"); if (!Directory.Exists(kl)) return l; for (var g = bas.Date; g <= son.Date; g = g.AddDays(1))
            {
                string f = Path.Combine(kl, g.ToString("yyyy-MM-dd", C) + ".tsv"); if (!File.Exists(f)) continue; string ham; using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var r = new StreamReader(fs, Encoding.UTF8)) ham = r.ReadToEnd();
                foreach (string s in ham.Split('\n'))
                {
                    var p = s.Trim('\r', '\0').Split('\t'); DateTime t; if (p.Length < 2 || !DateTime.TryParseExact(p[0], "yyyy-MM-dd HH:mm:ss", C, DateTimeStyles.None, out t) || t < bas || t > son) continue; var k = new KutuKaydi { T = t }; if (p[1].StartsWith("#")) { k.Olay = p[1].Substring(1); if (p.Length > 2) int.TryParse(p[2], out k.Takilma); l.Add(k); continue; } if (p.Length < 10) continue;
                    Func<int, double> d = i => { double v; return double.TryParse(p[i], NumberStyles.Any, C, out v) ? v : 0; }; k.Cpu = d(1); k.Ram = d(2); k.Bellek = d(3); k.Disk = d(4); k.Isi = d(5); k.Fis = (int)d(6); k.EnCpu = p[7].Replace("|", ", "); k.EnRam = p[8].Replace("|", ", "); k.On = p[9]; l.Add(k);
                }
            }
            return l;
        }

        // Kapanmadan önceki son kayıtlara göre olası neden
        // pilSaglik: 0..1, bilinmiyorsa < 0
        public static string Yorum(List<KutuKaydi> l, string bitis, bool pilsizDizustu, out Durum d, double pilSaglik = -1)
        {
            d = Durum.Uyari; var o = l.Where(x => x.Olay == "").ToList(); var s = o.Skip(Math.Max(0, o.Count - 6)).ToList(); if (s.Count == 0) return "Kapanmadan önce kayıt yok."; var z = s.Last(); double ram = s.Average(x => x.Ram), disk = s.Average(x => x.Disk), cpu = s.Average(x => x.Cpu), isi = s.Max(x => x.Isi); bool tak = l.Any(x => x.Takilma > 0 && (z.T - x.T).TotalMinutes < 10);
            bool pilde = z.Fis <= -10 || z.Fis == 0; int yuzde = z.Fis <= -10 ? -10 - z.Fis : -1; string asinma = pilSaglik >= 0 && pilSaglik < .8 ? " Pilin sağlığı %" + (pilSaglik * 100).ToString("0") + "; yıpranmış pil göstergede şarj varken de aniden bitebilir." : pilSaglik >= 0 ? "" : " Yıpranmış pil göstergede şarj varken de aniden bitebilir.";
            if (bitis.StartsWith("Mavi")) { d = Durum.Kotu; return "Windows mavi ekran verdi. Durdurma kodu \"Çökme ve hatalar\" bölümünde." + (ram >= 95 ? " O sırada bellek de doluydu." : ""); }
            if (isi >= 92) { d = Durum.Kotu; return "Sıcaklık " + isi.ToString("0") + " °C'ye çıkmış. Aşırı ısınma koruması kapatmış olabilir; fan ve hava kanallarını temizletin."; }
            if (pilde && yuzde >= 0 && yuzde <= 7) return "Fişe takılı değildi ve pil %" + yuzde + " kalmıştı. Pil bitmiş olabilir.";
            bool don = tak || (ram >= 94 && disk >= 85); if (don) return "Bilgisayar büyük olasılıkla donmuştu. Bellek %" + ram.ToString("0") + " dolu, disk %" + disk.ToString("0") + " meşguldü." + (tak ? " Son dakikalarda takılma da kaydedilmiş." : "") + (ram >= 85 ? " Açık program sayısını azaltmak ya da RAM eklemek işe yarar." : "");
            if (bitis.StartsWith("Güç düğmesi")) return "Güç düğmesine uzun basılmış. Öncesinde kayıtlarda belirgin bir donma görünmüyor.";
            // fişte değilken kapandıysa elektrik kesintisi olamaz: pil en olası neden
            if (pilde) return "Fişe takılı değildi" + (yuzde >= 0 ? " ve pil %" + yuzde + " gösteriyordu" : "") + ". Yük normaldi; pil beklenmedik biçimde bitmiş olabilir." + asinma;
            if (cpu >= 92) return "İşlemci dakikalarca tam yükteydi (en çok: " + (z.EnCpu == "" ? "bilinmiyor" : z.EnCpu.Split(',')[0]) + "). Isınma ya da yetersiz güç olabilir.";
            return "Yük normaldi, donma belirtisi yok. Elektrik kesintisi, gevşek fiş ya da adaptör daha olası." + (pilsizDizustu ? " Batarya takılı olmadığı için fişteki en küçük temassızlık bilgisayarı kapatır." : "");
        }

        public static List<object> Bolum()
        {
            var l = new List<object>(); var simdi = DateTime.Now; var h = Oku(simdi.AddDays(-Kayitci.KUTU_GUN), simdi); var g = Veri.Guc.D; bool acik = ArkaPlan.Acik("karakutu"), pilsiz = Veri.Sis.D.Dizustu && Veri.Bat.D.L.Count == 0; double ps = Veri.Bat.D.L.Count > 0 ? Veri.Bat.D.L[0].Saglik : -1;
            if (h.Count == 0) { l.Add(new Not { Metin = acik ? "Kayıt yeni başladı. İlk veriler bir dakika içinde gelir." : "Kayıt kapalı. Yukarıdan açarsanız bilgisayar bir daha aniden kapandığında hemen öncesinde ne olduğu burada görünür." }); if (g.Beklenmedik30 > 0) l.Add(new Not { Metin = "Son 30 günde " + g.Beklenmedik30 + " beklenmedik kapanma olmuş. Kayıt o sırada açık olmadığı için nedenleri bilinmiyor.", D = Durum.Uyari, Dugme = "Kapanışları gör", Eylem = "bolum:guc" }); return l; }
            // her beklenmedik kapanmayı kendi oturumunun kayıtlarıyla eşleştir
            var ot = g.L.OrderBy(x => x.Bas).ToList(); int kayitsiz = 0, sayi = 0; Tablo son = null;
            for (int i = ot.Count - 1; i >= 0; i--)
            {
                var o = ot[i]; if (o.Suruyor || (o.D != Durum.Uyari && o.D != Durum.Kotu) || o.Son < simdi.AddDays(-30)) continue; DateTime sinir = i + 1 < ot.Count ? ot[i + 1].Bas : simdi; var k = h.Where(x => x.T >= o.Bas && x.T < sinir).ToList(); var olc = k.Where(x => x.Olay == "").ToList(); if (olc.Count == 0 || (o.Son - olc.Last().T).TotalMinutes > 20) { kayitsiz++; continue; } if (++sayi > 8) continue;
                Durum d; string y = Yorum(k, o.Bitis, pilsiz, out d, ps); var z = olc.Last(); var kt = new Kart(Y.Tarih(z.T > o.Son ? z.T : o.Son) + " kapanması", o.Bitis); kt.D = d; kt.Ekle("Olası neden", y, d).Ekle("Son kayıt", z.T.ToString("HH:mm:ss")).Ekle("Bellek", "%" + z.Ram.ToString("0"), z.Ram >= 94 ? Durum.Uyari : Durum.Yok).Ekle("İşlemci", "%" + z.Cpu.ToString("0"), z.Cpu >= 92 ? Durum.Uyari : Durum.Yok).Ekle("Disk", "%" + z.Disk.ToString("0"), z.Disk >= 90 ? Durum.Uyari : Durum.Yok).Ekle("Sıcaklık", z.Isi > 0 ? z.Isi.ToString("0") + " °C" : "", z.Isi >= 85 ? Durum.Uyari : Durum.Yok).Ekle("Güç", FisYazi(z.Fis)).Ekle("Öndeki program", z.On).Ekle("En çok işlemci", z.EnCpu).Ekle("En çok bellek", z.EnRam); l.Add(kt);
                if (son == null) { son = Tablola("Son dakikalar: " + Y.Tarih(o.Son) + " kapanması", k.Skip(Math.Max(0, k.Count - 30))); }
            }
            if (sayi == 0) l.Add(new Not { Metin = "Kayıt açıkken beklenmedik bir kapanma olmadı.", D = Durum.Iyi }); if (son != null) l.Add(son); if (kayitsiz > 0) l.Add(new Not { Metin = "Son 30 gündeki " + kayitsiz + " beklenmedik kapanma kayıt açık değilken oldu; nedenleri bilinmiyor." });
            // son 24 saat
            var b0 = new DateTime(simdi.Year, simdi.Month, simdi.Day, simdi.Hour, 0, 0).AddHours(-23); var gr1 = new Grafik { Baslik = "Son 24 saatte bellek", Aciklama = "Her saatin en yüksek doluluğu. Boş sütun: bilgisayar kapalı ya da kayıt yok.", Birim = "%", EnAzUst = 100 }; var gr2 = new Grafik { Baslik = "Son 24 saatte işlemci", Aciklama = "Her saatin ortalama yükü.", Birim = "%", EnAzUst = 100 };
            for (int i = 0; i < 24; i++) { var a = b0.AddHours(i); var q = h.Where(x => x.Olay == "" && x.T >= a && x.T < a.AddHours(1)).ToList(); foreach (var gr in new[] { gr1, gr2 }) { double v = q.Count == 0 ? 0 : gr == gr1 ? q.Max(x => x.Ram) : q.Average(x => x.Cpu); gr.Etiket.Add(a.ToString("HH")); gr.Deger.Add(Math.Round(v)); gr.Ipucu.Add(a.ToString("d MMMM HH:mm", Y.TR) + ": " + (q.Count == 0 ? "kayıt yok" : "%" + v.ToString("0"))); } } l.Add(gr1); l.Add(gr2);
            var zor = new List<KutuKaydi>(); foreach (var x in h) if (x.Takilma > 0 || (x.Olay == "" && x.Ram >= 94 && x.Disk >= 90)) if (x.Takilma > 0 || zor.Count == 0 || (x.T - zor.Last().T).TotalMinutes > 5) zor.Add(x);
            var t = new Tablo("Takılmalar ve en zor anlar", "Zaman", "Ne oldu", "Bellek", "Disk", "Öndeki program", "En çok bellek kullanan") { Aciklama = "Bilgisayarın yanıt vermediği ya da belleğin dolup diskin tam yükte olduğu anlar.", Bos = "Kayıt süresince takılma görülmedi." }.Genislik(1.3, 1.8, .8, .8, 1.8, 4); zor.Reverse();
            foreach (var x in zor.Take(200)) t.Ekle(Hucre.Tarih(x.T), x.Takilma > 0 ? Hucre.Dr(x.Takilma + " sn takıldı", Durum.Uyari) : new Hucre { M = "Bellek ve disk dolu" }, x.Takilma > 0 ? "" : "%" + x.Ram.ToString("0"), x.Takilma > 0 ? "" : "%" + x.Disk.ToString("0"), x.On, x.EnRam); l.Add(t);
            l.Add(Tablola("Son kayıtlar", h.Skip(Math.Max(0, h.Count - 60)))); return l;
        }
        static string FisYazi(int f) { return f == 1 ? "Fişe takılı" : f <= -10 ? "Pilde, %" + (-10 - f) : f == 0 ? "Pilde" : ""; }
        static Tablo Tablola(string ad, IEnumerable<KutuKaydi> q) { var t = new Tablo(ad, "Zaman", "Bellek", "İşlemci", "Disk", "Sıcaklık", "Öndeki program", "En çok işlemci", "En çok bellek").Genislik(1.2, .8, .8, .8, .9, 1.6, 3, 3.4); foreach (var x in q.Reverse()) if (x.Olay != "") t.Ekle(new Hucre { M = x.T.ToString("dd.MM HH:mm:ss"), S = x.T.Ticks }, "", "", "", "", x.Takilma > 0 ? x.Takilma + " sn takıldı" : "kayıt " + x.Olay); else t.Ekle(new Hucre { M = x.T.ToString("dd.MM HH:mm:ss"), S = x.T.Ticks }, Yz(x.Ram, 94), Yz(x.Cpu, 92), Yz(x.Disk, 90), x.Isi > 0 ? x.Isi.ToString("0") + " °C" : "", x.On, x.EnCpu, x.EnRam); return t; }
        static Hucre Yz(double v, double sinir) { return new Hucre { M = "%" + v.ToString("0"), S = v, D = v >= sinir ? Durum.Uyari : Durum.Yok }; }
    }

    // ---------------------------------------------------------------- ekran süresi
    static class EkranSuresi
    {
        [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO { public uint cb, zaman; } delegate bool CocukGeri(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid); [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO i); [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, CocukGeri g, IntPtr l); [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int d);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint e, bool m, uint pid); [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, uint b, StringBuilder s, ref int n);
        static Dictionary<string, double[]> gun; static DateTime tarih; static double kirli; static readonly object k = new object(); static readonly CultureInfo C = CultureInfo.InvariantCulture;
        static string Dosya(DateTime d) { return Path.Combine(Kayitci.KlasorYolu("sure"), d.ToString("yyyy-MM-dd", C) + ".tsv"); }
        // Programın yolu kullanıcı klasöründeyse kullanıcı adı yerine %USERPROFILE% yazılır
        static readonly string profil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd('\\');
        public static string Maskele(string y) { return profil.Length > 3 && y.StartsWith(profil + "\\", StringComparison.OrdinalIgnoreCase) ? "%USERPROFILE%" + y.Substring(profil.Length) : y; }
        public static string Yol(uint pid) { IntPtr h = OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return null; try { var sb = new StringBuilder(1024); int n = sb.Capacity; return QueryFullProcessImageName(h, 0, sb, ref n) ? sb.ToString() : null; } finally { Win32.CloseHandle(h); } }
        // Pencere başlığı okunmaz, yalnız programın adı
        public static string OndekiProgram()
        {
            IntPtr w = GetForegroundWindow(); if (w == IntPtr.Zero) return null; uint pid; GetWindowThreadProcessId(w, out pid); string y = Yol(pid); if (y == null) return null;
            if (y.EndsWith("\\ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase)) { uint ic = 0; CocukGeri g = (h, l) => { uint p; GetWindowThreadProcessId(h, out p); if (p != pid && p != 0) { ic = p; return false; } return true; }; EnumChildWindows(w, g, IntPtr.Zero); GC.KeepAlive(g); if (ic != 0) y = Yol(ic) ?? y; } return y;
        }
        static double Bosta() { var i = new LASTINPUTINFO(); i.cb = 8; return GetLastInputInfo(ref i) ? unchecked((uint)Environment.TickCount - i.zaman) / 1000.0 : 0; }
        public static void Tik(double sn)
        {
            if (Bosta() > 180) { int d; if (SHQueryUserNotificationState(out d) != 0 || (d != 2 && d != 3 && d != 4) || Bosta() > 3 * 3600) return; }      // tam ekran film/oyun dışında 3 dk dokunulmazsa sayma
            string y = OndekiProgram(); if (y == null || y.EndsWith("\\LockApp.exe", StringComparison.OrdinalIgnoreCase) || y.EndsWith("\\LogonUI.exe", StringComparison.OrdinalIgnoreCase)) return; Ekle(Maskele(y), sn, DateTime.Now);
        }
        public static void Ekle(string yol, double sn, DateTime t) { lock (k) { if (gun == null || tarih != t.Date) { KaydetIc(); tarih = t.Date; gun = Oku(tarih); Kayitci.EskiSil(Kayitci.Klasor("sure"), Kayitci.SURE_GUN); } double[] a; if (!gun.TryGetValue(yol, out a)) gun[yol] = a = new double[24]; a[t.Hour] += sn; kirli += sn; if (kirli >= 60) KaydetIc(); } }
        public static void Kaydet() { lock (k) KaydetIc(); }
        // Yarıda kesilen yazım günün kaydını sıfırlamasın: önce diske indirilir, sonra yerine konur
        static void KaydetIc() { if (gun == null || kirli <= 0) return; try { Kayitci.Klasor("sure"); Y.GuvenliYaz(Dosya(tarih), gun.Select(x => x.Key + "\t" + string.Join(",", x.Value.Select(v => v.ToString("0", C)).ToArray()))); kirli = 0; } catch (Exception e) { Y.Gunluk("ekran süresi yaz", e); } }
        public static void Sifirla() { lock (k) { gun = null; kirli = 0; } }
        static Dictionary<string, double[]> Oku(DateTime d) { var r = new Dictionary<string, double[]>(StringComparer.OrdinalIgnoreCase); string f = Dosya(d); try { if (File.Exists(f)) foreach (string s in File.ReadAllLines(f, Encoding.UTF8)) { var p = s.Split('\t'); if (p.Length < 2) continue; var v = p[1].Split(','); if (v.Length != 24) continue; r[p[0]] = v.Select(x => { double q; return double.TryParse(x, NumberStyles.Any, C, out q) ? q : 0; }).ToArray(); } } catch (Exception e) { Y.Gunluk("ekran süresi", e); } return r; }
        static string AdBul(string yol) { string f = Path.GetFileName(yol); if (f.Equals("explorer.exe", StringComparison.OrdinalIgnoreCase)) return "Masaüstü ve klasörler"; return Gecmis.UygulamaAdi(Environment.ExpandEnvironmentVariables(yol)); }

        public static List<object> Bolum()
        {
            Kaydet(); var l = new List<object>(); var bugun = DateTime.Today; var gl = new Dictionary<DateTime, Dictionary<string, double[]>>(); string kl = Kayitci.KlasorYolu("sure"); foreach (string f in Directory.Exists(kl) ? Directory.GetFiles(kl, "????-??-??.tsv") : new string[0]) { DateTime d; if (DateTime.TryParseExact(Path.GetFileNameWithoutExtension(f), "yyyy-MM-dd", C, DateTimeStyles.None, out d)) gl[d] = Oku(d); }
            if (gl.Count == 0) { l.Add(new Not { Metin = ArkaPlan.Acik("sure") ? "Sayaç yeni başladı. İlk süreler birkaç dakika içinde görünür." : "Sayaç kapalı. Yukarıdan açarsanız hangi programın önde ne kadar kaldığı bugünden itibaren sayılır." }); return l; }
            Func<DateTime, double> gunT = d => { Dictionary<string, double[]> x; return gl.TryGetValue(d, out x) ? x.Values.Sum(v => v.Sum()) : 0; }; var ilk = gl.Keys.Min(); double b = gunT(bugun), s7 = Enumerable.Range(0, 7).Sum(i => gunT(bugun.AddDays(-i))); int dolu = Enumerable.Range(0, 7).Count(i => gunT(bugun.AddDays(-i)) > 60);
            var k1 = new Kart("Bilgisayar başında", ilk.ToString("dd.MM.yyyy") + " gününden beri sayılıyor"); k1.Ekle("Bugün", Y.SaatDk(b)).Ekle("Son 7 gün", Y.SaatDk(s7)).Ekle("Kullanılan günlerin ortalaması", dolu > 0 ? Y.SaatDk(s7 / dolu) : ""); l.Add(k1);
            var top = new Dictionary<string, double[]>(StringComparer.OrdinalIgnoreCase); foreach (var d in gl) foreach (var p in d.Value) { double v = p.Value.Sum(); string ad = AdBul(p.Key); double[] a; if (!top.TryGetValue(ad, out a)) top[ad] = a = new double[4]; if (d.Key == bugun) a[0] += v; if (d.Key > bugun.AddDays(-7)) a[1] += v; if (d.Key > bugun.AddDays(-30)) a[2] += v; a[3] += v; }
            var k2 = new Kart("Bugün en çok"); foreach (var x in top.Where(x => x.Value[0] >= 30).OrderByDescending(x => x.Value[0]).Take(5)) k2.Ekle(x.Key, Y.SaatDk(x.Value[0])); if (k2.S.Count > 0) l.Add(k2);
            int n = Math.Min(30, Math.Max(7, (bugun - ilk).Days + 1)); var g = new Grafik { Baslik = "Günlük ekran süresi", Aciklama = "Üç dakika dokunulmayınca sayaç durur. Tam ekran film ve oyunda durmaz.", Birim = " sa", EnAzUst = 1 }; for (int i = n - 1; i >= 0; i--) { var d = bugun.AddDays(-i); double v = gunT(d); g.Etiket.Add(d.ToString("dd.MM")); g.Deger.Add(Math.Round(v / 3600, 2)); g.Ipucu.Add(d.ToString("d MMMM dddd", Y.TR) + ": " + (v > 0 ? Y.SaatDk(v) : "kayıt yok")); } l.Add(g);
            var st = new Grafik { Baslik = "Bugün hangi saatlerde", Aciklama = "Her saatte kaç dakika kullanıldı.", Birim = " dk", EnAzUst = 60 }; Dictionary<string, double[]> bg; gl.TryGetValue(bugun, out bg); for (int i = 0; i < 24; i++) { double v = bg == null ? 0 : bg.Values.Sum(x => x[i]) / 60; st.Etiket.Add(i.ToString("00")); st.Deger.Add(Math.Round(v, 1)); st.Ipucu.Add(i.ToString("00") + ":00: " + v.ToString("0") + " dk"); } l.Add(st);
            var t = new Tablo("Programlarda geçen süre", "Program", "Bugün", "Son 7 gün", "Son 30 gün", "Toplam") { Aciklama = "Program öndeyken geçen süre. Pencere başlıkları ve açılan siteler kaydedilmez." }.Genislik(5, 1, 1, 1.1, 1); foreach (var x in top.Where(x => x.Value[3] >= 30).OrderByDescending(x => x.Value[2])) t.Ekle(new object[] { x.Key }.Concat(x.Value.Select(v => (object)new Hucre { M = v > 0 ? Y.SaatDk(v) : "", S = v })).ToArray()); l.Add(t); return l;
        }
    }
}
