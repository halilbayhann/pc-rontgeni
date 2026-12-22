// Geçmiş: açma/kapama, USB, çökmeler, Wi-Fi, program kullanımı, son dosyalar, kurulumlar
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace PCRontgeni
{
    class Oturum { public bool SaatBelirsiz; public DateTime Bas, Son; public string Baslangic = "", Bitis = "", Kim = ""; public Durum D; public bool Suruyor; public TimeSpan Sure { get { return Son > Bas ? Son - Bas : TimeSpan.Zero; } } }
    class GucBilgi { public List<Oturum> L = new List<Oturum>(); public int Beklenmedik30, MaviEkran90; public DateTime? EnEski; public Dictionary<DateTime, double> Gunluk = new Dictionary<DateTime, double>(); }

    static class GucGecmisi
    {
        static DateTime? Son6008(OlayKaydi e)
        {
            var b = e.Ikili; if (b == null || b.Length < 16) return null;
            try { return new DateTime(BitConverter.ToUInt16(b, 0), BitConverter.ToUInt16(b, 2), BitConverter.ToUInt16(b, 6), BitConverter.ToUInt16(b, 8), BitConverter.ToUInt16(b, 10), BitConverter.ToUInt16(b, 12)); } catch { return null; }
        }
        public static GucBilgi Oku()
        {
            const string KG = "Microsoft-Windows-Kernel-General", KP = "Microsoft-Windows-Kernel-Power", KB = "Microsoft-Windows-Kernel-Boot";
            var ol = Olay.Oku("System", "*[System[(Provider[@Name='" + KG + "'] and (EventID=12 or EventID=13)) or (Provider[@Name='" + KP + "'] and (EventID=41 or EventID=42 or EventID=107 or EventID=506 or EventID=507)) or (Provider[@Name='EventLog'] and EventID=6008) or (Provider[@Name='User32'] and EventID=1074) or (Provider[@Name='" + KB + "'] and EventID=27) or (Provider[@Name='Microsoft-Windows-Power-Troubleshooter'] and EventID=1)]]", 30000);
            ol.Reverse();
            var r = new GucBilgi(); Oturum cur = null, bek = null; OlayKaydi k74 = null;
            if (ol.Count > 0) r.EnEski = ol[0].T;
            Action<OlayKaydi, string, Durum> kapat = (e, neden, d) => { if (cur == null) return; if (cur.SaatBelirsiz) cur.Bas = e.T; cur.Son = e.T; cur.Bitis = neden; cur.D = d; r.L.Add(cur); cur = null; };
            foreach (var e in ol)
            {
                if (e.Kaynak == KG && e.Id == 12)
                {
                    bek = null;
                    if (cur != null) { cur.Son = cur.Bas; cur.Bitis = "Beklenmedik kapanma"; cur.D = Durum.Uyari; r.L.Add(cur); bek = cur; }
                    cur = new Oturum { Bas = e.T, Baslangic = "Açılış" };
                }
                else if (e.Kaynak == KG && e.Id == 13)
                {
                    string n = "Kapatıldı", kim = "";
                    if (k74 != null && (e.T - k74.T).TotalMinutes < 15)
                    {
                        string p = Path.GetFileName(Regex.Replace(k74.V("param1"), @"\s*\([^)]*\)\s*$", "")).ToLowerInvariant(), tur = k74.V("param5").ToLower(Y.TR);
                        n = tur.Contains("yeniden") || tur.Contains("restart") ? "Yeniden başlatıldı" : "Kapatıldı";
                        if (p == "trustedinstaller.exe" || p == "mousocoreworker.exe" || p == "usoclient.exe" || p == "usocoreworker.exe" || p == "svchost.exe") n += " (Windows güncellemesi)"; else if (p != "runtimebroker.exe" && p != "explorer.exe" && p != "startmenuexperiencehost.exe" && p != "winlogon.exe" && p != "shutdown.exe" && p != "") n += " (" + p + ")";
                        kim = k74.V("param7").Split('\\').Last();
                    }
                    if (cur != null) cur.Kim = kim; kapat(e, n, Durum.Yok); k74 = null;
                }
                else if (e.Kaynak == KP && e.Id == 42)
                {
                    bool kapama = k74 != null && (e.T - k74.T).TotalMinutes < 5; string h = e.V("TargetState");
                    kapat(e, kapama ? "Kapatıldı (hızlı başlatma)" : h == "5" ? "Hazırda bekletme" : "Uyku", Durum.Yok); k74 = null;
                }
                else if (e.Kaynak == KP && e.Id == 506) kapat(e, "Ekran kapandı (modern uyku)", Durum.Yok);
                else if (e.Kaynak == KP && (e.Id == 107 || e.Id == 507)) { if (cur == null) cur = new Oturum { Bas = e.T, Baslangic = "Uykudan uyandı", SaatBelirsiz = e.Id == 107 }; }
                else if (e.Kaynak == "Microsoft-Windows-Power-Troubleshooter")
                {
                    // 107 olayı uyku öncesinin saatini taşır; gerçek uyanma saati burada
                    DateTime uy; if (!DateTime.TryParse(e.V("WakeTime"), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out uy)) uy = e.T.ToUniversalTime(); uy = uy.ToLocalTime();
                    if (cur == null) cur = new Oturum { Bas = uy, Baslangic = "Uykudan uyandı" }; else if (cur.SaatBelirsiz) { if (uy > cur.Bas) cur.Bas = uy; cur.SaatBelirsiz = false; }
                }
                else if (e.Kaynak == KB && e.Id == 27)
                {
                    string t = e.V("BootType"); bool hiz = t == "1" || t == "0x1", hib = t == "2" || t == "0x2";
                    if (cur == null && (hiz || hib)) cur = new Oturum { Bas = e.T, SaatBelirsiz = true, Baslangic = hiz ? "Açılış (hızlı başlatma)" : "Hazırda bekletmeden döndü" };
                }
                else if (e.Kaynak == "User32") k74 = e;
                else if (e.Kaynak == "EventLog" && bek != null)
                {
                    var s = Son6008(e); if (s.HasValue && s.Value > bek.Bas && s.Value <= e.T) bek.Son = s.Value;
                }
                else if (e.Kaynak == KP && e.Id == 41)
                {
                    string kod = e.V("BugcheckCode"), dug = e.V("PowerButtonTimestamp"); bool mavi = kod != "" && kod != "0" && kod != "0x0";
                    if (mavi && e.T > DateTime.Now.AddDays(-90)) r.MaviEkran90++; if (e.T > DateTime.Now.AddDays(-30)) r.Beklenmedik30++;
                    if (bek != null) { bek.Bitis = mavi ? "Mavi ekran" : dug != "" && dug != "0" ? "Güç düğmesine uzun basıldı" : "Beklenmedik kapanma (elektrik / donma)"; bek.D = mavi ? Durum.Kotu : Durum.Uyari; }
                }
            }
            if (cur != null) { cur.Son = DateTime.Now; cur.Suruyor = true; cur.Bitis = "Şu an açık"; cur.D = Durum.Iyi; r.L.Add(cur); }
            r.L = r.L.OrderByDescending(x => x.Bas).ToList();
            foreach (var o in r.L)
            {
                var a = o.Bas; while (a < o.Son) { var ge = a.Date.AddDays(1); var b = ge < o.Son ? ge : o.Son; double v; r.Gunluk.TryGetValue(a.Date, out v); r.Gunluk[a.Date] = v + (b - a).TotalHours; a = b; }
            }
            return r;
        }

        public static List<object> Bolum()
        {
            var r = Veri.Guc.D; var l = new List<object>();
            if (r.L.Count == 0) { l.Add(new Not { Metin = "Açılış ve kapanış kayıtları bulunamadı. Sistem günlüğü silinmiş olabilir.", D = Durum.Uyari }); return l; }
            double top = r.L.Sum(x => x.Sure.TotalHours); int gun = r.Gunluk.Count; var en = r.L.OrderByDescending(x => x.Sure).First(); var cur = r.L.FirstOrDefault(x => x.Suruyor);
            double son7 = r.Gunluk.Where(x => x.Key > DateTime.Today.AddDays(-7)).Sum(x => x.Value), son30 = r.Gunluk.Where(x => x.Key > DateTime.Today.AddDays(-30)).Sum(x => x.Value);
            var k = new Kart("Kullanım özeti", r.EnEski.Value.ToString("dd.MM.yyyy") + " tarihinden beri");
            k.Ekle("Toplam açık kalma", top.ToString("N0", Y.TR) + " saat").Ekle("Son 7 gün", son7.ToString("N1", Y.TR) + " saat").Ekle("Son 30 gün", son30.ToString("N1", Y.TR) + " saat").Ekle("Açıldığı gün sayısı", gun).Ekle("Açıldığı günlerin ortalaması", (top / Math.Max(1, gun)).ToString("N1", Y.TR) + " saat").Ekle("En uzun kesintisiz açık kalma", Y.Sure(en.Sure) + " (" + en.Bas.ToString("dd.MM.yyyy") + ")");
            if (cur != null) k.Ekle("Şu anki açılış", Y.Tarih(cur.Bas) + ", " + Y.Sure(cur.Sure)); l.Add(k);
            int bk = r.L.Count(x => x.D == Durum.Uyari || x.D == Durum.Kotu);
            var k2 = new Kart("Açılış ve kapanışlar"); k2.Ekle("Açılış", r.L.Count(x => x.Baslangic.StartsWith("Açılış"))).Ekle("Uykudan uyanma", r.L.Count(x => x.Baslangic.StartsWith("Uykudan"))).Ekle("Normal kapanış", r.L.Count(x => x.Bitis.StartsWith("Kapatıldı"))).Ekle("Yeniden başlatma", r.L.Count(x => x.Bitis.StartsWith("Yeniden")));
            k2.Ekle("Beklenmedik kapanma", bk, bk > 0 ? Durum.Uyari : Durum.Iyi).Ekle("Bunun son 30 günde olanı", r.Beklenmedik30, r.Beklenmedik30 > 0 ? Durum.Uyari : Durum.Iyi).Ekle("Mavi ekran", r.L.Count(x => x.D == Durum.Kotu), r.L.Any(x => x.D == Durum.Kotu) ? Durum.Kotu : Durum.Iyi); l.Add(k2);
            var g = new Grafik { Baslik = "Günde kaç saat açıktı", Aciklama = "Son 60 gün. Uykuda geçen süre sayılmaz.", Birim = " sa" };
            for (int i = 59; i >= 0; i--) { var d = DateTime.Today.AddDays(-i); double v; r.Gunluk.TryGetValue(d, out v); g.Etiket.Add(d.ToString("dd.MM")); g.Deger.Add(Math.Round(v, 2)); g.Ipucu.Add(d.ToString("d MMMM dddd", Y.TR) + ": " + (v > 0 ? Y.Sure(TimeSpan.FromHours(v)) : "kapalı")); } l.Add(g);
            var s = new Grafik { Baslik = "Hangi saatlerde açıktı", Aciklama = "Her satır bir gün, soldan sağa 00–24. Turuncu bitiş: beklenmedik kapanma.", Tur = "serit", Gun = 30 };
            foreach (var o in r.L.Where(x => x.Son > DateTime.Today.AddDays(-30))) s.Araliklar.Add(new Aralik { Bas = o.Bas, Son = o.Son, D = o.D, Ipucu = Y.Tarih(o.Bas) + " – " + (o.Suruyor ? "şimdi" : o.Son.ToString("HH:mm")) + " (" + Y.Sure(o.Sure) + "), " + o.Bitis }); l.Add(s);
            var t = new Tablo("Tüm açılışlar", "Başlangıç", "Nasıl başladı", "Bitiş", "Nasıl bitti", "Süre", "Kullanıcı").Genislik(1.5, 1.8, 1.5, 2.8, 1.1, 1.4);
            foreach (var o in r.L) t.Ekle(Hucre.Tarih(o.Bas), o.Baslangic, o.Suruyor ? new Hucre { M = "", S = long.MaxValue } : Hucre.Tarih(o.Son), Hucre.Dr(o.Bitis, o.D), Hucre.Sure(o.Sure), Hucre.Gizli(o.Kim)); l.Add(t);
            return l;
        }
    }

    // ---------------------------------------------------------------- hatalar
    class HataGrubu { public string Tur = "", Ad = "", Aciklama = "", Oneri = ""; public int Sayi, Son30; public DateTime Ilk, Son; public Durum D; public bool Donanim; }

    static class Hatalar
    {
        static readonly Dictionary<uint, string> Kodlar = new Dictionary<uint, string> {
            {0x0A,"IRQL_NOT_LESS_OR_EQUAL: genelde sürücü"},{0x1A,"MEMORY_MANAGEMENT: bellek (RAM) sorunu olabilir"},{0x1E,"KMODE_EXCEPTION_NOT_HANDLED: sürücü"},{0x24,"NTFS_FILE_SYSTEM: disk ya da dosya sistemi"},{0x3B,"SYSTEM_SERVICE_EXCEPTION: sürücü ya da ekran kartı"},{0x50,"PAGE_FAULT_IN_NONPAGED_AREA: RAM ya da sürücü"},
            {0x7A,"KERNEL_DATA_INPAGE_ERROR: disk okuma hatası"},{0x7B,"INACCESSIBLE_BOOT_DEVICE: açılış diski bulunamadı"},{0x7E,"SYSTEM_THREAD_EXCEPTION: sürücü"},{0x9F,"DRIVER_POWER_STATE_FAILURE: uyku/uyanma sırasında sürücü"},{0xA0,"INTERNAL_POWER_ERROR: güç yönetimi"},{0xC2,"BAD_POOL_CALLER: sürücü"},{0xC4,"DRIVER_VERIFIER: sürücü"},
            {0xD1,"DRIVER_IRQL_NOT_LESS_OR_EQUAL: sürücü (çoğunlukla ağ)"},{0xEF,"CRITICAL_PROCESS_DIED: sistem dosyası ya da disk"},{0xF4,"CRITICAL_OBJECT_TERMINATION: disk ya da sistem"},{0x101,"CLOCK_WATCHDOG_TIMEOUT: işlemci / aşırı hızlandırma"},{0x116,"VIDEO_TDR_FAILURE: ekran kartı sürücüsü"},{0x119,"VIDEO_SCHEDULER: ekran kartı"},{0x124,"WHEA_UNCORRECTABLE_ERROR: donanım hatası (işlemci, RAM, ısı, güç)"},
            {0x133,"DPC_WATCHDOG_VIOLATION: sürücü ya da SSD bellenimi"},{0x139,"KERNEL_SECURITY_CHECK_FAILURE: sürücü ya da RAM"},{0x154,"UNEXPECTED_STORE_EXCEPTION: disk / SSD"},{0x19,"BAD_POOL_HEADER: sürücü ya da RAM"},{0xBE,"READONLY_MEMORY_WRITE: sürücü"},{0x109,"CRITICAL_STRUCTURE_CORRUPTION: RAM ya da sürücü"},{0x1CA,"SYNTHETIC_WATCHDOG_TIMEOUT"},{0xE2,"MANUALLY_INITIATED_CRASH: elle başlatılmış"}};
        static void Ek(Dictionary<string, HataGrubu> d, string anahtar, DateTime t, Func<HataGrubu> yap)
        {
            HataGrubu g; if (!d.TryGetValue(anahtar, out g)) { g = yap(); g.Ilk = g.Son = t; d[anahtar] = g; }
            g.Sayi++; if (t < g.Ilk) g.Ilk = t; if (t > g.Son) g.Son = t; if (t > DateTime.Now.AddDays(-30)) g.Son30++;
        }
        static string DiskAdi(string yol)
        {
            var m = Regex.Match(yol, @"Harddisk(\d+)\\"); if (!m.Success) return yol; int n = int.Parse(m.Groups[1].Value);
            var d = Veri.Disk.D.FirstOrDefault(x => x.No == n); return "Disk " + n + (d != null ? " (şu an bu sırada: " + d.Model + ")" : " (şu an takılı değil)");
        }
        public static List<HataGrubu> Oku()
        {
            var d = new Dictionary<string, HataGrubu>();
            foreach (var e in Olay.Oku("System", "*[System[(Provider[@Name='disk'] and (EventID=7 or EventID=11 or EventID=51 or EventID=52 or EventID=153 or EventID=154)) or (Provider[@Name='Ntfs'] and EventID=55) or (Provider[@Name='Microsoft-Windows-Ntfs'] and EventID=55) or Provider[@Name='Microsoft-Windows-WHEA-Logger'] or (Provider[@Name='Microsoft-Windows-WER-SystemErrorReporting'] and EventID=1001) or (Provider[@Name='Display'] and EventID=4101) or (Provider[@Name='Microsoft-Windows-Resource-Exhaustion-Detector'] and EventID=2004)]]", 25000))
            {
                var o = e;
                if (o.Kaynak == "disk")
                {
                    string ay = DiskAdi(o.V(0)); bool yok = ay.Contains("takılı değil");
                    Ek(d, "disk" + o.Id + o.V(0).Split('\\').Skip(2).FirstOrDefault(), o.T, () => new HataGrubu { Tur = "Disk", Ad = ay, Donanim = true, D = yok ? Durum.Bilgi : o.Id == 7 || o.Id == 52 ? Durum.Kotu : Durum.Uyari,
                        Aciklama = o.Id == 7 ? "Diskte bozuk blok bulundu" : o.Id == 11 ? "Denetleyici hatası" : o.Id == 51 ? "Diske erişirken hata (sayfalama)" : o.Id == 52 ? "Disk arızalanacağını bildiriyor" : o.Id == 153 ? "Disk işlemi gecikti, yeniden denendi" : "Disk işlemi donanım hatası verdi",
                        Oneri = yok ? "Çıkarılmış bir USB disk. Güvenli çıkarılmadan çekilince de yazılır; sık oluyorsa o diskteki dosyaları yedekleyin." : "Önce verilerinizi yedekleyin, sonra disk sağlığına bakın. USB disk ise kabloyu ve portu değiştirin." });
                }
                else if (o.Kaynak.EndsWith("Ntfs")) Ek(d, "ntfs", o.T, () => new HataGrubu { Tur = "Disk", Ad = "Dosya sistemi bozulması", Donanim = true, D = Durum.Uyari, Aciklama = "Sürücüdeki dosya sistemi yapısı bozulmuş", Oneri = "Yönetici komut satırında chkdsk çalıştırın." });
                else if (o.Kaynak.EndsWith("WHEA-Logger")) { if (o.Id == 1 || o.Id == 5) continue; Ek(d, "whea" + o.Id, o.T, () => new HataGrubu { Tur = "Donanım", Ad = "Donanım hata bildirimi (WHEA " + o.Id + ")", Donanim = true, D = o.Id == 18 || o.Id == 20 ? Durum.Kotu : Durum.Uyari, Aciklama = o.Id == 17 || o.Id == 19 || o.Id == 47 ? "Düzeltilmiş donanım hatası" : "Ciddi donanım hatası", Oneri = "Isıya, RAM'e ve varsa hız aşırtmaya bakın. Windows Bellek Tanılama'yı çalıştırın." }); }
                else if (o.Kaynak.EndsWith("SystemErrorReporting"))
                {
                    var m = Regex.Match(string.Join(" ", o.P.ToArray()), @"0x([0-9a-fA-F]{8})"); uint kod = 0; if (m.Success) kod = Convert.ToUInt32(m.Groups[1].Value, 16) & 0x0FFFFFFF; string ac;
                    Ek(d, "bsod" + kod, o.T, () => new HataGrubu { Tur = "Mavi ekran", Ad = "Durdurma kodu 0x" + kod.ToString("X"), Donanim = true, D = Durum.Kotu, Aciklama = Kodlar.TryGetValue(kod, out ac) ? ac : "Bilinmeyen kod", Oneri = "Tekrarlıyorsa son kurulan sürücüyü geri alın, RAM ve disk testi yapın." });
                }
                else if (o.Kaynak == "Display") Ek(d, "tdr", o.T, () => new HataGrubu { Tur = "Ekran kartı", Ad = "Sürücü yanıt vermedi ve yeniden başladı", Donanim = true, D = Durum.Uyari, Aciklama = o.V(0), Oneri = "Ekran kartı sürücüsünü güncelleyin, ısınmaya bakın." });
                else Ek(d, "bellek", o.T, () => new HataGrubu { Tur = "Bellek", Ad = "Bellek yetersiz kaldı", Donanim = true, D = Durum.Uyari, Aciklama = "Windows kullanılabilir belleğin tükendiğini bildirdi", Oneri = "Açık program sayısını azaltın ya da RAM ekleyin." });
            }
            foreach (var e in Olay.Oku("Application", "*[System[(Provider[@Name='Application Error'] and EventID=1000) or (Provider[@Name='Application Hang'] and EventID=1002)]]", 8000))
            {
                var o = e; bool don = o.Id == 1002; string ad = o.V(0); if (ad == "" || ad == "bad_module_info") continue;
                Ek(d, (don ? "h" : "c") + ad.ToLowerInvariant(), o.T, () => new HataGrubu { Tur = don ? "Program dondu" : "Program çöktü", Ad = ad, D = Durum.Yok, Aciklama = don ? "Sürüm " + o.V(1) + ", yanıt vermeyi kesti" : "Sürüm " + o.V(1) + (o.V(3) != "" ? ", hatalı modül " + o.V(3) : "") });
            }
            return d.Values.OrderByDescending(x => x.Son).ToList();
        }
        public static List<object> Bolum()
        {
            var h = Veri.Hata.D; var l = new List<object>();
            var t = new Tablo("Donanım ve sistem hataları", "Son görülme", "Tür", "Nerede", "Ne oldu", "Sayı", "Son 30 gün", "İlk görülme", "Ne yapmalı") { Bos = "Günlüklerde donanım hatası ya da mavi ekran yok." }.Genislik(1.4, 1, 2.4, 2.4, 0.7, 0.9, 1.4, 3);
            foreach (var x in h.Where(x => x.Donanim)) t.Ekle(Hucre.Tarih(x.Son), Hucre.Dr(x.Tur, x.D), x.Ad, x.Aciklama, x.Sayi, x.Son30, Hucre.Tarih(x.Ilk), x.Oneri); l.Add(t);
            var p = new Tablo("Çöken ve donan programlar", "Program", "Ne oldu", "Sayı", "Son 30 gün", "Son görülme", "Ayrıntı") { Bos = "Çöken program kaydı yok." }.Genislik(2.4, 1.3, 0.7, 0.9, 1.4, 3.4);
            foreach (var x in h.Where(x => !x.Donanim).OrderByDescending(x => x.Sayi)) p.Ekle(x.Ad, x.Tur, x.Sayi, x.Son30, Hucre.Tarih(x.Son), x.Aciklama); l.Add(p);
            return l;
        }
    }

    static class Gecmis
    {
        // ------------------------------------------------------------ USB
        public static List<object> UsbBolum()
        {
            var l = new List<object>(); var u = Veri.Usb.D; var dis = u.Where(x => !x.Dahili).ToList();
            var k = new Kart("Özet"); k.Ekle("Şu an takılı", dis.Count(x => x.Var)).Ekle("Bugüne kadar takılan farklı aygıt", dis.Select(x => x.Vid + x.Pid + x.Seri).Distinct().Count()).Ekle("USB bellek / disk", dis.Count(x => x.Tur == "USB bellek / disk")).Ekle("Telefon / tablet", dis.Count(x => x.Tur == "Telefon / tablet")); l.Add(k);
            var su = new Kart("Şu an takılı olanlar"); foreach (var x in dis.Where(x => x.Var)) su.Ekle(x.Ad, x.Tur + (x.SonTakma.HasValue ? ", " + Y.Once(x.SonTakma.Value) : "")); if (su.S.Count > 0) l.Add(su);
            Func<DateTime?, DateTime?, Hucre> cik = (ta, ci) => Hucre.Tarih(ci);
            var t = new Tablo("Takılan bütün USB aygıtları", "Aygıt", "Tür", "Marka", "Etiket / harf", "İlk takılma", "Son takılma", "Son çıkarılma", "Durum", "Seri numarası", "VID:PID") { Aciklama = "Windows'un aygıt kayıtlarından. Seri numarası olmayan aygıt (çoğu fare ve klavye) takıldığı her USB girişi için ayrı satır olur. Büyük Windows yükseltmeleri ilk takılma tarihini yükseltme gününe çekebilir." }.Genislik(2.8, 1.7, 1.4, 1.5, 1.5, 1.5, 1.5, 1.1, 1.8, 1.1);
            foreach (var x in u) t.Ekle(x.Ad, x.Tur + (x.Dahili ? " (dahili)" : ""), x.Marka, (x.Etiket + " " + x.Harf).Trim(), Hucre.Tarih(x.Ilk), Hucre.Tarih(x.SonTakma), x.Var ? null : cik(x.SonTakma, x.SonCikarma), x.Var ? Hucre.Dr("Takılı", Durum.Iyi) : new Hucre { M = "Takılı değil" }, Hucre.Gizli(x.Seri), x.Vid + ":" + x.Pid); l.Add(t);
            var o = Veri.Takma.D;
            var z = new Tablo("USB disk ve bellek günlüğü", "Zaman", "Olay", "Aygıt", "Kapasite", "Takılı kaldığı süre", "Seri numarası") { Aciklama = "Her takılıp çıkarılma ayrı satır. Bilgisayar açılırken takılı olan bellek de \"Takıldı\" yazar.", Bos = "Windows bu bilgisayarda takma / çıkarma günlüğü tutmamış (Windows 10'dan eski olabilir)." }.Genislik(1.4, 1, 3, 1, 1.4, 2);
            foreach (var x in o) z.Ekle(Hucre.Tarih(x.T), Hucre.Dr(x.Takma ? "Takıldı" : "Çıkarıldı", x.Takma ? Durum.Iyi : Durum.Yok), x.Ad, x.Boyut > 0 ? new Hucre { M = Y.SatisBoyut(x.Boyut), S = x.Boyut } : null, Hucre.Sure(x.Kaldi), Hucre.Gizli(x.Seri)); l.Add(z);
            var bt = Veri.Aygit.D.Where(x => x.Id.StartsWith(@"BTHENUM\DEV_", StringComparison.OrdinalIgnoreCase) || x.Id.StartsWith(@"BTHLE\DEV_", StringComparison.OrdinalIgnoreCase)).ToList();
            var b = new Tablo("Eşleştirilen Bluetooth aygıtları", "Aygıt", "İlk eşleşme", "Son bağlantı", "Adres") { Bos = "Bluetooth ile eşleştirilmiş aygıt yok." }.Genislik(3, 1.5, 1.5, 1.5);
            foreach (var x in bt.GroupBy(y => Regex.Match(y.Id, @"DEV_([0-9A-F]{12})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).Value.ToUpperInvariant()).Select(g => g.First())) { var m = Regex.Match(x.Id, @"DEV_([0-9A-F]{12})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); b.Ekle(x.GorunenAd, Hucre.Tarih(x.IlkKurulum), Hucre.Tarih(x.SonTakma), Hucre.Gizli(m.Success ? Regex.Replace(m.Groups[1].Value.ToUpperInvariant(), "(..)(?!$)", "$1:") : "")); } l.Add(b);
            string f = Path.Combine(Y.VeriKlasoru, "aygit_gunlugu.tsv");
            if (File.Exists(f))
            {
                var n = new Tablo("PC Röntgeni nöbet kayıtları", "Zaman", "Olay", "Aygıt", "Tür") { Aciklama = "Bu program açıkken (ya da arka planda nöbetteyken) gördüğü her takma ve çıkarma." }.Genislik(1.4, 1, 3.4, 2);
                foreach (var s in File.ReadAllLines(f, Encoding.UTF8).Reverse().Take(3000)) { var a = s.Split('\t'); DateTime dt; if (a.Length < 4 || !DateTime.TryParseExact(a[0], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)) continue; n.Ekle(Hucre.Tarih(dt), Hucre.Dr(a[1], a[1] == "Takıldı" ? Durum.Iyi : Durum.Yok), a[2], a[3]); }
                l.Add(n);
            }
            return l;
        }

        // ------------------------------------------------------------ Wi-Fi ve ağ
        public static List<object> AgBolum()
        {
            var l = new List<object>(); var o = Olay.Oku("Microsoft-Windows-WLAN-AutoConfig/Operational", "*[System[EventID=8001 or EventID=8003]]", 8000); o.Reverse();
            var ot = new List<Tuple<string, DateTime, DateTime?, string>>(); string ad = null; DateTime bas = DateTime.MinValue;
            foreach (var e in o)
            {
                if (e.Id == 8001) { if (ad != null) ot.Add(Tuple.Create(ad, bas, (DateTime?)null, "Kayıt eksik (kapanma / uyku)")); ad = e.V("SSID"); bas = e.T; }
                else if (ad != null) { ot.Add(Tuple.Create(ad, bas, (DateTime?)e.T, e.V("Reason"))); ad = null; }
            }
            if (ad != null) ot.Add(Tuple.Create(ad, bas, (DateTime?)DateTime.Now, "Şu an bağlı")); ot.Reverse();
            var t = new Tablo("Bağlanılan Wi-Fi ağları", "Ağ", "Bağlantı sayısı", "Bilinen toplam süre", "İlk", "Son") { Bos = "Wi-Fi kaydı yok." }.Genislik(3, 1.2, 1.5, 1.5, 1.5);
            foreach (var g in ot.GroupBy(x => x.Item1).OrderByDescending(x => x.Max(y => y.Item2))) t.Ekle(Hucre.Gizli(g.Key), g.Count(), Hucre.Sure(TimeSpan.FromSeconds(g.Where(x => x.Item3.HasValue).Sum(x => (x.Item3.Value - x.Item2).TotalSeconds))), Hucre.Tarih(g.Min(x => x.Item2)), Hucre.Tarih(g.Max(x => x.Item2))); l.Add(t);
            var z = new Tablo("Wi-Fi bağlantı günlüğü", "Bağlandı", "Koptu", "Ağ", "Süre", "Neden").Genislik(1.5, 1.5, 2.5, 1.1, 4);
            foreach (var x in ot) z.Ekle(Hucre.Tarih(x.Item2), x.Item4 == "Şu an bağlı" ? null : Hucre.Tarih(x.Item3), Hucre.Gizli(x.Item1), x.Item3.HasValue ? Hucre.Sure(x.Item3.Value - x.Item2) : null, x.Item4); if (ot.Count > 0) l.Add(z);
            var p = new Tablo("Bütün ağlar (kablolu, VPN, telefon paylaşımı dahil)", "Ağ", "Bağlantı sayısı", "İlk", "Son") { Bos = "Ağ kaydı yok." }.Genislik(3, 1.2, 1.5, 1.5);
            foreach (var g in Olay.Oku("Microsoft-Windows-NetworkProfile/Operational", "*[System[EventID=10000]]", 8000).Where(x => x.V("Name") != "" && !Regex.IsMatch(x.V("Name"), @"^(Tanımlanıyor|Identifying)")).GroupBy(x => x.V("Name")).OrderByDescending(x => x.Max(y => y.T))) p.Ekle(Hucre.Gizli(g.Key), g.Count(), Hucre.Tarih(g.Min(x => x.T)), Hucre.Tarih(g.Max(x => x.T))); l.Add(p);
            return l;
        }

        // ------------------------------------------------------------ son dosyalar
        public static List<object> DosyaBolum()
        {
            var t = new Tablo("Son açılan dosya ve klasörler", "Son açılma", "Ad", "Tür", "Yer") { Aciklama = "Windows'un \"Son kullanılanlar\" listesinden; gizli tutulan ya da temizlenmiş kayıtlar görünmez.", Bos = "Kayıt yok. Windows'ta \"son açılan öğeleri göster\" ayarı kapalı olabilir." }.Genislik(1.3, 3.5, 1, 5);
            var d = new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.Recent)); dynamic sh = null;
            try { sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); } catch { }
            if (d.Exists) foreach (var f in d.GetFiles("*.lnk").OrderByDescending(x => x.LastWriteTime).Take(400))
                {
                    string hedef = ""; try { if (sh != null) hedef = (string)sh.CreateShortcut(f.FullName).TargetPath; } catch { }
                    string ad = Path.GetFileNameWithoutExtension(f.Name); if (hedef == "" && (ad.StartsWith("ms-") || ad.Contains("http"))) continue;
                    string uz = hedef != "" ? Path.GetExtension(hedef).TrimStart('.').ToLowerInvariant() : Path.GetExtension(ad).TrimStart('.').ToLowerInvariant();
                    t.Ekle(Hucre.Tarih(f.LastWriteTime), hedef != "" ? Path.GetFileName(hedef.TrimEnd('\\')) == "" ? hedef : Path.GetFileName(hedef.TrimEnd('\\')) : ad, uz.Length > 8 || uz == "" ? "klasör" : uz, Hucre.Gizli(hedef != "" ? Path.GetDirectoryName(hedef) ?? hedef : ""));
                }
            return new List<object> { t };
        }

        // ------------------------------------------------------------ programlar
        public class Program_ { public string Ad, Surum, Yayinci; public DateTime? Tarih; public double Boyut; public string Kapsam; }
        public static List<Program_> Programlar()
        {
            var l = new List<Program_>(); const string yol = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
            Action<RegistryKey, string, string> oku = (kok, y, kapsam) =>
            {
                using (var k = kok.OpenSubKey(y)) if (k != null) foreach (string a in k.GetSubKeyNames()) try
                            {
                                using (var p = k.OpenSubKey(a))
                                {
                                    string ad = Y.Temiz(Convert.ToString(p.GetValue("DisplayName"))); if (ad == "" || Convert.ToString(p.GetValue("SystemComponent")) == "1" || p.GetValue("ParentKeyName") != null) continue;
                                    DateTime d; string ts = Convert.ToString(p.GetValue("InstallDate")); DateTime? t = DateTime.TryParseExact(ts, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : (DateTime?)null; double b = 0; try { b = Convert.ToDouble(p.GetValue("EstimatedSize") ?? 0) * 1024; } catch { }
                                    l.Add(new Program_ { Ad = ad, Surum = Y.Temiz(Convert.ToString(p.GetValue("DisplayVersion"))), Yayinci = Y.Temiz(Convert.ToString(p.GetValue("Publisher"))), Tarih = t, Boyut = b, Kapsam = kapsam });
                                }
                            }
                            catch { }
            };
            try { using (var m = Y.Kok(RegistryHive.LocalMachine)) { oku(m, yol, "Herkes"); if (Environment.Is64BitOperatingSystem) oku(m, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall", "Herkes (32 bit)"); } } catch (Exception e) { Y.Gunluk("programlar", e); }
            try { using (var u = Y.Kok(RegistryHive.CurrentUser)) oku(u, yol, "Yalnız bu kullanıcı"); } catch (Exception e) { Y.Gunluk("programlar", e); }
            return l.GroupBy(x => x.Ad + "|" + x.Surum).Select(g => g.First()).OrderBy(x => x.Ad, StringComparer.CurrentCulture).ToList();
        }
        public static List<object> ProgramBolum()
        {
            var p = Programlar(); var t = new Tablo("Yüklü programlar (" + p.Count + ")", "Program", "Sürüm", "Yayıncı", "Kurulum", "Boyut", "Kapsam").Genislik(3.6, 1.5, 2.4, 1.1, 1, 1.4);
            foreach (var x in p) t.Ekle(x.Ad, x.Surum, x.Yayinci, Hucre.Gun(x.Tarih), Hucre.Boyut(x.Boyut), x.Kapsam);
            return new List<object> { new Not { Metin = "Program kaldırmak için Windows'un kendi ekranını kullanın.", Dugme = "Programlar ve Özellikler", Eylem = "ac:appwiz.cpl" }, t };
        }
        // Kopyalar: aynı ad ve komutla başka yerde de kayıtlı olanlar (örn. hem bu kullanıcıda hem herkeste); birlikte açılıp kapanır
        public class Baslangic { public string Ad, Komut, Yer, Alt, Anahtar, Exe; public bool Acik = true, Kul; public List<Baslangic> Kopyalar = new List<Baslangic>(); }
        // StartupApproved kaydı Windows 8 ile geldi; Windows 7 onu okumaz
        public static bool BaslangicDegisebilir { get { return Y.Yapi >= 9200; } }
        const string ONAY = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";
        // Görev Yöneticisi'nin kullandığı kayıt: ilk bayt çiftse açık, tekse kapalı; ardından kapatılma zamanı
        public static byte[] OnayBayt(byte[] eski, bool ac) { var b = new byte[12]; b[0] = (byte)((eski != null && eski.Length > 0 ? eski[0] & 0xFE : 2) | (ac ? 0 : 1)); if (!ac) BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()).CopyTo(b, 4); return b; }
        public static void BaslangicAyarla(Baslangic x, bool ac) { foreach (var y in new[] { x }.Concat(x.Kopyalar)) { using (var k = Y.Kok(y.Kul ? RegistryHive.CurrentUser : RegistryHive.LocalMachine)) using (var r = k.CreateSubKey(ONAY + y.Alt)) r.SetValue(y.Anahtar, OnayBayt(r.GetValue(y.Anahtar) as byte[], ac), RegistryValueKind.Binary); y.Acik = ac; } }
        // Başlangıç klasöründeki kısayolun gösterdiği program
        public static string KisayolHedefi(string lnk) { try { dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); return (string)sh.CreateShortcut(lnk).TargetPath ?? ""; } catch { return ""; } }
        public static string ExeBul(string komut) { var m = Regex.Match(Environment.ExpandEnvironmentVariables(komut ?? ""), "^\\s*\"([^\"]+)\"|^\\s*(.+?\\.exe)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); return m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value; }
        static bool Onay(string alt, string ad, bool kul) { var b = Y.Reg(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\" + alt, ad, kul) as byte[]; return b == null || b.Length == 0 || (b[0] & 1) == 0; }
        public static List<Baslangic> Baslangiclar()
        {
            var l = new List<Baslangic>(); const string run = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
            Action<RegistryHive, string, string, string> oku = (h, yol, alt, yer) => { try { using (var k = Y.Kok(h)) using (var r = k.OpenSubKey(yol)) if (r != null) foreach (string a in r.GetValueNames()) if (a != "") l.Add(new Baslangic { Ad = a, Komut = Convert.ToString(r.GetValue(a)), Yer = yer, Alt = alt, Anahtar = a, Kul = h == RegistryHive.CurrentUser, Acik = Onay(alt, a, h == RegistryHive.CurrentUser) }); } catch (Exception e) { Y.Gunluk("başlangıç", e); } };
            oku(RegistryHive.CurrentUser, run, "Run", "Bu kullanıcı"); oku(RegistryHive.LocalMachine, run, "Run", "Herkes"); oku(RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "Run32", "Herkes (32 bit)");
            foreach (var s in new[] { Tuple.Create(Environment.SpecialFolder.Startup, true), Tuple.Create(Environment.SpecialFolder.CommonStartup, false) }) try { string d = Environment.GetFolderPath(s.Item1); if (Directory.Exists(d)) foreach (string f in Directory.GetFiles(d)) if (!f.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase)) l.Add(new Baslangic { Ad = Path.GetFileNameWithoutExtension(f), Komut = f, Yer = "Başlangıç klasörü", Alt = "StartupFolder", Anahtar = Path.GetFileName(f), Kul = s.Item2, Acik = Onay("StartupFolder", Path.GetFileName(f), s.Item2) }); } catch { }
            return l.GroupBy(x => x.Ad + "\n" + x.Komut, StringComparer.OrdinalIgnoreCase).Select(g => { var f = g.First(); f.Kopyalar = g.Skip(1).ToList(); if (f.Kopyalar.Count > 0) { f.Acik = g.Any(x => x.Acik); f.Kul = g.All(x => x.Kul); f.Yer = string.Join(" + ", g.Select(x => x.Yer).Distinct().ToArray()); } return f; }).OrderByDescending(x => x.Acik).ThenBy(x => x.Ad).ToList();
        }
        public static List<object> BaslangicBolum()
        {
            var l = new List<object>(); var b = Baslangiclar(); l.Add(new Not { Metin = "Açılışı hızlandırmak için gereksizleri Hızlandır sayfasından kapatabilirsiniz.", Dugme = "Hızlandır", Eylem = "bolum:hizlandir" });
            var t = new Tablo("Windows ile açılan programlar", "Ad", "Durum", "Kapsam", "Komut").Genislik(2, 0.9, 1.4, 6); foreach (var x in b) t.Ekle(x.Ad, Hucre.Dr(x.Acik ? "Açık" : "Kapalı", x.Acik ? Durum.Iyi : Durum.Yok), x.Yer, Hucre.Gizli(x.Komut)); l.Add(t);
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows).ToLowerInvariant(); var h = new Tablo("Microsoft dışı hizmetler", "Hizmet", "Durum", "Başlatma", "Dosya") { Aciklama = "Arka planda çalışan, Windows klasörü dışından gelen hizmetler." }.Genislik(3, 1, 1.2, 5);
            foreach (var w in Y.Wmi("SELECT DisplayName,State,StartMode,PathName FROM Win32_Service").Where(x => x.S("PathName") != "" && !x.S("PathName").ToLowerInvariant().Trim('"').StartsWith(win) && !MicrosoftMu(x.S("PathName"))).OrderBy(x => x.S("DisplayName"))) { string m = w.S("StartMode"); h.Ekle(w.S("DisplayName"), w.S("State") == "Running" ? Hucre.Dr("Çalışıyor", Durum.Iyi) : new Hucre { M = "Durmuş" }, m == "Auto" ? "Otomatik" : m == "Manual" ? "Elle" : m == "Disabled" ? "Kapalı" : m, Hucre.Gizli(w.S("PathName"))); } l.Add(h);
            return l;
        }
        static bool MicrosoftMu(string komut)
        {
            var m = Regex.Match(komut, "^\"([^\"]+)\"|^(.+?\\.exe)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); string f = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
            try { return File.Exists(f) && (FileVersionInfo.GetVersionInfo(f).CompanyName ?? "").StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase); } catch { return false; }
        }
        public static DateTime? SonGuncelleme;
        public static List<object> KurulumBolum()
        {
            var l = new List<object>(); var t = new Tablo("Windows güncelleme geçmişi", "Tarih", "Güncelleme", "Sonuç") { Bos = "Güncelleme geçmişi okunamadı." }.Genislik(1.3, 7, 1.2);
            try
            {
                dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.Session")); dynamic a = s.CreateUpdateSearcher(); int n = a.GetTotalHistoryCount(), tanim = 0; DateTime? sonTanim = null;
                if (n > 0) { dynamic h = a.QueryHistory(0, Math.Min(n, 400)); foreach (dynamic x in h) { DateTime d = ((DateTime)x.Date).ToLocalTime(); int r = (int)x.ResultCode; string ad = Y.Temiz((string)x.Title); if (d.Year < 2000) continue; if (ad.Contains("KB2267602")) { tanim++; if (!sonTanim.HasValue || d > sonTanim) sonTanim = d; continue; } if (r == 2 && (!SonGuncelleme.HasValue || d > SonGuncelleme)) SonGuncelleme = d; t.Ekle(Hucre.Tarih(d), ad, Hucre.Dr(r == 2 ? "Kuruldu" : r == 3 ? "Uyarıyla kuruldu" : r == 4 ? "Başarısız" : r == 5 ? "İptal" : "Sürüyor", r == 2 ? Durum.Iyi : r == 4 ? Durum.Uyari : Durum.Yok)); } if (tanim > 0) t.Aciklama = "Günlük Defender virüs tanımları listelenmedi (" + tanim + " kayıt, sonuncusu " + Y.Tarih(sonTanim.Value) + ")."; }
            }
            catch (Exception e) { Y.Gunluk("güncelleme geçmişi", e); }
            var p = new Tablo("Program kurulumları (tarihe göre)", "Kurulum", "Program", "Yayıncı", "Boyut").Genislik(1.2, 5, 3, 1.2); foreach (var x in Programlar().Where(x => x.Tarih.HasValue).OrderByDescending(x => x.Tarih)) p.Ekle(Hucre.Gun(x.Tarih), x.Ad, x.Yayinci, Hucre.Boyut(x.Boyut));
            l.Add(p); l.Add(t); return l;
        }

        // ------------------------------------------------------------ program kullanımı
        static Dictionary<string, string> harita;
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int QueryDosDevice(string a, StringBuilder b, int n);
        public static string YolCoz(string y)
        {
            if (harita == null) { var h = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (string d in Environment.GetLogicalDrives()) { var sb = new StringBuilder(512); if (QueryDosDevice(d.Substring(0, 2), sb, 512) > 0) h[sb.ToString()] = d.Substring(0, 2); } harita = h; }
            var m = Regex.Match(y, @"^(\\Device\\HarddiskVolume\d+)(\\.*)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); string hf; return m.Success && harita.TryGetValue(m.Groups[1].Value, out hf) ? hf + m.Groups[2].Value : y;
        }
        static readonly Dictionary<string, string> adBellek = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public static string UygulamaAdi(string ham) { lock (adBellek) return UygulamaAdiBul(ham); }
        static string UygulamaAdiBul(string ham)
        {
            string s; if (adBellek.TryGetValue(ham, out s)) return s; string y = YolCoz(ham.Trim()); s = y;
            if (y.StartsWith("!!")) { s = y.Split('!').Where(x => x != "").FirstOrDefault() ?? y; }
            else if (y.Contains("\\"))
            {
                string dosya = y; int sv = y.IndexOf(" [", StringComparison.Ordinal); if (sv > 0) dosya = y.Substring(0, sv); s = Path.GetFileName(dosya);
                try { if (File.Exists(dosya)) { string a = FileVersionInfo.GetVersionInfo(dosya).FileDescription; if (!string.IsNullOrWhiteSpace(a) && a.Trim().Length > 2) s = a.Trim() + " (" + s + ")"; } } catch { }
            }
            else if (y.Contains("_") && y.Contains(".")) { s = Regex.Replace(y.Split('!')[0].Split('_')[0], @"^(Microsoft|MicrosoftWindows|MicrosoftCorporationII)\.", ""); }
            adBellek[ham] = s; return s;
        }
        static string Rot13(string s) { var c = s.ToCharArray(); for (int i = 0; i < c.Length; i++) { if (c[i] >= 'a' && c[i] <= 'z') c[i] = (char)('a' + (c[i] - 'a' + 13) % 26); else if (c[i] >= 'A' && c[i] <= 'Z') c[i] = (char)('A' + (c[i] - 'A' + 13) % 26); } return new string(c); }

        public static List<object> KullanimBolum()
        {
            var l = new List<object>();
            if (Y.Yapi > 0 && Y.Yapi < 9200 && !Srum.DenemeVar) l.Add(new Not { Metin = "Bu Windows sürümü programların kullanım süresini ve internet harcamasını kaydetmiyor; bu kayıt Windows 8 ile geldi. Aşağıda yalnız Başlat menüsü sayaçları var." });
            else if (!Y.Yonetici && !Srum.DenemeVar) l.Add(new Not { Metin = "Hangi programın kaç saat kullanıldığı ve ne kadar internet harcadığı Windows'un korumalı veritabanında durur; okumak için yönetici izni gerekiyor. Okurken veritabanının geçici bir kopyası alınır ve iş bitince silinir; bu bir iki dakika sürebilir.", Dugme = "Yönetici olarak aç", Eylem = "yonetici" });
            else
            {
                try { l.AddRange(Srum.Tablolar()); } catch (Exception e) { Y.Gunluk("SRUM", e); l.Add(new Not { Metin = "Windows kaynak kullanım veritabanı okunamadı: " + e.Message, D = Durum.Uyari }); }
                try { l.Add(OnGetirme()); } catch (Exception e) { Y.Gunluk("prefetch", e); }
            }
            var t = new Tablo("Başlat menüsü ve masaüstünden açılanlar", "Program", "Açılma sayısı", "Önde kalma süresi", "Son açılma") { Aciklama = "Yalnız bu Windows kullanıcısına ait sayaçlar." }.Genislik(5, 1.2, 1.5, 1.5);
            string[] kl = { "{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}|System32", "{6D809377-6AF0-444B-8957-A3773F02200E}|Program Files", "{7C5A40EF-A0FB-4BFC-874A-C0F2E0B9FA8E}|Program Files (x86)", "{F38BF404-1D43-42F2-9305-67DE0B28FC23}|Windows", "{D65231B0-B2F1-4857-A4CE-A8E7C6EA7D27}|SysWOW64", "{0139D44E-6AFE-49F2-8690-3DAFCAE6FFB8}|Programlar", "{9E3995AB-1F9C-4F13-B827-48B24B6C7174}|Görev çubuğu", "{A77F5D77-2E2B-44C3-A6A2-ABA601054A51}|Programlar" };
            foreach (string g in new[] { "{CEBFF5CD-ACE2-4F4F-9178-9926F41749EA}", "{F4E57C4B-2036-45F0-A9AB-443BCFE33D9F}" }) try
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\UserAssist\" + g + @"\Count")) if (k != null) foreach (string a in k.GetValueNames())
                            {
                                var b = k.GetValue(a) as byte[]; if (b == null || b.Length < 68) continue; string ad = Rot13(a); if (ad.StartsWith("UEME_")) continue;
                                int say = BitConverter.ToInt32(b, 4), ms = BitConverter.ToInt32(b, 12); var son = Y.Ft(BitConverter.ToInt64(b, 60)); if (say <= 0 && ms <= 0) continue;
                                foreach (string x in kl) { var y = x.Split('|'); ad = ad.Replace(y[0], y[1]); } if (ad.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) ad = Path.GetFileNameWithoutExtension(ad) + " (kısayol)"; else ad = UygulamaAdi(ad);
                                t.Ekle(ad, say, Hucre.Sure(TimeSpan.FromMilliseconds(Math.Max(0, ms))), Hucre.Tarih(son));
                            }
                }
                catch (Exception e) { Y.Gunluk("UserAssist", e); }
            t.Satirlar = t.Satirlar.OrderByDescending(x => x[1].S).ToList();
            bool kapali = Y.RegL(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_TrackProgs", 1, true) == 0;
            t.Bos = kapali ? "Windows'ta \"uygulama açılışlarını izle\" gizlilik ayarı kapalı olduğu için sayaç tutulmuyor (Ayarlar > Gizlilik > Genel)." : "Kayıt yok."; l.Add(t);
            return l;
        }

        [DllImport("ntdll.dll")] static extern uint RtlGetCompressionWorkSpaceSize(ushort f, out uint a, out uint b);
        [DllImport("ntdll.dll")] static extern uint RtlDecompressBufferEx(ushort f, byte[] c, int cn, byte[] g, int gn, out int son, byte[] ws);
        static Tablo OnGetirme()
        {
            var t = new Tablo("Çalıştırılan programlar (bütün kullanıcılar)", "Program", "Çalışma sayısı", "Son çalışma", "İlk görülme") { Aciklama = "Windows'un ön getirme (Prefetch) kayıtlarından; en çok 1.024 program tutulur.", Bos = "Ön getirme kaydı yok ya da kapalı." }.Genislik(5, 1.2, 1.5, 1.5);
            var top = new Dictionary<string, Tuple<int, DateTime?, DateTime>>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in new DirectoryInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Prefetch")).GetFiles("*.pf")) try
                {
                    var b = File.ReadAllBytes(f.FullName);
                    if (b.Length > 8 && b[0] == 'M' && b[1] == 'A' && b[2] == 'M') { int n = BitConverter.ToInt32(b, 4); uint w1, w2; RtlGetCompressionWorkSpaceSize(4, out w1, out w2); var g = new byte[b.Length - 8]; Array.Copy(b, 8, g, 0, g.Length); var c = new byte[n]; int s; if (RtlDecompressBufferEx(4, c, n, g, g.Length, out s, new byte[w1]) != 0) continue; b = c; }
                    if (b.Length < 0xE0 || Encoding.ASCII.GetString(b, 4, 4) != "SCCA") continue; int v = BitConverter.ToInt32(b, 0); string ad = Encoding.Unicode.GetString(b, 0x10, 60).Split('\0')[0]; DateTime? son; int say;
                    if (v >= 26) { son = Y.Ft(BitConverter.ToInt64(b, 0x80)); int dolu = 0; for (int i = 0; i < 8; i++) if (BitConverter.ToInt64(b, 0x80 + 8 * i) > 0) dolu++; int a1 = BitConverter.ToInt32(b, 0xD0), a2 = BitConverter.ToInt32(b, 0xC8); Func<int, bool> uy = x => x > 0 && x < 1000000 && x >= dolu && (dolu == 8 || x == dolu); say = uy(a1) ? a1 : uy(a2) ? a2 : dolu; }
                    else if (v == 23) { son = Y.Ft(BitConverter.ToInt64(b, 0x80)); say = BitConverter.ToInt32(b, 0x98); } else continue;
                    Tuple<int, DateTime?, DateTime> e; if (top.TryGetValue(ad, out e)) top[ad] = Tuple.Create(e.Item1 + say, (e.Item2 ?? DateTime.MinValue) > (son ?? DateTime.MinValue) ? e.Item2 : son, e.Item3 < f.CreationTime ? e.Item3 : f.CreationTime); else top[ad] = Tuple.Create(say, son, f.CreationTime);
                }
                catch { }
            foreach (var x in top.OrderByDescending(x => x.Value.Item2 ?? DateTime.MinValue)) t.Ekle(x.Key.ToLowerInvariant(), x.Value.Item1, Hucre.Tarih(x.Value.Item2), Hucre.Tarih(x.Value.Item3)); return t;
        }
    }
}
