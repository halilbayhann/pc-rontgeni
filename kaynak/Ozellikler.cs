// 1.2 ile gelenler: Neden yavaş?, Kayıt merkezi, disk geçmişi, açılış süresi
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using Microsoft.Win32;

namespace PCRontgeni
{
    // ---------------------------------------------------------------- neden yavaş?
    // Şu anki durumu (bellek, işlemci, disk, ısı, ayarlar) bir iki saniyede ölçer; nedenleri etkisine göre sıralar
    static class NedenYavas
    {
        class Adim { public int Puan; public Durum D; public string Baslik, Neden, Oneri, Dugme, Eylem; }
        static readonly HashSet<string> Sistem = new HashSet<string>(new[] { "Idle", "System", "Registry", "Memory Compression", "MemCompression", "Secure System", "smss", "csrss", "wininit", "services", "lsass", "fontdrvhost", "dwm" }, StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<string> Hizmet = new HashSet<string>(new[] { "svchost", "WmiPrvSE", "TiWorker", "TrustedInstaller", "MsMpEng", "SearchIndexer" }, StringComparer.OrdinalIgnoreCase);
        public static DateTime Son;      // son ölçümün zamanı: sayfaya yeniden girilince eskiyse yeniden ölçülür
        static string Liste(IEnumerable<KeyValuePair<string, double>> l, Func<double, string> b) { return string.Join(", ", l.Select(x => x.Key + " " + b(x.Value)).ToArray()); }

        public static List<object> Bolum()
        {
            var a = new List<Adim>(); Action<int, Durum, string, string, string, string, string> ek = (p, d, bs, n, o, dg, ey) => a.Add(new Adim { Puan = p, D = d, Baslik = bs, Neden = n, Oneri = o, Dugme = dg, Eylem = ey });
            Action<string, Action> dene = (ad, f) => { try { f(); } catch (Exception e) { Y.Gunluk("neden yavaş " + ad, e); } };
            var m = new Win32.MEMORYSTATUSEX(); Win32.GlobalMemoryStatusEx(m); var r = Veri.Ram.D;

            // 1,2 saniyelik örnek: program başına işlemci payı, bellekte duran ve ayrılan bellek
            var cpu = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase); var ws = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase); var ozel = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase); double topCpu = 0, sistemCpu = -1;
            dene("örnek", () =>
            {
                int ben; using (var bu = Process.GetCurrentProcess()) ben = bu.Id; var once = new Dictionary<int, TimeSpan>(); foreach (var p in Process.GetProcesses()) try { once[p.Id] = p.TotalProcessorTime; } catch { } finally { p.Dispose(); }
                // toplam yük Windows'un kendi sayacından: izin yüzünden okunamayan sistem programları da içinde
                long b0, c0, k0, b1, c1, k1; bool s0 = Win32.GetSystemTimes(out b0, out c0, out k0);
                var sw = Stopwatch.StartNew(); Thread.Sleep(1200); double pay = sw.Elapsed.TotalMilliseconds * Environment.ProcessorCount;
                if (s0 && Win32.GetSystemTimes(out b1, out c1, out k1)) { double top = (c1 - c0) + (k1 - k0); if (top > 0) sistemCpu = Math.Max(0, Math.Min(100, 100 * (1 - (b1 - b0) / top))); }
                foreach (var p in Process.GetProcesses()) try
                    {
                        string ad = p.ProcessName; if (p.Id == 0 || p.Id == ben || Sistem.Contains(ad)) continue; if (Hizmet.Contains(ad)) ad = "Windows hizmetleri"; double v;
                        ws.TryGetValue(ad, out v); ws[ad] = v + p.WorkingSet64; ozel.TryGetValue(ad, out v); ozel[ad] = v + p.PrivateMemorySize64;
                        TimeSpan t0; if (once.TryGetValue(p.Id, out t0)) { double c = Math.Max(0, (p.TotalProcessorTime - t0).TotalMilliseconds / pay * 100); cpu.TryGetValue(ad, out v); cpu[ad] = v + c; topCpu += c; }
                    }
                    catch { }
                    finally { p.Dispose(); }
                if (sistemCpu >= 0) topCpu = sistemCpu;
            });
            Func<double, string> yz = v => "%" + v.ToString("0"); Func<double, string> by = v => Y.Boyut(v);

