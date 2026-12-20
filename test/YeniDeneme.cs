// 1.1 ile gelen özelliklerin sınamaları (yalnız TEST derlemesinde)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace PCRontgeni
{
    static class YeniDeneme
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern void mouse_event(uint b, int x, int y, uint v, IntPtr e);
        static readonly CultureInfo C = CultureInfo.InvariantCulture; static int iyi, kotu;
        static void Say(Action<string> yaz, string ad, bool ok, string ek = "") { if (ok) iyi++; else kotu++; yaz((ok ? "  tamam  " : "  HATA   ") + ad + (ek != "" ? "  [" + ek + "]" : "")); }
        static string Satir(DateTime t, int cpu, int ram, int disk, int isi, int fis, string enCpu, string enRam, string on) { return t.ToString("yyyy-MM-dd HH:mm:ss", C) + "\t" + string.Join("\t", new object[] { cpu, ram, ram + 5, disk, isi, fis, enCpu, enRam, on }.Select(x => Convert.ToString(x, C)).ToArray()); }
        static void Kaydet(string ad, IEnumerable<string> l) { foreach (var g in l.GroupBy(x => x.Substring(0, 10))) File.AppendAllLines(Path.Combine(Kayitci.Klasor(ad), g.Key + ".tsv"), g.ToArray(), new UTF8Encoding(false)); }

        // Gerçek beklenmedik kapanmaların önüne uydurma ölçümler koyar
        public static void Kutu(Action<string> yaz)
        {
            var l = new List<KutuKaydi>(); var z = DateTime.Today.AddHours(10); Func<int, int, int, int, int, List<KutuKaydi>> yap = (cpu, ram, disk, isi, fis) => Enumerable.Range(0, 10).Select(i => new KutuKaydi { T = z.AddSeconds(30 * i), Cpu = cpu, Ram = ram, Disk = disk, Isi = isi, Fis = fis, EnCpu = "oyun.exe %80" }).ToList(); Durum d;
            string s = KaraKutu.Yorum(yap(30, 98, 99, 60, 1), "Beklenmedik kapanma (elektrik / donma)", false, out d); Say(yaz, "donma", s.Contains("donmuştu") && d == Durum.Uyari, s); s = KaraKutu.Yorum(yap(50, 60, 10, 96, 1), "Beklenmedik kapanma", false, out d); Say(yaz, "ısınma", s.Contains("ısınma") && d == Durum.Kotu, s);
            s = KaraKutu.Yorum(yap(10, 60, 5, 50, 1), "Beklenmedik kapanma", true, out d); Say(yaz, "elektrik, pilsiz dizüstü", s.Contains("Yük normaldi") && s.Contains("Batarya takılı olmadığı"), s); s = KaraKutu.Yorum(yap(10, 60, 5, 50, -14), "Beklenmedik kapanma", false, out d); Say(yaz, "pil bitti", s.Contains("%4"), s);
            s = KaraKutu.Yorum(yap(98, 60, 5, 70, 1), "Beklenmedik kapanma", false, out d); Say(yaz, "işlemci", s.Contains("oyun.exe"), s); s = KaraKutu.Yorum(yap(10, 60, 5, 50, 1), "Mavi ekran", false, out d); Say(yaz, "mavi ekran", s.Contains("mavi ekran") && d == Durum.Kotu, s); var tk = yap(10, 70, 5, 50, 1); tk.Add(new KutuKaydi { T = z.AddSeconds(290), Olay = "takıldı", Takilma = 48 }); s = KaraKutu.Yorum(tk, "Güç düğmesine uzun basıldı", false, out d); Say(yaz, "takılma", s.Contains("takılma"), s); Say(yaz, "boş kayıt", KaraKutu.Yorum(new List<KutuKaydi>(), "x", false, out d).Contains("kayıt yok"));
            var o = Veri.Guc.D.L.Where(x => !x.Suruyor && (x.D == Durum.Uyari || x.D == Durum.Kotu) && x.Son > DateTime.Now.AddDays(-29)).Take(3).ToList(); yaz("gerçek beklenmedik kapanma: " + o.Count); var sat = new List<string>(); var r = new Random(4); int no = 0;
            foreach (var x in o) { int n = (int)Math.Min(200, x.Sure.TotalSeconds / 30); for (int i = n; i > 0; i--) { var t = x.Son.AddSeconds(-30 * i + 10); bool sonu = i < 8; int ram = no == 0 && sonu ? 97 : 62 + r.Next(14), disk = no == 0 && sonu ? 99 : r.Next(30); sat.Add(Satir(t, r.Next(60), ram, disk, 55 + r.Next(9), 1, "chrome.exe %" + r.Next(40) + "|WINWORD.EXE %4", "chrome.exe 1480 MB|WINWORD.EXE 210 MB|explorer.exe 96 MB", "chrome.exe")); if (no == 0 && i == 3) sat.Add(t.AddSeconds(20).ToString("yyyy-MM-dd HH:mm:ss", C) + "\t#takıldı\t41"); } no++; }
            for (int i = 2000; i > 0; i--) { var t = DateTime.Now.AddSeconds(-30 * i); if (t.Hour < 9) continue; sat.Add(Satir(t, r.Next(70), 58 + (int)(20 * Math.Sin(i / 120.0)) + r.Next(8), r.Next(45), 52 + r.Next(12), 1, "msedge.exe %12", "msedge.exe 900 MB|chrome.exe 600 MB", "EXCEL.EXE")); } Kaydet("karakutu", sat);
            File.AppendAllText(Path.Combine(Kayitci.Klasor("karakutu"), DateTime.Today.ToString("yyyy-MM-dd", C) + ".tsv"), "2026-12-2\0\0\0bozuk\n\n" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\t5\t"); var ok = KaraKutu.Oku(DateTime.Now.AddDays(-30), DateTime.Now); Say(yaz, "bozuk satır atlandı", ok.Count >= sat.Count - 2, ok.Count + " / " + sat.Count);
        }
        public static void Sure(Action<string> yaz)
        {
            var r = new Random(2); string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles); var pr = new[] { pf + @"\Google\Chrome\Application\chrome.exe", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), pf + @"\Microsoft Office\root\Office16\EXCEL.EXE", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"System32\notepad.exe"), @"D:\Silinmiş Klasör\oyun.exe" };
            for (int g = 12; g >= 1; g--) { if (g % 6 == 0) continue; var l = pr.Select((p, i) => p + "\t" + string.Join(",", Enumerable.Range(0, 24).Select(h => h >= 9 && h <= 22 ? r.Next(Math.Max(1, 1500 / (i + 1))).ToString() : "0").ToArray())); File.WriteAllLines(Path.Combine(Kayitci.Klasor("sure"), DateTime.Today.AddDays(-g).ToString("yyyy-MM-dd", C) + ".tsv"), l.ToArray(), Encoding.UTF8); }
            var t0 = DateTime.Today; EkranSuresi.Ekle(pr[0], 40, t0.AddHours(11)); EkranSuresi.Ekle(pr[0], 50, t0.AddHours(12)); EkranSuresi.Ekle(pr[2], 900, t0.AddHours(12)); EkranSuresi.Kaydet(); string f = Path.Combine(Kayitci.Klasor("sure"), t0.ToString("yyyy-MM-dd", C) + ".tsv"); Say(yaz, "gün dosyası", File.ReadAllLines(f).Length == 2 && File.ReadAllText(f).Contains(",40,50,"));
            EkranSuresi.Ekle(pr[0], 70, t0.AddDays(1).AddHours(0)); EkranSuresi.Kaydet(); string f2 = Path.Combine(Kayitci.Klasor("sure"), t0.AddDays(1).ToString("yyyy-MM-dd", C) + ".tsv"); Say(yaz, "gece yarısı yeni dosya", File.Exists(f2) && File.ReadAllText(f2).Contains("\t70,0,") && File.ReadAllText(f).Contains(",40,50,")); File.Delete(f2); EkranSuresi.Ekle(pr[0], 5, t0.AddHours(13)); EkranSuresi.Kaydet(); Say(yaz, "aynı güne ekleme", File.ReadAllText(f).Contains(",40,50,5,")); yaz("  öndeki program: " + Path.GetFileName(EkranSuresi.OndekiProgram() ?? "okunamadı"));
        }
        // Yalnız kendi oluşturduğu klasörde siler
        public static void Cop(Action<string> yaz)
        {
            string k = Path.Combine(Path.GetTempPath(), "pcr_cop_" + Guid.NewGuid().ToString("N")), kok = Path.Combine(k, "temp"), dis = Path.Combine(k, "disarisi"); Directory.CreateDirectory(kok); Directory.CreateDirectory(dis); var eski = DateTime.Now.AddDays(-20); Func<string, bool, string> dosya = (y, e) => { Directory.CreateDirectory(Path.GetDirectoryName(y)); File.WriteAllText(y, new string('x', 1000)); if (e) { File.SetCreationTime(y, eski); File.SetLastWriteTime(y, eski); } return y; }; Action<string> klEski = y => { Directory.SetCreationTime(y, eski); Directory.SetLastWriteTime(y, eski); };
            try
            {
                string a = dosya(kok + @"\eski.tmp", true), b = dosya(kok + @"\yeni.tmp", false), c = dosya(kok + @"\hepsi eski\alt\1.txt", true), c2 = dosya(kok + @"\hepsi eski\2.txt", true), d = dosya(kok + @"\karisik\eski.txt", true), d2 = dosya(kok + @"\karisik\yeni.txt", false), o = dosya(dis + @"\onemli.txt", true), sr = dosya(kok + @"\salt.tmp", true), kl = dosya(kok + @"\kilitli.tmp", true), ko = dosya(kok + @"\kopya.tmp", false); File.SetLastWriteTime(ko, eski); File.SetAttributes(sr, FileAttributes.ReadOnly);
                Y.Komut("cmd.exe", "/c mklink /J \"" + kok + "\\baglanti\" \"" + dis + "\""); dosya(kok + @"\icinde baglanti\x.txt", true); Y.Komut("cmd.exe", "/c mklink /J \"" + kok + "\\icinde baglanti\\j\" \"" + dis + "\""); foreach (string y in new[] { @"\hepsi eski\alt", @"\hepsi eski", @"\karisik", @"\icinde baglanti" }) klEski(kok + y); Say(yaz, "bağlantılar kuruldu", File.Exists(kok + @"\baglanti\onemli.txt") && File.Exists(kok + @"\icinde baglanti\j\onemli.txt"));
                var t = new CopTur { Kod = "temp", Ad = "deneme" }; t.Kokler.Add(kok); t.L = Temizlik.EskiGecici(kok, 7); var ad = t.L.Select(x => x.Yol.Substring(kok.Length + 1)).OrderBy(x => x).ToArray(); Say(yaz, "liste", string.Join("|", ad) == @"eski.tmp|hepsi eski\2.txt|hepsi eski\alt\1.txt|kilitli.tmp|salt.tmp", string.Join("|", ad));
                t.L.Add(new CopDosya { Yol = o, Boy = 1, T = eski.AddDays(1) }); t.L.Add(new CopDosya { Yol = kok + @"\..\disarisi\onemli.txt", Boy = 1, T = eski.AddDays(1) }); t.L.Add(new CopDosya { Yol = kok + @"\baglanti\onemli.txt", Boy = 1, T = eski.AddDays(1) }); int s1, k1; long b1; using (File.Open(kl, FileMode.Open, FileAccess.Read, FileShare.None)) Temizlik.Sil(t, out s1, out k1, out b1);
                Say(yaz, "silinen 4, bırakılan 4", s1 == 4 && k1 == 4 && b1 == 4000, s1 + " " + k1 + " " + b1); Say(yaz, "klasörün dışı duruyor", File.Exists(o)); Say(yaz, "yeni, karışık, kilitli duruyor", File.Exists(b) && File.Exists(d) && File.Exists(d2) && File.Exists(kl) && File.Exists(ko)); Say(yaz, "boşalan klasör kalktı, kök duruyor", !Directory.Exists(kok + @"\hepsi eski") && Directory.Exists(kok)); Say(yaz, "engelli tür silmez", EngelDene(kok, kl));
            }
            finally { foreach (string y in new[] { @"\baglanti", @"\icinde baglanti\j" }) try { Directory.Delete(kok + y, false); } catch { } try { foreach (string f in Directory.GetFiles(k, "*", SearchOption.AllDirectories)) File.SetAttributes(f, FileAttributes.Normal); Directory.Delete(k, true); } catch (Exception e) { yaz("  temizlenemedi " + e.Message); } }
            var sw = System.Diagnostics.Stopwatch.StartNew(); foreach (var x in Temizlik.Bak(s => { })) yaz("  gerçek liste (silinmedi): " + x.Ad + " " + Y.Boyut(x.Boy) + ", " + x.L.Count + " dosya" + (x.Engel != "" ? ", " + x.Engel : "") + (x.L.Any(f => !x.Kokler.Any(q => f.Yol.StartsWith(q + "\\", StringComparison.OrdinalIgnoreCase))) ? "  KÖK DIŞI!" : "")); yaz("  " + sw.ElapsedMilliseconds + " ms");
        }
        static bool EngelDene(string kok, string f) { var t = new CopTur { Engel = "açık" }; t.Kokler.Add(kok); t.L.Add(new CopDosya { Yol = f, T = DateTime.Now }); int a, b; long c; Temizlik.Sil(t, out a, out b, out c); return a == 0 && File.Exists(f); }
        // Windows'un onay kaydıyla aynı biçim; var olmayan bir programın adıyla dener ve siler
        public static void Baslat(Action<string> yaz)
        {
            const string y = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", ad = "PCR deneme"; foreach (var b in Gecmis.Baslangiclar()) yaz("  " + (b.Acik ? "açık   " : "kapalı ") + b.Ad + " | " + b.Yer + " | " + b.Alt + " | " + (b.Kul ? "kullanıcı" : "makine") + " | " + Path.GetFileName(Gecmis.ExeBul(b.Komut)));
            var x = new Gecmis.Baslangic { Ad = ad, Anahtar = ad, Alt = "Run", Kul = true }; try { Gecmis.BaslangicAyarla(x, false); var k = Y.Reg(y, ad, true) as byte[]; Say(yaz, "kapalı baytı", k != null && k.Length == 12 && k[0] == 3 && BitConverter.ToInt64(k, 4) > 0, BitConverter.ToString(k)); Gecmis.BaslangicAyarla(x, true); k = Y.Reg(y, ad, true) as byte[]; Say(yaz, "açık baytı", k.Length == 12 && k[0] == 2 && BitConverter.ToInt64(k, 4) == 0, BitConverter.ToString(k)); } finally { using (var r = Registry.CurrentUser.OpenSubKey(y, true)) r.DeleteValue(ad, false); } Say(yaz, "deneme kaydı silindi", Y.Reg(y, ad, true) == null);
            Say(yaz, "6 → 7 → 6", Gecmis.OnayBayt(new byte[] { 6 }, false)[0] == 7 && Gecmis.OnayBayt(new byte[] { 7 }, true)[0] == 6);
        }
        public static void Ag(Action<string> yaz)
        {
            for (int i = 0; i < 2; i++) { var sw = System.Diagnostics.Stopwatch.StartNew(); List<AgCihaz> l = null; Exception h = null; var t = new Thread(() => { try { l = AgTara.Tara(s => { }); } catch (Exception e) { h = e; } }); t.Start(); while (t.IsAlive) Deneme.Bekle(.2); if (h != null) { yaz("ağ HATA " + h); return; } yaz("tarama " + (i + 1) + ": " + sw.ElapsedMilliseconds + " ms, " + l.Count(x => x.Simdi) + " cihaz"); foreach (var c in l.OrderBy(x => x.IpSira)) yaz("  " + c.Ip + " | " + c.Mac.Substring(0, 8) + (c.Gizli ? " gizli" : "") + " | " + c.Uretici + " | " + c.GorunenAd + " | " + c.Tur + " | " + c.Hal + (c.Simdi ? "" : " | şimdi yok")); }
            Ayar.Koy("agson", AgTara.GecitMac()); var tm = AgTara.Oku(); if (tm.Count > 3) { AgTara.Degis(tm[2], x => { x.Takma = "Salon televizyonu"; x.Hal = "tanidik"; }); AgTara.Degis(tm[3], x => x.Hal = "yeni"); Say(yaz, "ad ve durum saklandı", AgTara.Oku().Count(x => x.Takma == "Salon televizyonu" && x.Hal == "tanidik") == 1 && AgTara.YeniSayisi() >= 1); }
            yaz("  geçit kimliği bulundu: " + !string.IsNullOrEmpty(AgTara.GecitMac()));
        }
        public static void Surucu(Action<string> yaz) { foreach (var a in Veri.Aygit.D.Where(x => x.Var && x.Sorun != 0)) { yaz("  " + a.Sorun + " | " + SurucuYardim.Kimlik(a) + " | " + SurucuYardim.Bilgi(a)[0] + " | " + SurucuYardim.KatalogAdresi(SurucuYardim.Kimlik(a))); foreach (string k in a.Kimlikler.Take(3)) yaz("        " + k); } foreach (string m in new[] { "HP", "Hewlett-Packard", "LENOVO", "Dell Inc.", "ASUSTeK COMPUTER INC.", "Acer", "Micro-Star International Co., Ltd.", "CASPER BILGISAYAR SISTEMLERI A.S", "Bilinmeyen" }) yaz("  " + m + " → " + string.Join(" ", SurucuYardim.UreticiSayfasi(new SistemBilgi { Uretici = m, Model = "X 1" }))); }
        // Kayıt döngüsünü gerçekten çalıştırır
        public static void Kayit(Action<string> yaz, int sn)
        {
            Ayar.Koy("karakutu", "1"); Ayar.Koy("sure", "1"); var p = System.Diagnostics.Process.GetCurrentProcess(); var c0 = p.TotalProcessorTime; Kayitci.Baslat(); for (int i = 0; i < sn / 5; i++) { if (i < sn / 10) mouse_event(1, 0, 0, 0, IntPtr.Zero); Deneme.Bekle(5); }      // yarısına kadar "kullanıcı başında", imleç yerinden oynamaz
            p.Refresh(); yaz("  kayıt sırasında işlemci payı %" + (100 * (p.TotalProcessorTime - c0).TotalSeconds / sn / Environment.ProcessorCount).ToString("0.00", C)); Kayitci.Durdur(); foreach (string s in File.ReadAllLines(Directory.GetFiles(Kayitci.Klasor("karakutu")).OrderBy(x => x).Last())) yaz("  " + s); foreach (string f in Directory.GetFiles(Kayitci.Klasor("sure"))) foreach (string s in File.ReadAllLines(f)) yaz("  " + Path.GetFileName(s.Split('\t')[0]) + " toplam " + s.Split('\t')[1].Split(',').Sum(x => int.Parse(x)) + " sn"); Ayar.Koy("karakutu", "0"); Ayar.Koy("sure", "0");
        }
        static System.Windows.Controls.CheckBox Kutucuk(System.Windows.DependencyObject o, string ad) { for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(o); i++) { var c = System.Windows.Media.VisualTreeHelper.GetChild(o, i); var k = c as System.Windows.Controls.CheckBox; if (k != null && k.Content as string == ad) return k; var r = Kutucuk(c, ad); if (r != null) return r; } return null; }
        static void Bas(System.Windows.Controls.CheckBox k) { if (!k.IsEnabled) throw new Exception("kutu kapalı: " + k.Content); typeof(System.Windows.Controls.Primitives.ButtonBase).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(k, null); Deneme.Bekle(.3); }
        // Kutuları gerçekten tıklar, pencereyi gizleyip geri açar
        public static void ArkaPlanDene(Action<string> yaz, AnaPencere w)
        {
            foreach (string k in ArkaPlan.Anahtarlar) Ayar.Koy(k, "0"); Registry.CurrentUser.CreateSubKey(ArkaPlan.RUN).Close(); Nobetci.Baslat(); try
            {
                Action<string> ac = kod => { w.Ac(kod); for (int i = 0; i < 100 && Bolumler.Bul(kod).Icerik == null; i++) Deneme.Bekle(.1); Deneme.Bekle(.6); }; ac("karakutu"); var a = Kutucuk(w, "Kaydı tut"); var b = Kutucuk(w, "Windows açılınca kendiliğinden başlasın"); Say(yaz, "kapalı geliyor", a.IsChecked == false && b.IsChecked == false && !b.IsEnabled && !ArkaPlan.Gerek);
                Bas(a); Say(yaz, "kayıt açıldı", ArkaPlan.Acik("karakutu") && ArkaPlan.Gerek && b.IsEnabled); Bas(b); string s = Y.RegS(ArkaPlan.RUN, ArkaPlan.RUNAD, true); Say(yaz, "başlangıç komutu", s == "\"" + Program.Exe + "\" --arkaplan" && File.Exists(Gecmis.ExeBul(s)), s);
                ac("sure"); Bas(Kutucuk(w, "Süreyi say")); Say(yaz, "iki kayıt birden", ArkaPlan.Acik("sure") && ArkaPlan.Acik("karakutu")); w.GercektenKapat = false; w.Close(); Deneme.Bekle(.5); Say(yaz, "pencere gizlendi, program sürüyor", !w.IsVisible && !Program.PencereGorunur); Deneme.Bekle(12); Say(yaz, "gizliyken kayıt", Kayitci.Var("karakutu")); w.Show(); w.YenidenGoster(); for (int i = 0; i < 60 && Kutucuk(w, "Süreyi say") == null; i++) Deneme.Bekle(.1); Say(yaz, "geri açılınca aynı sayfa", w.Simdiki == "sure" && Kutucuk(w, "Süreyi say") != null && Kutucuk(w, "Süreyi say").IsChecked == true); w.GercektenKapat = true;
                using (var r = Registry.CurrentUser.OpenSubKey(ArkaPlan.RUN, true)) r.SetValue(ArkaPlan.RUNAD, "\"C:\\yok\\eski.exe\" --arkaplan"); ArkaPlan.YoluDuzelt(); Say(yaz, "taşınan programın yolu düzeldi", Y.RegS(ArkaPlan.RUN, ArkaPlan.RUNAD, true).Contains(Path.GetFileName(Program.Exe))); Bas(Kutucuk(w, "Süreyi say")); Say(yaz, "biri kapanınca başlangıç kalır", ArkaPlan.Baslangicta); ac("karakutu"); Bas(Kutucuk(w, "Kaydı tut")); Say(yaz, "hepsi kapanınca başlangıçtan çıkar", !ArkaPlan.Gerek && !ArkaPlan.Baslangicta);
            }
            finally { w.GercektenKapat = true; Kayitci.Durdur(); Nobetci.Kapat(); Registry.CurrentUser.DeleteSubKeyTree(ArkaPlan.RUN, false); }
        }
        // Windows'un kullanım kaydı uyku süresini de sayar: son 25 gündeki gerçek bir uykuyu içine alan sahte satır, açık kalma süresine kırpılmalı
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        public static void UykuKirp(Action<string> yaz)
        {
            var g = Veri.Guc.D; var l = g.L.OrderBy(x => x.Bas).ToList(); int i = l.FindLastIndex(x => x.Bitis.StartsWith("Uyku") && l.IndexOf(x) + 1 < l.Count && (l[l.IndexOf(x) + 1].Bas - x.Son).TotalHours > 5 && x.Sure.TotalMinutes > 70); if (i < 0) { yaz("  uygun uyku yok"); return; }
            var a = l[i]; var b = l[i + 1]; var son = b.Bas.AddSeconds(Math.Min(b.Sure.TotalSeconds / 2, 600)); var bas = a.Son.AddHours(-1); double top = (son - bas).TotalSeconds, bek = 3600 + (son - b.Bas).TotalSeconds; yaz("  gerçek uyku " + Y.Tarih(a.Son) + " → " + Y.Tarih(b.Bas) + ", ham süre " + Y.SaatDk(top) + ", beklenen " + Y.SaatDk(bek));
            string d = Path.Combine(Path.GetTempPath(), "pcr_uyku_" + Guid.NewGuid().ToString("N")), db = Path.Combine(d, "SRUDB.dat"); Directory.CreateDirectory(d); try
            {
                Deneme.SrumUret(db, d + "\\", new[] { Tuple.Create("!!Code.exe!x!y", son, top, top), Tuple.Create(@"\Device\HarddiskVolume3\Windows\notepad.exe", son.AddMinutes(1), 60.0, 30.0), Tuple.Create("Microsoft.LockApp_x!y", son, top, top), Tuple.Create("!!notepad.exe!x!y", son.AddMinutes(1), 60.0, 20.0) }); Srum.DenemeDb = db; Bolumler.Bul("kullanim").Getir(true); Srum.DenemeDb = null; var o = Bolumler.Bul("kullanim").Icerik; Bolumler.Bul("kullanim").Icerik = null; var t = o.OfType<Tablo>().First(x => x.Baslik.StartsWith("Programların kullanım")); foreach (var r in t.Satirlar) yaz("    " + string.Join(" | ", r.Select(x => x.M + " (" + x.S + ")").ToArray()));
                var c = t.Satirlar.FirstOrDefault(x => x[0].M == "Code.exe" || x[0].M.StartsWith("Visual")); Say(yaz, "uyku kırpıldı", c != null && Math.Abs((double)c[1].S - bek) < 3, c == null ? "satır yok" : c[1].M); Say(yaz, "kilit ekranı sayılmadı", !t.Satirlar.Any(x => x[0].M.Contains("LockApp"))); Say(yaz, "aynı program tek satır", t.Satirlar.Count(x => x[0].M.ToLowerInvariant().Contains("notepad")) == 1);
                var gr = o.OfType<Grafik>().First(); Say(yaz, "günlük toplam açık kalmayı aşmıyor", Enumerable.Range(0, gr.Deger.Count).All(k => { var gn = DateTime.Today.AddDays(-(gr.Deger.Count - 1 - k)); double v; g.Gunluk.TryGetValue(gn, out v); return gr.Deger[k] <= v + .02; }), string.Join("; ", gr.Ipucu.Where(x => !x.EndsWith("yok")).ToArray()));
            }
            finally { Srum.DenemeDb = null; try { Directory.Delete(d, true); } catch { } }
        }
        // KIOXIA EXCERIA SATA'dan yönetici izniyle okunan gerçek değerler
        public static void Smart(Action<string> yaz)
        {
            Func<int[][], byte[]> yap = l => { var b = new byte[512]; for (int i = 0; i < l.Length; i++) { int k = 2 + i * 12; b[k] = (byte)l[i][0]; b[k + 3] = b[k + 4] = (byte)l[i][1]; BitConverter.GetBytes(l[i][2]).CopyTo(b, k + 5); } return b; }; var d = new FizikselDisk { Model = "KIOXIA-EXCERIA SATA SSD", Tur = "SSD" }; Diskler.SmartCoz(yap(new[] { new[] { 9, 100, 2795 }, new[] { 12, 100, 1563 }, new[] { 167, 100, 0 }, new[] { 168, 100, 0 }, new[] { 169, 100, 0 }, new[] { 173, 188, 0 }, new[] { 192, 100, 400 }, new[] { 194, 67, 33 }, new[] { 241, 100, 352416 } }), null, d);
            Say(yaz, "kioxia: ömür uydurulmadı", !d.Omur.HasValue && d.D == Durum.Iyi && d.Smart.First(x => x.Id == 169).Ad == "Bozuk blok sayısı" && d.AniKapanma == 400 && d.Sicaklik == 33); var s = new FizikselDisk { Model = "SPCC Solid State Disk", Tur = "SSD" }; Diskler.SmartCoz(yap(new[] { new[] { 169, 93, 93 } }), null, s); Say(yaz, "diğer markada 169 ömür", s.Omur == 93); s = new FizikselDisk { Model = "KINGSTON SA400S37", Tur = "SSD" }; Diskler.SmartCoz(yap(new[] { new[] { 231, 88, 88 } }), null, s); Say(yaz, "231 ömür", s.Omur == 88); s = new FizikselDisk { Model = "INTEL SSDSC2BB", Tur = "SSD" }; Diskler.SmartCoz(yap(new[] { new[] { 233, 97, 0 } }), null, s); Say(yaz, "233 ömür", s.Omur == 97);
        }
        // Yönetici izniyle: SMART, SRUM, Prefetch, herkese ait başlangıç kaydı
        public static void Yonetici(Action<string> yaz, string kl)
        {
            yaz("yönetici: " + Y.Yonetici); foreach (string kod in new[] { "disk", "kullanim", "aggecmis", "baslangic" }) { var b = Bolumler.Bul(kod); b.Getir(true); yaz("  " + kod + " " + b.Ms + " ms, " + b.Icerik.Count + " öğe" + (b.Hata != null ? ", HATA " + b.Hata : "")); foreach (var t in b.Icerik.OfType<Tablo>()) yaz("    " + t.Baslik + ": " + t.Satirlar.Count + " satır"); }
            foreach (var d in Veri.Disk.D) yaz("  disk " + d.No + " " + d.Tur + " smart=" + d.SmartOkundu + " sıcaklık=" + d.Sicaklik + " ömür=" + d.Omur); if (Y.Yonetici) { const string y = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32", ad = "PCR deneme"; var x = new Gecmis.Baslangic { Ad = ad, Anahtar = ad, Alt = "Run32", Kul = false }; try { Gecmis.BaslangicAyarla(x, false); var k = Y.Reg(y, ad) as byte[]; Say(yaz, "herkese ait kayıt yazıldı", k != null && k[0] == 3); } finally { using (var m = Y.Kok(RegistryHive.LocalMachine)) using (var r = m.OpenSubKey(y, true)) if (r != null) r.DeleteValue(ad, false); } Say(yaz, "herkese ait deneme kaydı silindi", Y.Reg(y, ad) == null); }
            foreach (bool g in new[] { false, true }) { var s = System.Diagnostics.Stopwatch.StartNew(); File.WriteAllText(Path.Combine(kl, g ? "rapor-gizli.html" : "rapor-acik.html"), Rapor.Html(g, true), new UTF8Encoding(true)); yaz("  rapor " + (g ? "gizli" : "açık") + " " + s.ElapsedMilliseconds + " ms"); }
        }
        public static void Sonuc(Action<string> yaz) { yaz("SONUÇ " + iyi + " tamam, " + kotu + " hata"); }
    }
}
