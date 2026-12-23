// Sağlık kontrolü, Windows ve güvenlik bölümleri, parça karnesi, bölüm listesi
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace PCRontgeni
{
    class Bulgu { public Durum D; public string Baslik, Aciklama, Bolum; public bool Yazilim; }      // Yazilim: belli bir programla ilgili

    static class Saglik
    {
        public const int BELLEK_DOLU = 90, BASLANGIC_COK = 10;      // "Neden yavaş?" sayfasıyla ortak eşikler
        public static readonly Tembel<List<Bulgu>> Bulgular = new Tembel<List<Bulgu>>(Denetle);
        static List<Bulgu> Denetle()
        {
            var l = new List<Bulgu>(); Action<Durum, string, string, string> ek = (d, b, a, k) => l.Add(new Bulgu { D = d, Baslik = b, Aciklama = a, Bolum = k });
            Action<string, Action> dene = (ad, f) => { try { f(); } catch (Exception e) { Y.Gunluk("sağlık " + ad, e); } };

            dene("disk", () =>
            {
                foreach (var d in Veri.Disk.D)
                {
                    if (d.D >= Durum.Uyari) ek(d.D, "Disk " + d.No + " dikkat istiyor: " + d.Model, string.Join(" ", d.Uyarilar.ToArray()) + " Önemli dosyalarınızı yedekleyin.", "disk");
                    else if (d.Omur.HasValue && d.Omur < 35) ek(Durum.Uyari, "SSD ömrünün çoğu kullanılmış: " + d.Model, "Kalan ömür yaklaşık %" + d.Omur + ". Şimdilik çalışır; yedeklerinizi düzenli alın ve değişimi planlayın.", "disk");
                    if (d.Sicaklik >= d.IsiSiniri) ek(Durum.Uyari, "Disk sıcak: " + d.Model, d.Sicaklik + " °C" + (d.UyariIsi.HasValue ? " (diskin kendi uyarı sınırı " + d.UyariIsi + " °C)" : "") + ". Havalandırmayı kontrol edin; disk ısınınca yavaşlar.", "disk");
                }
                // Sistem sürücüsü dolunca Windows takılır (kırmızı); veri ya da harici sürücünün dolması yalnız dikkat ister
                string sh = (Environment.GetEnvironmentVariable("SystemDrive") ?? "C:");
                foreach (var b in Diskler.Birimler().Where(x => x.Boyut > 20e9 && x.Tur == DriveType.Fixed))
                {
                    double bos = b.Bos / b.Boyut; bool sis = b.Harf.Equals(sh, StringComparison.OrdinalIgnoreCase);
                    if (bos < 0.05 || (sis && b.Bos < 5e9)) ek(sis ? Durum.Kotu : Durum.Uyari, b.Harf + " sürücüsü dolmak üzere", Y.Boyut(b.Bos) + " boş kaldı." + (sis ? " Windows güncellemeleri ve programlar takılabilir." : "") + " Hızlandır sayfasındaki temizlik ve büyük dosya bulucu yer açmaya yardım eder.", "hizlandir");
                    else if (bos < 0.12) ek(sis ? Durum.Uyari : Durum.Bilgi, b.Harf + " sürücüsünde az yer var", Y.Boyut(b.Bos) + " boş, %" + ((1 - bos) * 100).ToString("0") + " dolu.", "hizlandir");
                }
                var sd = Veri.Disk.D.FirstOrDefault(x => x.Birimler.Any(b => b.Harf.Equals(sh, StringComparison.OrdinalIgnoreCase)));
                if (sd != null && sd.Tur == "HDD" && !Veri.Sis.D.Sanal) ek(Durum.Uyari, "Windows döner diskte (HDD) kurulu", "SSD takmak bu bilgisayarı en çok hızlandıracak değişikliktir.", "disk");
                if (sd != null && sd.Tur.Contains("SSD") && sd.D == Durum.Iyi) ek(Durum.Iyi, "Sistem diski sağlam", sd.Model + (sd.Omur.HasValue ? ", kalan ömür yaklaşık %" + sd.Omur : ""), "disk");
                foreach (var u in DiskGecmisi.Uyarilar()) ek(u.Item1, u.Item2, u.Item3, "disk");
            });
            dene("bellek", () =>
            {
                var r = Veri.Ram.D; var m = new Win32.MEMORYSTATUSEX(); Win32.GlobalMemoryStatusEx(m); int bos = Math.Max(0, r.Yuva - r.L.Count);
                string ekl = r.Lehimli ? " Bellek anakarta lehimli olduğu için eklenemez." : bos > 0 && r.L.Count > 0 && !r.L.Any(x => x.Lehimli) && !Veri.Sis.D.Sanal ? " " + bos + " boş yuva görünüyor; " + (r.L[0].Tur + " " + r.L[0].Bicim).Trim() + " eklenebilir." : "";
                if (r.Toplam < 7.5 * 1073741824) ek(r.Toplam < 5 * 1073741824.0 ? Durum.Uyari : Durum.Bilgi, "Bellek az: " + Y.Boyut(r.Toplam), "Bugünkü tarayıcı ve ofis kullanımı için 8 GB rahat bir alt sınırdır." + ekl, "ram");
                else ek(Durum.Iyi, "Bellek yeterli", Y.Boyut(r.Toplam) + (r.L.Count > 0 ? ", " + r.L.Count + " modül" : ""), "ram");
                if (m.Yuk >= BELLEK_DOLU) ek(Durum.Uyari, "Belleğin %" + m.Yuk + "'i dolu", "Şu an açık olan programlar belleği tüketiyor. Canlı izleme sayfasında en çok kullananları görebilirsiniz.", "canli");
            });
            dene("batarya", () =>
            {
                var b = Veri.Bat.D; foreach (var p in b.L) { double s = p.Saglik; if (s < 0) continue; if (s < 0.5) ek(Durum.Kotu, "Batarya yıpranmış", "İlk kapasitesinin %" + (s * 100).ToString("0") + "'i kalmış. Değişim zamanı gelmiş.", "batarya"); else if (s < 0.7) ek(Durum.Uyari, "Batarya eskiyor", "İlk kapasitesinin %" + (s * 100).ToString("0") + "'i kalmış.", "batarya"); else ek(Durum.Iyi, "Batarya iyi durumda", "Sağlık %" + (s * 100).ToString("0"), "batarya"); }
                if (b.L.Count == 0 && Veri.Sis.D.Dizustu) ek(Durum.Uyari, "Batarya algılanmıyor", b.SonKayit != null ? "En son " + b.SonKayit.T.ToString("dd.MM.yyyy") + " haftasında görülmüş (sağlığı %" + (100 * b.SonKayit.Dolu / b.SonKayit.Tasarim).ToString("0") + ", " + b.SonKayit.Dongu + " döngü). Fiş çekilince bilgisayar aniden kapanır." : "Batarya yok ya da bitmiş. Fiş çekilince bilgisayar aniden kapanır.", "batarya");
            });
            dene("güç", () =>
            {
                var g = Veri.Guc.D; if (g.MaviEkran90 > 0) ek(Durum.Kotu, "Son 90 günde " + g.MaviEkran90 + " mavi ekran", "Ayrıntısı ve olası nedeni hatalar bölümünde.", "hata");
                if (g.Beklenmedik30 > 0) ek(g.Beklenmedik30 >= 3 ? Durum.Uyari : Durum.Bilgi, "Son 30 günde " + g.Beklenmedik30 + " beklenmedik kapanma", ArkaPlan.Acik("karakutu") ? "Kara kutu kaydı açık; olası nedenleri orada görünür." : "Elektrik kesilmesi, donma ya da güç düğmesine uzun basma olabilir. Kara kutu kaydını açarsanız bir dahaki sefere nedeni anlaşılır.", "karakutu");
                // Kayıt açık görünüp aslında çalışmıyorsa kullanıcı kapanmanın nedenini öğrenemez
                if (ArkaPlan.Acik("karakutu") && !Program.BaskaHesap && !ArkaPlan.Baslangicta) ek(Durum.Uyari, "Kara kutu Windows ile başlamıyor", ArkaPlan.KayitVar ? "Başlangıç kaydı Görev Yöneticisi'nde ya da Ayarlar'da kapatılmış. Program açılmadığı sürece kapanmalar kaydedilmez." : "Başlangıç kaydı yok. Program açılmadığı sürece kapanmalar kaydedilmez.", "karakutu");
                else if (g.L.Count > 0) ek(Durum.Iyi, "Son 30 günde beklenmedik kapanma yok", "", "guc");
                var c = g.L.FirstOrDefault(x => x.Suruyor); double gun = Win32.GetTickCount64() / 86400000.0; if (gun > 14) ek(Durum.Bilgi, "Bilgisayar " + (int)gun + " gündür yeniden başlatılmamış", "Yeniden başlatmak güncellemeleri tamamlar ve belleği rahatlatır.", "guc");
            });
            dene("hata", () =>
            {
                foreach (var h in Veri.Hata.D.Where(x => x.Donanim && x.Tur != "Mavi ekran" && x.Son30 > 0)) ek(h.D, h.Tur == "Ekran kartı" || string.IsNullOrEmpty(h.Aciklama) ? h.Ad : h.Aciklama, (h.Tur == "Ekran kartı" ? "" : h.Ad + ". ") + "Son 30 günde " + h.Son30.ToString("N0", Y.TR) + " kez, en son " + Y.Tarih(h.Son) + ". " + h.Oneri, "hata");
                var c = Veri.Hata.D.Where(x => !x.Donanim && x.Son30 >= 5).OrderByDescending(x => x.Son30).FirstOrDefault(); if (c != null) { ek(Durum.Bilgi, c.Ad + " sık sorun çıkarıyor", "Son 30 günde " + c.Son30 + " kez " + (c.Tur.Contains("don") ? "dondu" : "çöktü") + ". Güncellemek ya da yeniden kurmak işe yarayabilir.", "hata"); l[l.Count - 1].Yazilim = true; }
            });
            dene("aygıt", () =>
            {
                var s = Veri.Aygit.D.Where(x => x.Var && x.Sorun != 0 && x.Sorun != 22 && x.Sorun != 45).ToList();
                if (s.Count > 0) ek(Durum.Uyari, s.Count + " aygıtta sorun var", string.Join(", ", s.Take(3).Select(x => { string y; return SurucuYardim.Bilgi(x)[0] + " (" + (Aygitlar.Sorunlar.TryGetValue(x.Sorun, out y) ? IlkKucuk(y) : "kod " + x.Sorun) + ")"; }).ToArray()) + ". Ne oldukları ve nereden kurulacakları sürücü yardımcısında.", "surucu"); else ek(Durum.Iyi, "Bütün sürücüler çalışıyor", "Aygıt yöneticisinde sorunlu parça yok.", "aygit");
            });
            // Tek okuma yanıltabilir (anlık yük, hatalı bölge); üç okumanın üçünde de yüksekse uyarılır
            dene("ısı", () => { double en = double.MaxValue; for (int n = 0; n < 3; n++) { if (n > 0) System.Threading.Thread.Sleep(1500); var i = Donanim.Isilar(); if (i.Count == 0) return; en = Math.Min(en, i.Max(x => x.Value)); if (en < 85) return; } ek(Durum.Uyari, "İç sıcaklık yüksek", en + " °C ve üstü, birkaç saniye arayla üç ölçümde de. Fan ve hava kanallarını temizletin.", "cpu"); });
            dene("güvenlik", () =>
            {
                var a = Antivirusler(); if (a != null) { if (a.Count == 0) ek(Durum.Kotu, "Antivirüs bulunamadı", "Windows Güvenliği'ni açın.", "guvenlik"); else if (!a.Any(x => x.Item2)) ek(Durum.Kotu, "Antivirüs koruması kapalı", string.Join(", ", a.Select(x => x.Item1).ToArray()), "guvenlik"); else if (a.Any(x => x.Item2 && !x.Item3)) ek(Durum.Uyari, "Antivirüs tanımları eski", a.First(x => x.Item2).Item1 + " güncellenmeli.", "guvenlik"); else ek(Durum.Iyi, "Antivirüs açık ve güncel", a.First(x => x.Item2).Item1, "guvenlik"); }
                string db, da; var dd = Destek(out db, out da); if (dd != Durum.Yok) ek(dd, db, da, "windows");
            });
            dene("başlangıç", () => { int n = Gecmis.Baslangiclar().Count(x => x.Acik); if (n > BASLANGIC_COK) ek(Durum.Bilgi, n + " program Windows ile birlikte açılıyor", "Gereksizleri kapatmak açılışı hızlandırır.", "hizlandir"); });
            dene("ağ", () => { int n = AgTara.YeniSayisi(); if (n > 0) ek(Durum.Bilgi, "Ağınızda tanımadığınız " + n + " cihaz olabilir", "Taramada listeye yeni eklendi. Sizinse \"Tanıyorum\" deyin.", "agtara"); });
            return l.OrderByDescending(x => x.D).ToList();
        }

        public static List<object> Kartlar(IEnumerable<Bulgu> b)
        {
            var l = new List<object>(); foreach (var g in new[] { Tuple.Create(Durum.Kotu, "Hemen ilgilenin"), Tuple.Create(Durum.Uyari, "Dikkat edin"), Tuple.Create(Durum.Bilgi, "Bilginiz olsun"), Tuple.Create(Durum.Iyi, "İyi durumda") })
            { var t = b.Where(x => x.D == g.Item1).ToList(); if (t.Count == 0) continue; var k = new Kart(g.Item2) { D = g.Item1 }; foreach (var x in t) k.Ekle(x.Baslik, x.Aciklama == "" ? "Sorun yok" : x.Aciklama, x.D); l.Add(k); }
            return l;
        }
        // Satış / servis raporuna girenler: parça, Windows desteği ve güvenlik. Program adları, açık kalma süresi, başlangıç listesi, ağ girmez.
        public static bool Donanimsal(Bulgu x) { return new[] { "disk", "ram", "batarya", "cpu", "aygit", "surucu", "windows", "guvenlik" }.Contains(x.Bolum) || (x.Bolum == "hata" && !x.Yazilim) || (x.Bolum == "karakutu" && x.Baslik.Contains("beklenmedik")); }
        public static List<object> Bolum()
        {
            var l = Kartlar(Bulgular.D);
            if (!Y.Yonetici) l.Add(new Not { Metin = "Disk ömrü gibi bazı denetimler yalnız yönetici izniyle yapılabiliyor.", Dugme = "Yönetici olarak aç", Eylem = "yonetici" }); return l;
        }

        // "BIOS ayarı…" gibi büyük harfli kısaltmayı bozmadan ilk harfi küçültür
        public static string IlkKucuk(string s) { if (string.IsNullOrEmpty(s)) return s; string w = s.Split(' ')[0]; if (w.Length >= 2 && w.All(c => !char.IsLetter(c) || char.IsUpper(c))) return s; return char.ToLower(s[0], Y.TR) + s.Substring(1); }

        // Windows sürümünün destek durumu. LTSC/LTSB sürümleri uzun destekli olduğu için işaretlenmez.
        public static Durum Destek(out string baslik, out string aciklama)
        {
            const string cv = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion"; baslik = aciklama = ""; string ed = Y.RegS(cv, "EditionID"), surum = Y.RegS(cv, "DisplayVersion"); int y = Y.Yapi;
            if (Regex.IsMatch(ed, "EnterpriseS|LTSC|LTSB|^Server", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) return Durum.Yok;
            if (y < 10240) { baslik = "Bu Windows sürümünün desteği bitti"; aciklama = "Güvenlik güncellemesi almıyor. İnternete bağlı kullanmak risklidir."; return Durum.Uyari; }
            if (y < 22000) { baslik = "Windows 10'un desteği bitti"; aciklama = "Ücretsiz güvenlik güncellemeleri 14 Ekim 2025'te, ev kullanıcıları için uzatılmış destek (ESU) 13 Ekim 2026'da sona erdi. Kurumsal ESU'ya kayıtlı değilse yeni yama almıyor. Donanım uygunsa Windows 11'e ücretsiz geçilebilir."; return Durum.Uyari; }
            bool kurumsal = Regex.IsMatch(ed, "Enterprise|Education", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); DateTime bit;
            if (y < 22621) bit = kurumsal ? new DateTime(2024, 10, 8) : new DateTime(2023, 10, 10);          // 21H2
            else if (y < 22631) bit = kurumsal ? new DateTime(2025, 10, 14) : new DateTime(2024, 10, 8);     // 22H2
            else if (y < 26100) bit = kurumsal ? new DateTime(2026, 11, 10) : new DateTime(2025, 11, 11);    // 23H2
            else if (y < 26200) bit = kurumsal ? new DateTime(2027, 10, 12) : new DateTime(2026, 10, 13);    // 24H2
            else if (y < 26300) bit = kurumsal ? new DateTime(2028, 10, 10) : new DateTime(2027, 10, 12);    // 25H2
            else return Durum.Yok;
            string ad = "Windows 11 " + (surum != "" ? surum : "bu sürüm");
            if (bit < DateTime.Today) { baslik = ad + " desteği bitti"; aciklama = bit.ToString("d MMMM yyyy", Y.TR) + " tarihinden beri güvenlik güncellemesi almıyor. Ayarlar > Windows Update'ten yeni sürüme ücretsiz geçebilirsiniz."; return Durum.Uyari; }
            if (bit < DateTime.Today.AddDays(90)) { baslik = ad + " desteği yakında bitiyor"; aciklama = "Güvenlik güncellemeleri " + bit.ToString("d MMMM yyyy", Y.TR) + " tarihinde sona eriyor. Ondan önce Windows Update'ten yeni sürüme geçin."; return Durum.Bilgi; }
            return Durum.Yok;
        }

        public static List<Tuple<string, bool, bool>> Antivirusler()
        {
            var w = Y.Wmi(@"root\SecurityCenter2", "SELECT displayName,productState FROM AntiVirusProduct", 10); if (w.Count == 0 && Y.HataVar(x => x.Contains("AntiVirusProduct"))) return null;
            return w.Select(x => { int s = (int)x.N("productState"); return Tuple.Create(x.S("displayName"), ((s >> 12) & 0xF) == 1, (s & 0x10) == 0); }).ToList();
        }
        public static List<object> GuvenlikBolum()
        {
            var l = new List<object>(); var a = Antivirusler(); var k = new Kart("Koruma"); if (a != null) foreach (var x in a) k.Ekle(x.Item1, (x.Item2 ? "Açık" : "Kapalı") + (x.Item2 ? x.Item3 ? ", güncel" : ", tanımları eski" : ""), x.Item2 ? x.Item3 ? Durum.Iyi : Durum.Uyari : Durum.Yok);
            foreach (var p in new[] { "DomainProfile|etki alanı", "StandardProfile|özel ağ", "PublicProfile|ortak ağ" }) { var s = p.Split('|'); long v = Y.RegL(@"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\" + s[0], "EnableFirewall", -1); if (v >= 0) k.Ekle("Güvenlik duvarı (" + s[1] + ")", v == 1 ? "Açık" : "Kapalı", v == 1 ? Durum.Iyi : Durum.Uyari); }
            long uac = Y.RegL(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "EnableLUA", 1); k.Ekle("Kullanıcı hesabı denetimi (UAC)", uac == 1 ? "Açık" : "Kapalı", uac == 1 ? Durum.Iyi : Durum.Uyari);
            long rdp = Y.RegL(@"SYSTEM\CurrentControlSet\Control\Terminal Server", "fDenyTSConnections", 1); k.Ekle("Uzak masaüstü", rdp == 0 ? "Açık" : "Kapalı", rdp == 0 ? Durum.Bilgi : Durum.Yok); l.Add(k);
            var h = new Tablo("Bu bilgisayardaki kullanıcılar", "Kullanıcı", "Durum", "Son kullanım") { Aciklama = "Son kullanım, kullanıcı klasörünün son açıldığı zamandır." }.Genislik(3, 2, 2);
            var pr = Y.Wmi("SELECT LocalPath,LastUseTime,Special,Loaded FROM Win32_UserProfile WHERE Special=FALSE"); foreach (var x in pr.OrderByDescending(x => x.T("LastUseTime") ?? DateTime.MinValue)) h.Ekle(Hucre.Gizli(Path.GetFileName(x.S("LocalPath"))), x.B("Loaded") ? Hucre.Dr("Oturumu açık", Durum.Iyi) : new Hucre { M = "Kapalı" }, Hucre.Tarih(x.T("LastUseTime"))); l.Add(h);
            var gr = Olay.Oku("System", "*[System[Provider[@Name='Microsoft-Windows-Winlogon'] and (EventID=7001 or EventID=7002)]]", 1500); var o = new Tablo("Oturum açma ve kapama", "Zaman", "Olay", "Kullanıcı").Genislik(2, 2, 3); var ad = new Dictionary<string, string>();
            foreach (var e in gr) { string sid = e.V("UserSid"), n; if (!ad.TryGetValue(sid, out n)) { try { n = new System.Security.Principal.SecurityIdentifier(sid).Translate(typeof(System.Security.Principal.NTAccount)).Value.Split('\\').Last(); } catch { n = sid; } ad[sid] = n; } o.Ekle(Hucre.Tarih(e.T), Hucre.Dr(e.Id == 7001 ? "Oturum açıldı" : "Oturum kapatıldı", e.Id == 7001 ? Durum.Yok : Durum.Yok), Hucre.Gizli(n)); } l.Add(o);
            return l;
        }

        public static string WindowsAdi()
        {
            const string cv = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion"; string ad = Y.RegS(cv, "ProductName"); if (Y.Yapi >= 22000) ad = ad.Replace("Windows 10", "Windows 11"); string s = Y.RegS(cv, "DisplayVersion"); if (s == "") s = Y.RegS(cv, "ReleaseId"); return (ad + " " + s).Trim();
        }
        public static List<object> WindowsBolum()
        {
            const string cv = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion"; var l = new List<object>(); var k = new Kart("Windows"); k.Ekle("Sürüm", WindowsAdi()).Ekle("Yapı", Y.RegS(cv, "CurrentBuild") + "." + Y.RegL(cv, "UBR")).Ekle("Mimari", Environment.Is64BitOperatingSystem ? "64 bit" : "32 bit"); { string db, da; var dd = Destek(out db, out da); k.Ekle("Güvenlik desteği", dd == Durum.Yok ? "Sürüyor" : db, dd == Durum.Yok ? Durum.Iyi : dd); }
            long ins = Y.RegL(cv, "InstallDate"); if (ins > 0) { var d = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(ins).ToLocalTime(); k.Ekle("Kurulum / son büyük yükseltme", Y.Tarih(d) + " (" + Y.Once(d) + ")"); }
            k.Ekle("Bilgisayar adı", Environment.MachineName, Durum.Yok, true).Ekle("Kullanıcı", Environment.UserName, Durum.Yok, true).Ekle("Son açılıştan beri", TimeSpan.FromMilliseconds(Win32.GetTickCount64())).Ekle("Dil", CultureInfo.InstalledUICulture.NativeName).Ekle("Saat dilimi", TimeZoneInfo.Local.DisplayName).Ekle(".NET Framework", NetSurum()); l.Add(k);
            var s = new Kart("Lisans"); foreach (var w in Y.Wmi(@"root\cimv2", "SELECT Name,Description,LicenseStatus,PartialProductKey FROM SoftwareLicensingProduct WHERE ApplicationID='55c92734-d682-4d71-983e-d6ec3f16059f' AND PartialProductKey IS NOT NULL", 30))
            { int d = (int)w.N("LicenseStatus"); string de = w.S("Description").ToUpperInvariant(); s.Ekle("Etkinleştirme", d == 1 ? "Etkin" : d == 0 ? "Lisanssız" : "Etkin değil ya da deneme süresinde", d == 1 ? Durum.Iyi : Durum.Uyari).Ekle("Lisans türü", de.Contains("OEM") ? "OEM (bilgisayarla gelen)" : de.Contains("RETAIL") ? "Perakende" : de.Contains("VOLUME") ? "Toplu lisans" : w.S("Description")).Ekle("Anahtarın son 5 hanesi", w.S("PartialProductKey"), Durum.Yok, true); }
            foreach (var w in Y.Wmi(@"root\cimv2", "SELECT OA3xOriginalProductKey FROM SoftwareLicensingService", 20)) s.Ekle("BIOS'a gömülü Windows anahtarı", w.S("OA3xOriginalProductKey"), Durum.Yok, true); if (s.S.Count > 0) l.Add(s);
            if (Y.Yapi < 22000) { List<string> e; string u = Donanim.Win11Uygunluk(out e); var w = new Kart("Windows 11'e uygun mu?", "Temel koşullara göre ön değerlendirme"); w.Ekle("Sonuç", u, e.Count == 0 ? Durum.Iyi : Durum.Uyari); foreach (string x in e) w.Ekle("Eksik", x, Durum.Uyari); l.Add(w); }
            return l;
        }
        static string NetSurum() { long r = Y.RegL(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full", "Release"); return r >= 533320 ? "4.8.1" : r >= 528040 ? "4.8" : r >= 461808 ? "4.7.2" : r >= 460798 ? "4.7" : r >= 394802 ? "4.6.2" : r >= 393295 ? "4.6" : r >= 378389 ? "4.5" : "4.0"; }
    }

    // ---------------------------------------------------------------- parça karnesi: parçalar zaman içinde değişti mi
    static class Karne
    {
        public static string Klasor { get { string d = Path.Combine(Y.VeriKlasoru, "karne"); try { Directory.CreateDirectory(d); } catch { } return d; } }
        public static List<string> Simdi()
        {
            var l = new List<string>(); Action<string, string> ek = (t, v) => { v = Regex.Replace(v, @"\s+", " ").Trim(); if (v != "") l.Add(t + "\t" + v); };
            var s = Veri.Sis.D; ek("Bilgisayar", s.Uretici + " " + s.Model); ek("Anakart", s.AnaUretici + " " + s.AnaModel + (s.AnaSeri != "" ? ", seri " + s.AnaSeri : "")); ek("BIOS sürümü", s.BiosSurum); ek("İşlemci", Veri.Cpu.D.Ad);
            foreach (var r in Veri.Ram.D.L) ek("RAM", Y.Boyut(r.Boyut) + " " + r.Tur + " " + r.Uretici + " " + r.Parca + (r.Seri != "" ? ", seri " + r.Seri : ""));
            foreach (var d in Veri.Disk.D.Where(x => x.Veriyolu != "USB" && x.Veriyolu != "SD kart" && x.Tur != "Sanal disk")) ek("Disk", Y.SatisBoyut(d.Boyut) + " " + d.Model + (d.Seri != "" ? ", seri " + d.Seri : ""));
            foreach (var g in Veri.Gpu.D.Where(x => !Regex.IsMatch(x.Ad, "Basic|Remote|Virtual|Indirect", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))) ek("Ekran kartı", g.Ad); foreach (var e in Veri.Ekran.D.Where(x => x.Var && x.Dahili)) ek("Dahili ekran", e.Marka + " " + e.Ad);
            foreach (var b in Veri.Bat.D.L) ek("Batarya", b.Uretici + " " + b.Ad + (b.Seri != "" ? ", seri " + b.Seri : "") + ", fabrika kapasitesi " + b.Tasarim.ToString("0"));
            foreach (var a in Veri.Aygit.D.Where(x => x.Var && x.Sinif == "Net" && x.Id.StartsWith("PCI"))) ek("Ağ kartı", a.GorunenAd);
            return l.Where(x => !Gecici(x)).OrderBy(x => x, StringComparer.Ordinal).ToList();
        }
        // Takılıp çıkarılan USB / Thunderbolt ağ adaptörleri parça değişikliği sayılmaz (eski karnelerde de)
        static bool Gecici(string satir) { return satir.StartsWith("Ağ kartı\t") && Regex.IsMatch(satir, "USB|Thunderbolt|Dock|Tethering|RNDIS|Bluetooth", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); }
        // Raporda seri numarası gizlenir, parçanın kendisi görünür
        static Hucre SeriGizli(string s) { var m = Regex.Match(s, @"^(.*?), seri .*?(, fabrika kapasitesi .*)?$"); return m.Success ? new Hucre { M = s, G = true, GM = m.Groups[1].Value + ", seri (gizlendi)" + m.Groups[2].Value } : new Hucre { M = s }; }
        public static List<string> Oku(string f) { return File.ReadAllLines(f, Encoding.UTF8).Where(x => x.Contains("\t") && !x.StartsWith("#") && !Gecici(x)).OrderBy(x => x, StringComparer.Ordinal).ToList(); }
        public static void Yaz(string f, List<string> l) { File.WriteAllLines(f, new[] { "# PC Röntgeni parça karnesi", "# " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " " + Environment.MachineName }.Concat(l).ToArray(), new UTF8Encoding(true)); }
        public static List<string> Dosyalar() { return Directory.GetFiles(Klasor, Environment.MachineName + "_*.karne").OrderBy(x => x).ToList(); }
        public static DateTime? Zaman(string f) { DateTime d; var m = Regex.Match(Path.GetFileNameWithoutExtension(f), @"_(\d{8}_\d{6})$"); return m.Success && DateTime.TryParseExact(m.Groups[1].Value, "yyyyMMdd_HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : (DateTime?)null; }
        public static void OtomatikKaydet()
        {
            try
            {
                var s = Simdi(); if (s.Count < 3) return; var f = Dosyalar(); var son = f.Count > 0 ? Oku(f.Last()) : null; if (son != null && son.SequenceEqual(s)) return;
                // WMI bazen bir anlığına boş döner: önceki karnede olan bir parça türü şimdi hiç yoksa kaydetme (sahte "çıkarıldı" olmasın)
                if (son != null && new[] { "RAM\t", "Disk\t", "İşlemci\t" }.Any(t => son.Any(x => x.StartsWith(t)) && !s.Any(x => x.StartsWith(t)))) return;
                Yaz(Path.Combine(Klasor, Environment.MachineName + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".karne"), s);
            }
            catch (Exception e) { Y.Gunluk("karne", e); }
        }
        static List<string> Eksi(List<string> a, List<string> b) { var r = new List<string>(a); foreach (string x in b) r.Remove(x); return r; }
        public static Tablo Fark(string baslik, List<string> eski, List<string> yeni, string aciklama)
        {
            var t = new Tablo(baslik, "Parça", "Değişiklik", "Ayrıntı") { Aciklama = aciklama, Bos = "Fark yok, bütün parçalar aynı." }.Genislik(1.4, 1.2, 6);
            foreach (string x in Eksi(eski, yeni)) { var p = x.Split('\t'); t.Ekle(p[0], Hucre.Dr("Artık yok", Durum.Uyari), SeriGizli(p[1])); } foreach (string x in Eksi(yeni, eski)) { var p = x.Split('\t'); t.Ekle(p[0], Hucre.Dr("Yeni", Durum.Iyi), SeriGizli(p[1])); } t.Satirlar = t.Satirlar.OrderBy(x => x[0].M).ToList(); return t;
        }
        public static List<object> Bolum()
        {
            OtomatikKaydet(); var l = new List<object>(); var f = Dosyalar(); var s = Simdi();
            l.Add(new Not { Metin = "Program her açılışta parçaların modelini ve seri numarasını bu bilgisayara kaydeder (yalnız bir parça değişince yeni kayıt eklenir; Kayıt merkezinden silinebilir). Servisten dönen bilgisayarda RAM, disk ya da batarya değişmişse burada görünür. Karneyi dosyaya kaydedip sonra ya da başka bir bilgisayarla karşılaştırabilirsiniz.", Dugme = "Karneyi dosyaya kaydet", Eylem = "karne-kaydet" });
            l.Add(new Not { Metin = "Daha önce kaydettiğiniz bir karneyle şimdiki parçaları karşılaştırın.", Dugme = "Karne dosyası seç", Eylem = "karne-sec" });
            if (f.Count > 0) { var ilk = Zaman(f[0]); l.Add(Fark("İlk kayıttan bugüne değişenler", Oku(f[0]), s, "İlk kayıt: " + (ilk.HasValue ? Y.Tarih(ilk.Value) : "") + ". Toplam kayıt: " + f.Count)); }
            for (int i = f.Count - 1; i > 0 && i > f.Count - 12; i--) { var z = Zaman(f[i]); l.Add(Fark("Değişiklik: " + (z.HasValue ? Y.Tarih(z.Value) : ""), Oku(f[i - 1]), Oku(f[i]), "")); }
            var t = new Tablo("Şimdiki parçalar", "Parça", "Ayrıntı").Genislik(1.4, 7); foreach (string x in s) { var p = x.Split('\t'); t.Ekle(p[0], SeriGizli(p[1])); } l.Add(t); return l;
        }
    }

    static class Bolumler
    {
        public static readonly List<Bolum> L = new List<Bolum> {
            new Bolum { Kod="ozet", Ad="Özet", Grup="Genel", Ozel=true, Aciklama="" },
            new Bolum { Kod="saglik", Ad="Sağlık kontrolü", Grup="Genel", Aciklama="Parçalar, günlükler ve ayarlar denetlendi; önem sırasıyla sonuçlar.", Oku=Saglik.Bolum },
            new Bolum { Kod="yavas", Ad="Neden yavaş?", Grup="Genel", Agir=true, Aciklama="Şu anki yavaşlığın olası nedenleri, etkisine göre sıralı. Birkaç saniye ölçer.", Oku=NedenYavas.Bolum },
            new Bolum { Kod="canli", Ad="Canlı izleme", Grup="Genel", Ozel=true, Aciklama="Son 60 saniyenin işlemci, bellek, disk ve ağ kullanımı, çalışan programlar." },
            new Bolum { Kod="cpu", Ad="İşlemci", Grup="Parçalar", Aciklama="İşlemcinin kimliği, önbelleği ve sıcaklık bölgeleri.", Oku=Donanim.CpuBolum },
            new Bolum { Kod="ram", Ad="Bellek (RAM)", Grup="Parçalar", Aciklama="Takılı modüller, boş yuvalar ve yükseltme bilgisi.", Oku=Donanim.RamBolum },
            new Bolum { Kod="ekran", Ad="Ekran kartı ve monitör", Grup="Parçalar", Aciklama="Ekran kartları, bağlı monitörler ve eskiden bağlanan ekranlar.", Oku=Donanim.EkranBolum },
            new Bolum { Kod="disk", Ad="Diskler", Grup="Parçalar", Aciklama="SSD, HDD ve takılı belleklerin sağlığı, sıcaklığı ve doluluğu.", Oku=Donanim.DiskBolum },
            new Bolum { Kod="batarya", Ad="Batarya", Grup="Parçalar", Aciklama="Bataryanın şimdiki hâli ve kapasitesinin yıllar içindeki düşüşü.", Oku=Donanim.BataryaBolum },
            new Bolum { Kod="anakart", Ad="Anakart ve BIOS", Grup="Parçalar", Aciklama="Bilgisayarın modeli, anakartı, BIOS'u ve güvenlik yongası.", Oku=Donanim.AnakartBolum },
            new Bolum { Kod="ag", Ad="Ağ ve Wi-Fi", Grup="Parçalar", Aciklama="Ağ kartları, adresler ve Wi-Fi bağlantısı.", Oku=Donanim.AgBolum },
            new Bolum { Kod="cevre", Ad="Ses, kamera, yazıcı", Grup="Parçalar", Aciklama="Ses, kamera, klavye, fare, Bluetooth ve yazıcılar.", Oku=Donanim.CevreBolum },
            new Bolum { Kod="aygit", Ad="Bütün aygıtlar", Grup="Parçalar", Aciklama="Windows'un tanıdığı her parça, sürücüsü ve varsa sorunu.", Oku=Donanim.TumAygitBolum },
            new Bolum { Kod="surucu", Ad="Sürücü yardımcısı", Grup="Parçalar", Aciklama="Sürücüsü eksik parçalar ne, gerekli mi, nereden kurulur.", Oku=SurucuYardim.Bolum },
            new Bolum { Kod="usb", Ad="Takılıp çıkarılanlar", Grup="Geçmiş", Aciklama="Bu bilgisayara bugüne kadar takılan bellek, telefon, fare ve diğer aygıtlar.", Oku=Gecmis.UsbBolum },
            new Bolum { Kod="guc", Ad="Açma ve kapama", Grup="Geçmiş", Aciklama="Bilgisayar ne zaman açıldı, ne zaman ve nasıl kapandı.", Oku=GucGecmisi.Bolum },
            new Bolum { Kod="karakutu", Ad="Kara kutu", Grup="Geçmiş", Agir=true, Aciklama="Aniden kapanmadan hemen önce bilgisayarda ne oluyordu.", Oku=KaraKutu.Bolum },
            new Bolum { Kod="sure", Ad="Ekran süresi", Grup="Geçmiş", Agir=true, Aciklama="Hangi programda günde ne kadar vakit geçti.", Oku=EkranSuresi.Bolum },
            new Bolum { Kod="kullanim", Ad="Program kullanımı", Grup="Geçmiş", Agir=true, Aciklama="Hangi program ne kadar kullanıldı, ne kadar internet harcadı.", Oku=Gecmis.KullanimBolum },
            new Bolum { Kod="dosya", Ad="Son açılan dosyalar", Grup="Geçmiş", Agir=true, Aciklama="Bu kullanıcının son açtığı dosya ve klasörler.", Oku=Gecmis.DosyaBolum },
            new Bolum { Kod="aggecmis", Ad="Wi-Fi geçmişi", Grup="Geçmiş", Agir=true, Aciklama="Bağlanılan ağlar ve bağlantı süreleri.", Oku=Gecmis.AgBolum },
            new Bolum { Kod="hata", Ad="Çökme ve hatalar", Grup="Geçmiş", Aciklama="Mavi ekranlar, disk hataları, çöken programlar.", Oku=Hatalar.Bolum },
            new Bolum { Kod="kurulum", Ad="Kurulum ve güncelleme", Grup="Geçmiş", Agir=true, Aciklama="Hangi program ve güncelleme ne zaman kuruldu.", Oku=Gecmis.KurulumBolum },
            new Bolum { Kod="karne", Ad="Parça değişti mi?", Grup="Geçmiş", Aciklama="Parçaların önceki kayıtla karşılaştırması.", Oku=Karne.Bolum },
            new Bolum { Kod="acilis", Ad="Açılış süresi", Grup="Geçmiş", Agir=true, Aciklama="Windows ne kadar sürede açılıyor, açılışı ne yavaşlatıyor.", Oku=AcilisSuresi.Bolum },
            new Bolum { Kod="kayitlar", Ad="Kayıt merkezi", Grup="Geçmiş", Aciklama="PC Röntgeni bu bilgisayara ne kaydediyor, ne kadar saklıyor; silme.", Oku=KayitMerkezi.Bolum },
            new Bolum { Kod="windows", Ad="Windows ve lisans", Grup="Windows", Agir=true, Aciklama="Sürüm, kurulum tarihi, etkinleştirme.", Oku=Saglik.WindowsBolum },
            new Bolum { Kod="guvenlik", Ad="Güvenlik ve kullanıcılar", Grup="Windows", Agir=true, Aciklama="Antivirüs, güvenlik duvarı, kullanıcılar ve oturumlar.", Oku=Saglik.GuvenlikBolum },
            new Bolum { Kod="program", Ad="Yüklü programlar", Grup="Windows", Agir=true, Aciklama="Kurulu programlar, sürümleri ve boyutları.", Oku=Gecmis.ProgramBolum },
            new Bolum { Kod="baslangic", Ad="Başlangıçta açılanlar", Grup="Windows", Agir=true, Aciklama="Windows ile birlikte çalışan programlar ve hizmetler.", Oku=Gecmis.BaslangicBolum },
            new Bolum { Kod="hizlandir", Ad="Hızlandır", Grup="Araçlar", Ozel=true, Aciklama="Windows ile açılan programlar ve yer açma." },
            new Bolum { Kod="agtara", Ad="Ağdaki cihazlar", Grup="Araçlar", Ozel=true, Aciklama="Modeminize bağlı telefon, televizyon ve bilgisayarlar." },
            new Bolum { Kod="araclar", Ad="Testler ve araçlar", Grup="Araçlar", Ozel=true, Aciklama="Klavye, ekran, ses, disk hızı ve internet testleri." },
            new Bolum { Kod="rapor", Ad="Rapor al", Grup="Araçlar", Ozel=true, Aciklama="Bütün bilgileri tek dosyaya kaydedin." } };
        public static Bolum Bul(string kod) { return L.First(x => x.Kod == kod); }
    }
}
