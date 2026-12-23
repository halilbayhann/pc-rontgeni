// 1.2 ile gelen düzeltme ve özelliklerin sınamaları (yalnız TEST derlemesinde): uydurma verilerle
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace PCRontgeni
{
    static class Deneme12
    {
        static int iyi, kotu;
        static void Say(Action<string> yaz, string ad, bool ok, string ek = "") { if (ok) iyi++; else kotu++; yaz((ok ? "  tamam  " : "  HATA   ") + ad + (ek != "" ? "  [" + ek + "]" : "")); }
        static void Dene(Action<string> yaz, string ad, Action f) { try { f(); } catch (Exception e) { kotu++; yaz("  HATA   " + ad + " çöktü: " + e); } }

        public static void Hepsi(Action<string> yaz)
        {
            yaz("1.2 sınamaları");
            Dene(yaz, "nvme", () =>
            {
                Func<int, int, int, int, FizikselDisk> nv = (kritik, yedek, esik, kul) => { var b = new byte[600]; int k = 40; b[k] = (byte)kritik; BitConverter.GetBytes((ushort)(273 + 45)).CopyTo(b, k + 1); b[k + 3] = (byte)yedek; b[k + 4] = (byte)esik; b[k + 5] = (byte)kul; BitConverter.GetBytes(1000UL).CopyTo(b, k + 128); var d = new FizikselDisk { Model = "Deneme NVMe", Tur = "NVMe SSD", Veriyolu = "NVMe" }; Diskler.NvmeCoz(b, k, d); return d; };
                var x = nv(0, 100, 10, 3); Say(yaz, "nvme sağlam", x.D == Durum.Iyi && x.Omur == 97 && x.Sicaklik == 45 && x.Saat == 1000, x.D + " ömür " + x.Omur);
                x = nv(2, 100, 10, 3); Say(yaz, "nvme yalnız sıcaklık bayrağı: dikkat (sorun değil)", x.D == Durum.Uyari && x.Uyarilar.Any(u => u.Contains("sıcaklık")), x.D.ToString());
                x = nv(4, 100, 10, 3); Say(yaz, "nvme başka bayrak: sorun", x.D == Durum.Kotu, x.D.ToString());
                x = nv(0, 10, 10, 3); Say(yaz, "nvme yedek eşiğe eşit: sorun değil", x.D == Durum.Iyi, x.D.ToString());
                x = nv(0, 9, 10, 3); Say(yaz, "nvme yedek eşiğin altında: sorun", x.D == Durum.Kotu, x.D.ToString());
                x = new FizikselDisk { Tur = "NVMe SSD" }; Say(yaz, "nvme ısı sınırı varsayılanı 70", x.IsiSiniri == 70); x.UyariIsi = 82; Say(yaz, "diskin kendi ısı sınırı kullanılır", x.IsiSiniri == 82); Say(yaz, "hdd ısı sınırı 55", new FizikselDisk { Tur = "HDD" }.IsiSiniri == 55);
            });
            Dene(yaz, "smart", () =>
            {
                Func<int[][], byte[]> yap = l => { var b = new byte[512]; for (int i = 0; i < l.Length; i++) { int k = 2 + i * 12; b[k] = (byte)l[i][0]; b[k + 3] = b[k + 4] = (byte)l[i][1]; BitConverter.GetBytes(l[i][2]).CopyTo(b, k + 5); } return b; };
                var s = new FizikselDisk { Model = "Deneme SSD", Tur = "SSD" }; Diskler.SmartCoz(yap(new[] { new[] { 169, 60, 60 }, new[] { 231, 88, 88 } }), null, s); Say(yaz, "231 numara 169'dan önce gelir", s.Omur == 88, "ömür " + s.Omur);
                s = new FizikselDisk { Model = "Deneme SSD", Tur = "SSD" }; Diskler.SmartCoz(yap(new[] { new[] { 169, 60, 60 } }), null, s); var o = s.Smart.First(z => z.Id == 169); Say(yaz, "169 yalnızsa ömür, açıklamada uyarı", s.Omur == 60 && o.Yorum.Contains("üreticiye göre"), o.Yorum);
            });
            Dene(yaz, "batarya", () => { Say(yaz, "göreli bataryada sağlık hesaplanmaz", new Batarya { Goreli = true, Tasarim = 100, Dolu = 50 }.Saglik < 0); Say(yaz, "normal batarya %50", Math.Abs(new Batarya { Tasarim = 100, Dolu = 50 }.Saglik - .5) < 1e-9); });
            Dene(yaz, "ram", () => { var r = new RamBilgi(); r.L.Add(new RamModul { Lehimli = true }); r.L.Add(new RamModul { Lehimli = true }); Say(yaz, "hepsi lehimli", r.Lehimli); r.L.Add(new RamModul()); Say(yaz, "biri takılabilir: lehimli sayılmaz", !r.Lehimli); });
            Dene(yaz, "disk geçmişi", () => DiskGecmisiDene(yaz));
            Dene(yaz, "csv", () => { var t = new Tablo("x", "a", "b"); t.Ekle("=1+2", "@SUM(A1)"); t.Ekle("-3", "normal"); string c = Rapor.Csv(t); Say(yaz, "csv formülleri metne çevrilir", c.Contains("\"'=1+2\"") && c.Contains("\"'@SUM(A1)\"") && c.Contains("\"'-3\"") && c.Contains("\"normal\""), c.Replace("\r\n", " / ")); });
            Dene(yaz, "gizli hücre", () =>
            {
                var t = new Tablo("x", "a"); t.Ekle(new Hucre { M = "Samsung 970, seri S123ABC", G = true, GM = "Samsung 970, seri (gizlendi)" }); t.Ekle(Hucre.Gizli("\\\\SUNUCU\\yazici")); string c = Rapor.Csv(t, true);
                Say(yaz, "gizli raporda parça adı kalır, seri gider", c.Contains("Samsung 970, seri (gizlendi)") && !c.Contains("S123ABC") && !c.Contains("SUNUCU"), c.Replace("\r\n", " / "));
            });
            Dene(yaz, "geçici klasör", () =>
            {
                string yerel = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), kok = Path.GetPathRoot(yerel);
                Say(yaz, "sürücü kökü geçici sayılmaz", !Temizlik.GuvenliGecici(kok)); Say(yaz, "kullanıcı klasörü geçici sayılmaz", !Temizlik.GuvenliGecici(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))); Say(yaz, "masaüstü geçici sayılmaz", !Temizlik.GuvenliGecici(Environment.GetFolderPath(Environment.SpecialFolder.Desktop)));
                Say(yaz, "Windows klasörü geçici sayılmaz", !Temizlik.GuvenliGecici(Environment.GetFolderPath(Environment.SpecialFolder.Windows))); Say(yaz, "LocalAppData\\Temp geçicidir", Temizlik.GuvenliGecici(Path.Combine(yerel, "Temp")));
                string d = Path.Combine(Path.GetTempPath(), "PCR deneme belge"); Directory.CreateDirectory(d); try { Say(yaz, "adında Temp olmayan klasör geçici sayılmaz", !Temizlik.GuvenliGecici(d)); } finally { Directory.Delete(d); }
            });
            Dene(yaz, "sürücü yardımcısı", () =>
            {
                var a = new Aygit { Id = "USB\\VID_1234&PID_5678\\0001", Ad = "", Sorun = 28 }; a.Kimlikler.Add("USB\\VID_1234&PID_5678&REV_0100"); a.Kimlikler.Add("USB\\Class_0E&SubClass_01&Prot_00"); var b = SurucuYardim.Bilgi(a);
                Say(yaz, "USB sınıfından kamera tanınır", b[0].IndexOf("kamera", StringComparison.OrdinalIgnoreCase) >= 0, string.Join(" | ", b)); a = new Aygit { Id = "HDAUDIO\\FUNC_01&VEN_10EC&DEV_0256\\1", Sorun = 28 }; b = SurucuYardim.Bilgi(a); Say(yaz, "HDAUDIO ses olarak tanınır", (b[0] + b[3]).IndexOf("ses", StringComparison.OrdinalIgnoreCase) >= 0 || b[3].Contains("Realtek"), string.Join(" | ", b));
                Say(yaz, "her sorun koduna öneri var", new[] { 1, 10, 22, 28, 43, 99 }.All(k => SurucuYardim.NeYapmali(k).Length > 20));
            });
            Dene(yaz, "başlangıç onay baytı", () => { var k = Gecmis.OnayBayt(null, false); Say(yaz, "kapatınca tek bayt", (k[0] & 1) == 1 && k.Length == 12); Say(yaz, "açınca çift bayt", (Gecmis.OnayBayt(k, true)[0] & 1) == 0); });
            Dene(yaz, "kayıt merkezi", () =>
            {
                var l = KayitMerkezi.Bolum(); var kartlar = l.OfType<Kart>().ToList(); Say(yaz, "kayıt merkezi bütün kayıtları gösterir", kartlar.Count >= 10, kartlar.Count + " kart: " + string.Join(", ", kartlar.Select(k => k.Baslik).ToArray()));
                Say(yaz, "hepsini sil düğmesi var", l.OfType<Not>().Any(n => n.Eylem == "kayit-sil:hepsi")); Say(yaz, "raporda kayıt merkezi yok", !Rapor.Secilen(true, false).Any(b => b.Kod == "kayitlar"));
                Ayar.Koy("aygit_gunlugu", "0"); Say(yaz, "aygıt günlüğü kapatılabilir", KayitMerkezi.Bolum().OfType<Kart>().Any(k => k.Dugmeler.Any(d => d[1] == "kayit-sil:aygit-ac"))); Ayar.Koy("aygit_gunlugu", "1");
            });
            Dene(yaz, "neden yavaş", () => { var sw = System.Diagnostics.Stopwatch.StartNew(); var l = NedenYavas.Bolum(); var k = l.OfType<Kart>().ToList(); Say(yaz, "neden yavaş en az bir kart verir", k.Count >= 1, sw.ElapsedMilliseconds + " ms: " + string.Join(" / ", k.Select(x => x.Baslik).ToArray())); });
            Dene(yaz, "açılış süresi", () => { var sw = System.Diagnostics.Stopwatch.StartNew(); var l = AcilisSuresi.Bolum(); Say(yaz, "açılış süresi okunur", l.Count >= 2, sw.ElapsedMilliseconds + " ms, " + l.Count + " öğe: " + string.Join(" / ", l.Select(x => x is Kart ? ((Kart)x).Baslik : x is Tablo ? ((Tablo)x).Baslik + " (" + ((Tablo)x).Satirlar.Count + ")" : x is Grafik ? ((Grafik)x).Baslik : x is Not ? "not" : "?").ToArray())); });
            Dene(yaz, "görünüm", () =>
            {
                string once = Arayuz.TemaAdi; Arayuz.TemaSec("karsit"); var z = (SolidColorBrush)Application.Current.Resources["Zemin"]; var y = (SolidColorBrush)Application.Current.Resources["Yazi"];
                Say(yaz, "yüksek karşıtlık: siyah zemin, beyaz yazı", Arayuz.SistemKarsit || (z.Color == Colors.Black && y.Color == Colors.White && Arayuz.Koyu), z.Color + " " + y.Color); Arayuz.TemaSec(once);
                double o = Arayuz.Olcek.ScaleX; Arayuz.OlcekKoy(5, false); Say(yaz, "yakınlaştırma en çok %160", Arayuz.Olcek.ScaleX == 1.6); Arayuz.OlcekKoy(.1, false); Say(yaz, "en az %80", Arayuz.Olcek.ScaleX == .8); Arayuz.OlcekKoy(1.25, false); Say(yaz, "onda bire yuvarlanır", Math.Abs(Arayuz.Olcek.ScaleX - 1.3) < 1e-9 || Math.Abs(Arayuz.Olcek.ScaleX - 1.2) < 1e-9, Arayuz.Olcek.ScaleX.ToString()); Arayuz.OlcekKoy(o, false);
            });
            Dene(yaz, "1.2.1", () =>
            {
                Say(yaz, "gizli raporda 'Neden yavaş?' yok, açık raporda var", !Rapor.Secilen(false, true).Any(b => b.Kod == "yavas") && Rapor.Secilen(false, false).Any(b => b.Kod == "yavas"));
                var v = typeof(Deneme12).Assembly.GetName().Version; Say(yaz, "dosya sürümü program sürümüyle aynı", (v.Major + "." + v.Minor + "." + v.Build).StartsWith(Y.Surum) || Y.Surum == v.Major + "." + v.Minor, v + " / " + Y.Surum);
                Say(yaz, "eşikler ortak", Saglik.BELLEK_DOLU == 90 && Saglik.BASLANGIC_COK == 10); Say(yaz, "ölçek kaynağı açılır listeler için tanımlı", ((ScaleTransform)Application.Current.Resources["Olcek"]).ScaleX == Arayuz.Olcek.ScaleX);
                var l = NedenYavas.Bolum(); Say(yaz, "neden yavaş ölçüm zamanı tutuluyor", DateTime.Now - NedenYavas.Son < TimeSpan.FromSeconds(30));
            });
            yaz("SONUÇ 1.2: " + iyi + " tamam, " + kotu + " hata");
        }

        static void DiskGecmisiDene(Action<string> yaz)
        {
            Func<string, FizikselDisk> disk = seri => new FizikselDisk { Model = "Deneme SSD " + seri, Seri = seri, Tur = "SSD", Veriyolu = "SATA", SmartOkundu = true, Omur = 50, Saat = 1000 };
            Action<FizikselDisk, IEnumerable<string>> yazDosya = (d, l) => { Directory.CreateDirectory(DiskGecmisi.Klasor); File.WriteAllLines(DiskGecmisi.Dosya(d), new[] { "# deneme" }.Concat(l).ToArray(), new UTF8Encoding(false)); };
            Func<int, double, int, string> sat = (gunOnce, omur, ayrilan) => DateTime.Today.AddDays(-gunOnce).ToString("yyyy-MM-dd") + "\t" + (5000 - gunOnce * 8) + "\t" + omur.ToString(CultureInfo.InvariantCulture) + "\t" + (40e12 - gunOnce * 30e9).ToString("0", CultureInfo.InvariantCulture) + "\t38\t" + ayrilan + "\t0";
            var a = disk("A1"); var b = disk("B2"); var c = disk("C3");
            try
            {
                // A: 90 günde %80 → %70; yılda %40 aşınma, 1,7 yıl kaldı. Sektör sabit.
                yazDosya(a, Enumerable.Range(0, 91).Reverse().Select(g => sat(g, 80 - (90 - g) / 9.0, 2)));
                var l = DiskGecmisi.Icerik(a); var k = l.OfType<Kart>().FirstOrDefault(); string ks = k == null ? "" : string.Join("; ", k.S.Select(x => x.Ad + "=" + x.Deger).ToArray());
                Say(yaz, "disk geçmişi: aşınma hızı ve kalan süre", k != null && ks.Contains("Aşınma hızı") && ks.Contains("yaklaşık 1,7 yıl") && k.S.Any(x => x.Ad == "Bu hızla kalan süre" && x.D == Durum.Uyari), ks);
                Say(yaz, "disk geçmişi: ömür grafiği", l.OfType<Grafik>().Any(g => g.Deger.Count == 91)); Say(yaz, "1,7 yıl kalan disk için sağlık uyarısı yok", DiskGecmisi.Uyari(a).Count == 0);
                // B: 60 günde %30 → %15; bir yıl dolmadan biter. C: 40 günde bozuk sektör 0 → 8.
                yazDosya(b, Enumerable.Range(0, 61).Reverse().Select(g => sat(g, 30 - (60 - g) / 4.0, 0))); var u = DiskGecmisi.Uyari(b); Say(yaz, "bir yıldan az kalan SSD uyarılır", u.Count == 1 && u[0].Item1 == Durum.Uyari, u.Count > 0 ? u[0].Item2 : "");
                yazDosya(c, Enumerable.Range(0, 41).Reverse().Select(g => sat(g, 90, g > 10 ? 0 : 8))); u = DiskGecmisi.Uyari(c); Say(yaz, "bozuk sektör artışı sorun sayılır", u.Any(x => x.Item1 == Durum.Kotu && x.Item2.Contains("Bozuk sektör")), u.Count > 0 ? u[0].Item3 : "");
                Say(yaz, "dosya adında seri numarası yok", !Path.GetFileName(DiskGecmisi.Dosya(a)).Contains("A1") && Path.GetFileName(DiskGecmisi.Dosya(a)).Length == 16);
                var t = disk("D4"); yazDosya(t, new[] { sat(0, 50, 0) }); Say(yaz, "tek günlük kayıtta 'veri gerekiyor' denir", DiskGecmisi.Icerik(t).OfType<Kart>().Any(x => x.S.Any(s => s.Deger.Contains("birkaç hafta"))));
                var usb = disk("E5"); usb.Veriyolu = "USB"; Say(yaz, "USB disk kaydedilmez", DiskGecmisi.Icerik(usb).Count == 0);
            }
            finally { foreach (var d in new[] { a, b, c, disk("D4") }) try { File.Delete(DiskGecmisi.Dosya(d)); } catch { } }
        }
    }
}