            dene("disk", () =>
            {
                string sh = Environment.GetEnvironmentVariable("SystemDrive") ?? "C:"; var sd = Veri.Disk.D.FirstOrDefault(x => x.Birimler.Any(b => b.Harf.Equals(sh, StringComparison.OrdinalIgnoreCase)));
                foreach (var d in Veri.Disk.D.Where(x => x.D >= Durum.Uyari && x.Veriyolu != "USB")) ek(d == sd ? 95 : 70, d.D, "Diskte sorun var: " + d.Model, string.Join(" ", d.Uyarilar.ToArray()) + " Hata veren disk okurken tekrar tekrar dener; bu da her şeyi yavaşlatır.", "Önce önemli dosyalarınızı yedekleyin. Disk değişmeli.", "Diskler", "bolum:disk");
                if (sd != null && sd.Tur == "HDD" && !Veri.Sis.D.Sanal) ek(90, Durum.Uyari, "Windows döner diskte (HDD) kurulu", "Döner disk küçük dosyaları SSD'den onlarca kat yavaş okur. Açılış, program açma ve güncellemeler bu yüzden uzun sürer.", "SSD'ye geçmek bu bilgisayarı en çok hızlandıracak değişikliktir. Windows yeniden kurulmadan yeni diske taşınabilir.", "Diskler", "bolum:disk");
                var bi = Diskler.Birimler().FirstOrDefault(x => x.Harf.Equals(sh, StringComparison.OrdinalIgnoreCase) && x.Boyut > 0);
                if (bi != null && (bi.Bos < 10e9 || bi.Bos / bi.Boyut < 0.10)) ek(bi.Bos < 5e9 ? 85 : 65, bi.Bos < 5e9 ? Durum.Kotu : Durum.Uyari, sh + " sürücüsü dolu: " + Y.Boyut(bi.Bos) + " boş", "Windows'un geçici dosyalara, güncellemelere ve sayfa dosyasına yeri kalmayınca her şey yavaşlar.", "Geçici dosyaları temizleyin, büyük dosyaları taşıyın.", "Hızlandır", "bolum:hizlandir");
            });
            dene("bellek", () =>
            {
                var ust = ws.OrderByDescending(x => x.Value).Take(3).ToList(); bool eklenir = !r.Lehimli && r.Yuva > r.L.Count && !Veri.Sis.D.Sanal;
                if (m.Yuk >= Saglik.BELLEK_DOLU) ek(80 + (int)m.Yuk - Saglik.BELLEK_DOLU, m.Yuk >= 92 ? Durum.Kotu : Durum.Uyari, "Bellek dolu (%" + m.Yuk + ")", "Boş bellek kalmayınca Windows diske yazmaya başlar ve her şey yavaşlar." + (ust.Count > 0 ? " En çok kullananlar: " + Liste(ust, by) + "." : ""), "Kullanmadığınız programları ve tarayıcı sekmelerini kapatın." + (r.Toplam < 15e9 && eklenir ? " Kalıcı çözüm bellek eklemek; boş yuva var." : ""), "Canlı izleme", "bolum:canli");
                else if (r.Toplam < 7.5 * 1073741824.0) ek(55, r.Toplam < 5 * 1073741824.0 ? Durum.Uyari : Durum.Bilgi, "Bellek az: " + Y.Boyut(r.Toplam), "Bugünkü tarayıcılar tek başına 2–3 GB kullanabiliyor. Şu an %" + m.Yuk + " dolu.", r.Lehimli ? "Bu bilgisayarda bellek anakarta lehimli, eklenemez; aynı anda az program açın." : eklenir ? "Bellek eklemek en ucuz hızlandırmadır; boş yuva var." : "Bellek eklemek ya da modülü büyüğüyle değiştirmek işe yarar.", "Bellek", "bolum:ram");
                // çok ayırıp az kullanan program: uzun süre açık kalınca biriken bellek (sızıntı)
                foreach (var x in ozel.Where(x => x.Value > 1.5e9).OrderByDescending(x => x.Value).Take(2)) { double w; ws.TryGetValue(x.Key, out w); if (x.Value > w * 8) ek(50, Durum.Bilgi, x.Key + " çok bellek ayırmış", x.Key + " şu an " + Y.Boyut(w) + " bellekte duruyor ama " + Y.Boyut(x.Value) + " ayırmış. Uzun süre açık kalan programlarda olur (bellek sızıntısı); bu ayrılan kısım sayfa dosyasını ve diski meşgul eder.", "Programı kapatıp yeniden açın.", "Canlı izleme", "bolum:canli"); }
            });
            dene("işlemci", () =>
            {
                var ust = cpu.Where(x => x.Value >= 3).OrderByDescending(x => x.Value).Take(3).ToList(); double gorulen = cpu.Values.Sum();
                string kim = (ust.Count > 0 ? "En çok kullananlar: " + Liste(ust, yz) + "." : "") + (topCpu - gorulen > 25 && !Y.Yonetici ? " Yükün bir kısmı, yönetici izni olmadan adı okunamayan sistem programlarından geliyor; yönetici olarak açarsanız görünür." : "");
                if (topCpu >= 80) ek(75, Durum.Uyari, "İşlemci tam yükte (%" + Math.Min(100, topCpu).ToString("0") + ")", kim.Trim(), "Bu programlar bir iş yapıyor olabilir (güncelleme, virüs taraması, dizinleme); birkaç dakika bekleyin. Sürekli böyleyse programı kapatın ya da güncelleyin.", "Canlı izleme", "bolum:canli");
                else if (ust.Count > 0 && ust[0].Value >= 25) ek(45, Durum.Bilgi, ust[0].Key + " işlemciyi meşgul ediyor (%" + ust[0].Value.ToString("0") + ")", "Ölçüm anında işlemcinin en çok bu programa çalıştığı görüldü.", "Bir iş yapmıyorsa kapatıp yeniden açın.", "Canlı izleme", "bolum:canli");
            });
            dene("ısı", () => { var i = Donanim.Isilar(); if (i.Count == 0) return; double en = i.Max(x => x.Value); if (en >= 85) ek(60, en >= 90 ? Durum.Uyari : Durum.Bilgi, "Bilgisayar ısınıyor (" + en + " °C)", "Isınan işlemci kendini korumak için yavaşlar.", "Fan ve hava kanallarını temizletin; dizüstünü düz ve sert bir yüzeyde kullanın.", "İşlemci", "bolum:cpu"); });
            dene("güç planı", () =>
            {
                string g = Y.RegS(@"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes", "ActivePowerScheme");
                if (g.Equals("a1841308-3541-4fab-bc81-f71556f20b4a", StringComparison.OrdinalIgnoreCase)) ek(50, Durum.Uyari, "Güç tasarrufu planı seçili", "Bu plan işlemciyi bilerek yavaş çalıştırır.", "Güç Seçenekleri'nden \"Dengeli\" planı seçin.", "Güç Seçenekleri", "ac:powercfg.cpl");
            });
            dene("antivirüs", () => { var av = Saglik.Antivirusler(); if (av != null && av.Count(x => x.Item2) >= 2) ek(55, Durum.Uyari, "İki antivirüs birlikte çalışıyor", string.Join(", ", av.Where(x => x.Item2).Select(x => x.Item1).ToArray()) + " aynı anda açık. Her dosyayı ikisi de tarar.", "Birini kaldırın. Windows Güvenliği tek başına yeterlidir.", "Güvenlik", "bolum:guvenlik"); });
            dene("başlangıç", () => { int n = Gecmis.Baslangiclar().Count(x => x.Acik); if (n > Saglik.BASLANGIC_COK) ek(35 + n, n > 15 ? Durum.Uyari : Durum.Bilgi, "Windows ile " + n + " program açılıyor", "Her biri açılışta disk ve bellekten pay alır, çoğu arka planda çalışmayı sürdürür.", "Gereksizleri kapatın; kapattığınız program silinmez.", "Hızlandır", "bolum:hizlandir"); });
            dene("açık kalma", () =>
            {
                double gun = Win32.GetTickCount64() / 86400000.0; bool hizli = Y.RegL(@"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled") == 1;
                if (gun > 7) ek(40, Durum.Bilgi, "Bilgisayar " + (int)gun + " gündür yeniden başlatılmadı", "Uzun süre açık kalan Windows'ta bekleyen güncellemeler tamamlanmaz, bazı programların ayırdığı bellek birikir." + (hizli ? " Hızlı başlatma açık olduğu için \"Kapat\" Windows'u tam kapatmaz; yalnız \"Yeniden başlat\" tam başlatır." : ""), "Başlat menüsünden \"Yeniden başlat\" deyin.", null, null);
                bool bekliyor; using (var k = Y.Kok(RegistryHive.LocalMachine)) { using (var a1 = k.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired")) using (var a2 = k.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending")) bekliyor = a1 != null || a2 != null; }
                if (bekliyor) ek(45, Durum.Bilgi, "Güncelleme yeniden başlatma bekliyor", "Yarım kalan güncelleme arka planda disk ve işlemci kullanabilir.", "Bilgisayarı yeniden başlatın.", null, null);
            });
            dene("çökme", () => { var g = Veri.Guc.D; if (g.MaviEkran90 > 0) ek(30, Durum.Bilgi, "Son 90 günde " + g.MaviEkran90 + " mavi ekran", "Mavi ekran çoğunlukla sürücü ya da donanım sorunudur; aynı sorun donmalara da yol açabilir.", "Ayrıntısı ve olası nedeni Çökme ve hatalar bölümünde.", "Çökme ve hatalar", "bolum:hata"); });

            Son = DateTime.Now; var l = new List<object>(); l.Add(new Not { Metin = "Ölçüm birkaç saniyelik anlık durumdur: " + DateTime.Now.ToString("HH:mm") + ". Yavaşlık sırasında Yenile'ye (F5) basarsanız o anki nedenler görünür; sayfaya iki dakikadan sonra yeniden girince de kendiliğinden yeniden ölçülür." });
            foreach (var x in a.OrderByDescending(x => x.Puan))
            {
                var k = new Kart(x.Baslik) { D = x.D }; k.Ekle("Neden", x.Neden, x.D == Durum.Kotu ? Durum.Kotu : x.D == Durum.Uyari ? Durum.Uyari : Durum.Yok).Ekle("Ne yapmalı", x.Oneri); if (x.Eylem != null) k.Dugme(x.Dugme, x.Eylem); l.Add(k);
            }
            if (!a.Any(x => x.D >= Durum.Uyari)) l.Insert(1, new Kart("Belirgin bir yavaşlık nedeni görünmüyor") { D = Durum.Iyi }.Ekle("Bellek", "%" + m.Yuk + " dolu", Durum.Iyi).Ekle("İşlemci", "%" + Math.Min(100, topCpu).ToString("0") + " meşgul", Durum.Iyi).Ekle("Ne yapmalı", "Yavaşlık belli bir programdaysa o programı güncelleyin. İnternet yavaşsa İnternet testi'ni deneyin.").Dugme("Testler", "bolum:araclar"));
            return l;
        }
    }

    // ---------------------------------------------------------------- kayıt merkezi
    // Program bilgisayara ne yazıyor, ne kadar saklıyor; tek tek ya da hepsini silme
    static class KayitMerkezi
    {
        class Kayit { public string Kod, Ad, Ne, Saklama, Yol, Durum_ = "", Ayar; public bool Klasor, Ayrintili = true; }
        static List<Kayit> Liste()
        {
            string v = Y.VeriKlasoru; Func<string, string> y = s => Path.Combine(v, s);
            return new List<Kayit> {
                new Kayit { Kod = "karakutu", Ad = "Kara kutu", Klasor = true, Yol = y("karakutu"), Ne = "Otuz saniyede bir işlemci, bellek, disk ve sıcaklık; o an öndeki programın ve en çok işlemci ile bellek kullanan programların adı.", Saklama = Kayitci.KUTU_GUN + " gün", Durum_ = ArkaPlan.Acik("karakutu") ? "Açık" : "Kapalı", Ayar = "bolum:karakutu" },
                new Kayit { Kod = "sure", Ad = "Ekran süresi", Klasor = true, Yol = y("sure"), Ne = "Önde duran programın adı ve saat saat ne kadar önde kaldığı. Pencere başlığı ve açılan site yazılmaz.", Saklama = "1 yıl", Durum_ = ArkaPlan.Acik("sure") ? "Açık" : "Kapalı", Ayar = "bolum:sure" },
                new Kayit { Kod = "ag", Ad = "Ağdaki cihazlar", Yol = AgTara.Dosya, Ne = "Ağ taramasında görülen cihazların adı, MAC adresi, ilk ve son görülme zamanı, \"tanıyorum\" işaretleri.", Saklama = "Süresiz; adı olmayan, rastgele MAC adresli cihazlar 30 gün görülmeyince silinir", Durum_ = ArkaPlan.Acik("agizle") ? "Arka planda izleniyor" : "Yalnız siz tarayınca", Ayar = "bolum:agtara" },
                new Kayit { Kod = "aygit", Ad = "Takılan aygıtlar günlüğü", Yol = Nobetci.Dosya, Ne = "Program açıkken takılıp çıkarılan aygıtların adı, türü ve zamanı.", Saklama = "En çok 1 MB; dolunca eskileri silinir", Durum_ = Ayar.Al("aygit_gunlugu") == "0" ? "Kapalı" : "Program açıkken yazılır" },
                new Kayit { Kod = "karne", Ad = "Parça karnesi", Klasor = true, Yol = y("karne"), Ne = "Parçaların modeli ve seri numarası. Servisten dönen bilgisayarda neyin değiştiğini görmek için; yalnız bir parça değişince yeni dosya eklenir.", Saklama = "Süresiz", Durum_ = "Her açılışta denetlenir" },
                new Kayit { Kod = "disk", Ad = "Disk geçmişi", Klasor = true, Yol = DiskGecmisi.Klasor, Ne = "Disklerin günde bir kez çalışma saati, kalan ömür, yazılan veri, sıcaklık ve bozuk sektör sayısı. Dosya adında seri numarası yerine karışık bir kod vardır.", Saklama = "Disk başına yaklaşık 3 yıl", Durum_ = "Program açılınca, günde bir" },
                new Kayit { Kod = "olcum", Ad = "Test sonuçları", Yol = y("olcumler.tsv"), Ne = "Disk, işlemci ve internet testlerinin sonuçları; internet testinde paket hızı ve bağlantı türü.", Saklama = "Süresiz", Durum_ = "Test yaptıkça" },
                new Kayit { Kod = "hata", Ad = "Programın hata günlüğü", Yol = y("hata.txt"), Ne = "Bu programın kendi hataları. Sorun bildirirken işe yarar.", Saklama = "En çok 512 KB", Durum_ = "Hata olunca" },
                new Kayit { Kod = "ayar", Ad = "Ayarlar", Yol = y("ayar.txt"), Ne = "Tema, yazı boyutu, açtığınız kayıtlar, internet paketi hızı, raporda ayrıca gizlenecek sözcükler.", Saklama = "Süresiz", Ayrintili = false } };
        }
        static long[] Olc(Kayit k)      // boyut, dosya sayısı, en eski, en yeni (tick)
        {
            var r = new long[4]; try
            {
                IEnumerable<FileInfo> f = k.Klasor ? (Directory.Exists(k.Yol) ? new DirectoryInfo(k.Yol).GetFiles("*", SearchOption.AllDirectories) : new FileInfo[0]) : (File.Exists(k.Yol) ? new[] { new FileInfo(k.Yol) } : new FileInfo[0]);
                foreach (var x in f) { r[0] += x.Length; r[1]++; long t = x.LastWriteTime.Ticks; if (r[2] == 0 || t < r[2]) r[2] = t; if (t > r[3]) r[3] = t; }
            }
            catch { }
            return r;
        }
        public static List<object> Bolum()
        {
            var l = new List<object>(); string v = Y.VeriKlasoru;
            l.Add(new Not { Metin = "PC Röntgeni yalnız bu bilgisayara yazar, hiçbir kaydı internete göndermez. Bütün kayıtlar şu klasörde: " + v.Replace(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "%LOCALAPPDATA%"), Dugme = Directory.Exists(v) ? "Klasörü aç" : null, Eylem = Directory.Exists(v) ? "ac:" + v : null });
            if (Program.BaskaHesap) l.Add(new Not { D = Durum.Uyari, Metin = "Bu pencere yönetici izni veren başka bir hesapla (" + Environment.UserName + ") açıldı. Aşağıdakiler o hesabın kayıtlarıdır; burada sildikleriniz kendi hesabınızın kayıtlarını silmez. Kendi kayıtlarınız için programı kendi hesabınızla açın." });
            foreach (var k in Liste())
            {
                var o = Olc(k); var kt = new Kart(k.Ad, k.Durum_); kt.Ekle("Ne yazılır", k.Ne).Ekle("Saklama", k.Saklama);
                if (o[1] == 0) kt.Ekle("Şu an", "Kayıt yok"); else { kt.Ekle("Boyut", Y.Boyut(o[0]) + (k.Klasor ? ", " + o[1] + " dosya" : "")); if (k.Ayrintili) { if (k.Klasor && o[1] > 1) kt.Ekle("En eski", Y.Tarih(new DateTime(o[2]))); kt.Ekle("Son yazma", Y.Tarih(new DateTime(o[3]))); } }
                if (o[1] > 0) kt.Dugme(k.Kod == "ayar" ? "Ayarları sıfırla" : "Sil", "kayit-sil:" + k.Kod); if (k.Kod == "aygit") kt.Dugme(Ayar.Al("aygit_gunlugu") == "0" ? "Yazmaya başla" : "Yazmayı durdur", "kayit-sil:aygit-" + (Ayar.Al("aygit_gunlugu") == "0" ? "ac" : "kapat")); if (k.Ayar != null) kt.Dugme("Sayfasına git", k.Ayar);
                l.Add(kt);
            }
            var bk = new Kart("Windows ile başlama", ArkaPlan.Baslangicta ? "Açık" : ArkaPlan.KayitVar ? "Kayıtlı ama kapatılmış" : "Kayıtlı değil"); bk.Ekle("Ne yazılır", "Kayıtlardan biri açıksa, Windows açılınca programın simge olarak başlaması için başlangıç listesine bir satır (HKCU\\…\\Run).").Ekle("Saklama", "Bütün kayıtları kapatınca kendiliğinden silinir"); if (ArkaPlan.KayitVar) bk.Dugme("Kaldır", "kayit-sil:baslangic"); l.Add(bk);
            l.Add(new Not { Metin = "Hepsini silerseniz bütün kayıtlar kapanır, bu klasör silinir ve başlangıç kaydı kaldırılır. Program açık kaldıkça ya da yeniden açtığınızda parça karnesi, disk geçmişi ve takılan aygıtlar günlüğü yeniden yazılır; hiç iz kalmasın isterseniz sonra programı kapatıp exe dosyasını silin.", D = Durum.Uyari, Dugme = "Hepsini sil ve izleri kaldır", Eylem = "kayit-sil:hepsi" });
            return l;
        }
        static bool Sor(string s) { return MessageBox.Show(s, "Kayıt merkezi", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes; }
        static void SilYol(Kayit k) { if (k.Klasor) { if (Directory.Exists(k.Yol)) Directory.Delete(k.Yol, true); } else if (File.Exists(k.Yol)) File.Delete(k.Yol); }
        // Ayarlar silinince açık pencere de varsayılan görünüme dönsün
        static void GorunumSifirla() { Arayuz.OlcekKoy(1, false); Arayuz.TemaBaslat(); }
        static void Tazele() { AgSayfa.Unut(); foreach (string k in new[] { "karakutu", "sure", "karne", "disk", "kayitlar" }) { var b = Bolumler.L.FirstOrDefault(x => x.Kod == k); if (b != null) b.Icerik = null; } }
        // Eylem: kayıt kodu, "aygit-ac" / "aygit-kapat", "baslangic" ya da "hepsi". Bir şey değiştiyse true.
        public static bool Sil(string kod)
        {
            try
            {
                if (kod == "aygit-kapat" || kod == "aygit-ac") { Ayar.Koy("aygit_gunlugu", kod == "aygit-ac" ? "1" : "0"); return true; }
                if (kod == "baslangic") { if (!Sor("Windows başlangıcındaki PC Röntgeni kaydı kaldırılsın mı?\n\nAçık kayıtlar, program siz açana kadar tutulmaz.")) return false; ArkaPlan.BaslangicaKoy(false); Tazele(); return true; }
                if (kod == "hepsi")
                {
                    if (!Sor("Bütün kayıtlar kapatılıp silinsin mi?\n\n• Kara kutu, ekran süresi ve ağ izleme kapanır\n• " + Y.VeriKlasoru.Replace(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "%LOCALAPPDATA%") + " klasörü silinir\n• Windows başlangıç kaydı kaldırılır\n\nBu işlem geri alınamaz.")) return false;
                    ArkaPlan.HepsiniKapat(); EkranSuresi.Sifirla(); Ayar.Sifirla(); Exception son = null;
                    for (int i = 0; i < 3; i++) try { if (Directory.Exists(Y.VeriKlasoru)) Directory.Delete(Y.VeriKlasoru, true); son = null; break; } catch (Exception e) { son = e; Thread.Sleep(400); }
                    GorunumSifirla(); Tazele(); Arayuz.Bildir(son == null ? "Bütün kayıtlar silindi." : "Kayıtların çoğu silindi; bazı dosyalar kullanımda olduğu için kaldı: " + son.Message); return true;
                }
                var k = Liste().FirstOrDefault(x => x.Kod == kod); if (k == null) return false;
                if (!Sor(k.Ad + (k.Kod == "ayar" ? " sıfırlansın mı?\n\nTema, yazı boyutu ve açtığınız kayıtlar varsayılana döner." : " kayıtları silinsin mi?\n\nBu işlem geri alınamaz."))) return false;
                if (k.Kod == "ayar") { ArkaPlan.HepsiniKapat(); Ayar.Sifirla(); GorunumSifirla(); } else SilYol(k);
                if (k.Kod == "sure") EkranSuresi.Sifirla(); Tazele(); return true;
            }
            catch (Exception e) { Arayuz.Bildir("Silinemedi: " + e.Message); Tazele(); return true; }
        }
    }

    // ---------------------------------------------------------------- disk geçmişi
    // Her disk için günde bir satır: zamanla aşınma hızı ve kalan ömür tahmini
    static class DiskGecmisi
    {
        public static string Klasor { get { return Path.Combine(Y.VeriKlasoru, "disk"); } }
        class Kayit { public DateTime T; public double Saat = -1, Omur = -1, Yazilan = -1, Isi = -1, Ayrilan = -1, Bekleyen = -1; }
        static bool Uygun(FizikselDisk d) { return !d.Cikarilir && d.Veriyolu != "USB" && d.Veriyolu != "SD kart" && d.Tur != "Sanal disk" && d.SmartOkundu && (d.Saat.HasValue || d.Omur.HasValue || d.Yazilan.HasValue); }
        // Dosya adında seri numarası değil, ondan türetilen kısa kod
        public static string Dosya(FizikselDisk d) { using (var s = System.Security.Cryptography.SHA1.Create()) return Path.Combine(Klasor, BitConverter.ToString(s.ComputeHash(Encoding.UTF8.GetBytes(d.Model + "|" + d.Seri))).Replace("-", "").Substring(0, 12).ToLowerInvariant() + ".tsv"); }
        static string Ham(FizikselDisk d, int id) { var o = d.Smart.FirstOrDefault(x => x.Id == id); return o == null ? "" : (o.Ham & 0xFFFFFFFF).ToString(CultureInfo.InvariantCulture); }
        static string S(double? v) { return v.HasValue ? v.Value.ToString("0", CultureInfo.InvariantCulture) : ""; }
        public static void Kaydet()
        {
            try
            {
                foreach (var d in Veri.Disk.D.Where(Uygun))
                {
                    string f = Dosya(d), bugun = DateTime.Today.ToString("yyyy-MM-dd"); var l = File.Exists(f) ? File.ReadAllLines(f, Encoding.UTF8).ToList() : new List<string>();
                    if (l.Any(x => x.StartsWith(bugun + "\t"))) continue; if (l.Count == 0) l.Add("# " + d.Model.Replace('\t', ' ') + "\ttarih\tsaat\tömür %\tyazılan bayt\tsıcaklık\tyeniden ayrılan\tbekleyen");
                    l.Add(bugun + "\t" + S(d.Saat) + "\t" + S(d.Omur) + "\t" + S(d.Yazilan) + "\t" + S(d.Sicaklik) + "\t" + Ham(d, 5) + "\t" + Ham(d, 197));
                    if (l.Count > 1100) l = new[] { l[0] }.Concat(l.Skip(l.Count - 1000)).ToList();
                    Directory.CreateDirectory(Klasor); Y.GuvenliYaz(f, l);
                }
            }
            catch (Exception e) { Y.Gunluk("disk geçmişi", e); }
        }
        static List<Kayit> Oku(FizikselDisk d)
        {
            var r = new List<Kayit>(); try
            {
                string f = Dosya(d); if (!File.Exists(f)) return r; Func<string, double> n = s => { double v; return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : -1; };
                foreach (string s in File.ReadAllLines(f, Encoding.UTF8)) { if (s.StartsWith("#")) continue; var p = s.Split('\t'); DateTime t; if (p.Length < 7 || !DateTime.TryParseExact(p[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) continue; r.Add(new Kayit { T = t, Saat = n(p[1]), Omur = n(p[2]), Yazilan = n(p[3]), Isi = n(p[4]), Ayrilan = n(p[5]), Bekleyen = n(p[6]) }); }
            }
            catch (Exception e) { Y.Gunluk("disk geçmişi oku", e); }
            return r.OrderBy(x => x.T).ToList();
        }
        // ömür yüzdesinin yıllık düşüşü ve kalan yıl (yeterli veri yoksa -1)
        static double[] Hiz(List<Kayit> l)
        {
            var o = l.Where(x => x.Omur >= 0).ToList(); if (o.Count < 2) return new[] { -1.0, -1.0 }; var a = o.First(); var b = o.Last(); double gun = (b.T - a.T).TotalDays, dus = a.Omur - b.Omur;
            if (gun < 30 || dus < 1) return new[] { -1.0, -1.0 }; double yil = dus / gun * 365.25; return new[] { yil, b.Omur / yil };
        }
        public static List<object> Icerik(FizikselDisk d)
        {
            var l = new List<object>(); if (!Uygun(d)) return l; var g = Oku(d); if (g.Count == 0) return l;
            var k = new Kart("Gidişat: " + d.Model, "Bu programın günlük kayıtlarından"); var a = g.First(); var b = g.Last(); double gun = (b.T - a.T).TotalDays;
            k.Ekle("İlk kayıt", a.T.ToString("dd.MM.yyyy") + " (" + g.Count + " gün kaydedildi)");
            if (g.Count < 2 || gun < 7) { k.Ekle("Durum", "Gidişat için birkaç hafta veri gerekiyor. Program açıldıkça günde bir ölçüm eklenir."); l.Add(k); return l; }
            if (a.Omur >= 0 && b.Omur >= 0) k.Ekle("Kalan ömür", "%" + a.Omur + " → %" + b.Omur);
            var h = Hiz(g); if (h[0] > 0) k.Ekle("Aşınma hızı", "yılda yaklaşık %" + h[0].ToString("0.#", Y.TR)).Ekle("Bu hızla kalan süre", h[1] > 50 ? "50 yıldan fazla" : h[1] < 1 ? "1 yıldan az" : "yaklaşık " + h[1].ToString("0.#", Y.TR) + " yıl", h[1] < 1 ? Durum.Kotu : h[1] < 3 ? Durum.Uyari : Durum.Iyi);
            if (a.Yazilan > 0 && b.Yazilan > a.Yazilan) k.Ekle("Günde yazılan", "ortalama " + Y.SatisBoyut((b.Yazilan - a.Yazilan) / gun));
            if (a.Saat >= 0 && b.Saat > a.Saat) k.Ekle("Günde çalışma", "ortalama " + ((b.Saat - a.Saat) / gun).ToString("0.#", Y.TR) + " saat");
            if (b.Ayrilan > a.Ayrilan && a.Ayrilan >= 0) k.Ekle("Bozuk sektör", "ilk kayıtta " + a.Ayrilan + ", şimdi " + b.Ayrilan + ". Artıyorsa disk bozuluyor demektir.", Durum.Kotu);
            if (b.Bekleyen > 0) k.Ekle("Şüpheli sektör", b.Bekleyen.ToString("0"), Durum.Kotu);
            l.Add(k);
            var oo = g.Where(x => x.Omur >= 0).ToList(); var yz = g.Where(x => x.Yazilan > 0).ToList();
            if (oo.Count >= 2 && oo.First().Omur != oo.Last().Omur) { var gr = new Grafik { Baslik = "Kalan ömür: " + d.Model, Aciklama = "Günlük kayıtlar", Birim = "%", Tur = "cizgi", EnAzUst = 100 }; foreach (var x in oo.Skip(Math.Max(0, oo.Count - 120))) { gr.Etiket.Add(x.T.ToString("dd.MM.yy")); gr.Deger.Add(x.Omur); gr.Ipucu.Add(x.T.ToString("dd.MM.yyyy") + ": %" + x.Omur); } l.Add(gr); }
            else if (yz.Count >= 2) { var gr = new Grafik { Baslik = "Toplam yazılan: " + d.Model, Aciklama = "Günlük kayıtlar, TB", Birim = " TB", Tur = "cizgi" }; foreach (var x in yz.Skip(Math.Max(0, yz.Count - 120))) { gr.Etiket.Add(x.T.ToString("dd.MM.yy")); gr.Deger.Add(Math.Round(x.Yazilan / 1e12, 2)); gr.Ipucu.Add(x.T.ToString("dd.MM.yyyy") + ": " + Y.SatisBoyut(x.Yazilan)); } l.Add(gr); }
            return l;
        }
        // Sağlık kontrolüne: bozuk sektör artışı, kısa kalan ömür
        public static List<Tuple<Durum, string, string>> Uyarilar() { var r = new List<Tuple<Durum, string, string>>(); foreach (var d in Veri.Disk.D.Where(Uygun)) r.AddRange(Uyari(d)); return r; }
        public static List<Tuple<Durum, string, string>> Uyari(FizikselDisk d)
        {
            var r = new List<Tuple<Durum, string, string>>();
            {
                var g = Oku(d); if (g.Count < 2) return r; var son = g.Last(); var ay = g.LastOrDefault(x => x.T <= son.T.AddDays(-30)) ?? g.First();
                if (ay.Ayrilan >= 0 && son.Ayrilan > ay.Ayrilan) r.Add(Tuple.Create(Durum.Kotu, "Bozuk sektör sayısı artıyor: " + d.Model, ay.T.ToString("dd.MM.yyyy") + " tarihinde " + ay.Ayrilan + ", şimdi " + son.Ayrilan + ". Disk bozuluyor olabilir; hemen yedek alın."));
                var h = Hiz(g); if (h[1] >= 0 && h[1] < 1) r.Add(Tuple.Create(Durum.Uyari, "SSD bu hızla bir yıl dolmadan ömrünü tamamlayabilir: " + d.Model, "Yılda yaklaşık %" + h[0].ToString("0", Y.TR) + " aşınıyor, %" + son.Omur + " kaldı. Yedeklerinizi düzenli alın."));
            }
            return r;
        }
    }

    // ---------------------------------------------------------------- açılış süresi
    static class AcilisSuresi
    {
        const string LOG = "Microsoft-Windows-Diagnostics-Performance/Operational";
        static double Sn(string ms) { double v; return double.TryParse(ms, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v / 1000 : -1; }
        static string Sure(double sn) { return sn < 0 ? "" : sn < 60 ? sn.ToString("0.#", Y.TR) + " sn" : ((int)(sn / 60)) + " dk " + ((int)(sn % 60)) + " sn"; }
        public static List<object> Bolum()
        {
            // yönetici izni olmadan okunamaz; bu bir hata sayılmaz, sayfada söylenir
            var l = new List<object>(); bool izinYok = false; var o = Olay.Oku(LOG, "*[System[(EventID>=100 and EventID<=110)]]", 4000, e => { if (e is UnauthorizedAccessException) izinYok = true; else Y.Gunluk("açılış süresi", e); });
            if (izinYok) l.Add(new Not { Metin = "Windows açılış ölçümlerini yalnız yönetici izniyle gösteriyor.", Dugme = "Yönetici olarak aç", Eylem = "yonetici", D = Durum.Uyari });
            var ac = o.Where(x => x.Id == 100 && Sn(x.V("BootTime")) > 0).OrderBy(x => x.T).ToList();
            if (ac.Count > 0)
            {
                var s = ac.Last(); double top = Sn(s.V("BootTime")), ana = Sn(s.V("MainPathBootTime")), son = Sn(s.V("BootPostBootTime")); var ort = ac.Skip(Math.Max(0, ac.Count - 10)).Select(x => Sn(x.V("MainPathBootTime"))).Where(x => x > 0).OrderBy(x => x).ToList();
                var k = new Kart("Son açılış", Y.Tarih(s.T)); k.Ekle("Masaüstü gelene kadar", Sure(ana), ana > 90 ? Durum.Uyari : ana > 0 && ana < 40 ? Durum.Iyi : Durum.Yok).Ekle("Masaüstünden sonra hazır olana kadar", Sure(son)).Ekle("Toplam", Sure(top));
                if (ort.Count >= 3) k.Ekle("Son " + ort.Count + " açılışın ortası", Sure(ort[ort.Count / 2]) + " (masaüstüne kadar)");
                k.Ekle("Not", "Windows yalnız tam açılışları ölçer; uykudan dönüş ve hızlı başlatmalı açılış burada görünmez."); l.Add(k);
                var g = new Grafik { Baslik = "Son açılışlar", Aciklama = "Masaüstü gelene kadar geçen süre, saniye", Birim = " sn" }; foreach (var x in ac.Skip(Math.Max(0, ac.Count - 30))) { double a = Sn(x.V("MainPathBootTime")); if (a <= 0) continue; g.Etiket.Add(x.T.ToString("dd.MM")); g.Deger.Add(Math.Round(a, 1)); g.Ipucu.Add(Y.Tarih(x.T) + ": masaüstüne kadar " + Sure(a) + ", sonrası " + Sure(Sn(x.V("BootPostBootTime")))); }
                if (g.Deger.Count >= 2) l.Add(g);
            }
            else if (!izinYok) l.Add(new Not { Metin = "Windows bu bilgisayarda açılış ölçümü kaydetmemiş. Hızlı başlatma açıksa ya da bilgisayar hep uykuya alınıyorsa tam açılış olmaz." });
            // 101 program, 102 sürücü, 103 hizmet, 106 arka plan işi, 109 aygıt: "her zamankinden yavaş başladı" kayıtları
            var tur = new Dictionary<int, string> { { 101, "Program" }, { 102, "Sürücü" }, { 103, "Hizmet" }, { 104, "Yazı tipi önbelleği" }, { 105, "Ekran" }, { 106, "Arka plan işi" }, { 107, "Uygulama hazırlığı" }, { 108, "Tema" }, { 109, "Aygıt" }, { 110, "Oturum" } };
            var y = o.Where(x => x.Id > 100 && x.Id <= 110).Select(x => new { Tur = tur.ContainsKey(x.Id) ? tur[x.Id] : "Diğer", Ad = (x.V("FriendlyName") != "" ? x.V("FriendlyName") : x.V("Name")).Trim(), Gec = Sn(x.V("DegradationTime")), x.T }).Where(x => x.Ad != "" && x.Gec > 0).GroupBy(x => x.Tur + "|" + x.Ad).Select(q => new { q.First().Tur, q.First().Ad, Kez = q.Count(), Ort = q.Average(x => x.Gec), Son = q.Max(x => x.T) }).OrderByDescending(x => x.Ort * x.Kez).Take(40).ToList();
            if (o.Count > 0 || !izinYok) { var t = new Tablo("Açılışı yavaşlatanlar", "Ne", "Tür", "Ek gecikme (ortalama)", "Kaç açılışta", "En son") { Aciklama = "Windows'un \"her zamankinden yavaş başladı\" diye kaydettikleri.", Bos = "Windows açılışı yavaşlatan bir şey kaydetmemiş." }.Genislik(4, 1.3, 1.6, 1.1, 1.4); foreach (var x in y) t.Ekle(x.Ad, x.Tur, new Hucre { M = Sure(x.Ort), S = x.Ort }, x.Kez, Hucre.Tarih(x.Son)); l.Add(t); }
            l.Add(Gorevler());
            l.Add(new Not { Metin = "Windows ile açılan programları kapatmak açılışı en çok kısaltan iştir.", Dugme = "Hızlandır", Eylem = "bolum:hizlandir" });
            return l;
        }
        static bool Microsofttan(string yol) { try { string f = Environment.ExpandEnvironmentVariables((yol ?? "").Trim('"')); return File.Exists(f) && (FileVersionInfo.GetVersionInfo(f).CompanyName ?? "").StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase); } catch { return false; } }
        // Başlangıç listesinde görünmeyen ama açılışta ya da oturum açılınca çalışan zamanlanmış görevler
        static Tablo Gorevler()
        {
            var t = new Tablo("Açılışta çalışan zamanlanmış görevler", "Görev", "Ne zaman", "Program", "Durum") { Aciklama = "Microsoft'un kendi görevleri gösterilmez. Görev Zamanlayıcı'dan kapatılabilir.", Bos = "Microsoft dışı böyle bir görev yok." }.Genislik(3, 1.6, 4.4, 1);
            try
            {
                dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service")); s.Connect(); var kuyruk = new Queue<object>(); kuyruk.Enqueue(s.GetFolder("\\")); int say = 0;
                while (kuyruk.Count > 0 && say++ < 400)
                {
                    dynamic f = kuyruk.Dequeue(); string fy = f.Path; if (fy.StartsWith("\\Microsoft", StringComparison.OrdinalIgnoreCase)) continue;
                    foreach (dynamic a in f.GetFolders(0)) kuyruk.Enqueue(a);
                    foreach (dynamic g in f.GetTasks(1))
                        try
                        {
                            dynamic tn = g.Definition; var ne = new List<string>(); foreach (dynamic tr in tn.Triggers) { int tp = tr.Type; if (tp == 8) ne.Add("Açılışta"); else if (tp == 9) ne.Add("Oturum açılınca"); } if (ne.Count == 0) continue;
                            string prog = ""; foreach (dynamic ey in tn.Actions) { if ((int)ey.Type == 0) { prog = (string)ey.Path; string ar = ey.Arguments; if (!string.IsNullOrEmpty(ar)) prog += " " + ar; break; } }
                            string ilk = Gecmis.ExeBul(prog); if (Microsofttan(ilk)) continue; bool acik = g.Enabled;
                            t.Ekle((string)g.Name, string.Join(", ", ne.Distinct().ToArray()), Hucre.Gizli(prog), new Hucre { M = acik ? "Açık" : "Kapalı" });
                        }
                        catch { }
                }
            }
            catch (Exception e) { Y.Gunluk("zamanlanmış görevler", e); t.Bos = "Zamanlanmış görevler okunamadı."; }
            return t;
        }
    }
}
