// Fiziksel diskler: kimlik, tür, sıcaklık, SMART / NVMe sağlık bilgisi. Bataryalar ve geçmişi.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;

namespace PCRontgeni
{
    class SmartOzellik { public int Id; public string Ad; public int Deger, EnKotu, Esik; public ulong Ham; public Durum D; public string Yorum; }

    class Birim { public string Harf, Etiket, Bicim; public double Boyut, Bos; public List<int> DiskNo = new List<int>(); public DriveType Tur; public string Sifreleme = ""; }

    class FizikselDisk
    {
        public int No; public string Model = "", Seri = "", Surum = "", Veriyolu = "", Tur = "", Saglik = "", Bolumleme = "";
        public double Boyut; public bool Cikarilir; public bool? Trim;
        public int? Sicaklik, Omur, UyariIsi; public double? Saat, Acilis, Yazilan, Okunan, AniKapanma, Devir;   // UyariIsi: diskin kendi bildirdiği uyarı sıcaklığı
        // Diskin kendi eşiği, yoksa türüne göre makul sınır
        public int IsiSiniri { get { return UyariIsi ?? (Veriyolu == "NVMe" || Tur.Contains("NVMe") ? 70 : Tur.Contains("SSD") ? 65 : 55); } }
        public List<SmartOzellik> Smart = new List<SmartOzellik>();
        public List<Birim> Birimler = new List<Birim>();
        public Durum D = Durum.Yok; public List<string> Uyarilar = new List<string>();
        public bool SmartOkundu;
    }

    static class Diskler
    {
        static readonly string[] VY = { "Bilinmiyor", "SCSI", "ATAPI", "ATA", "FireWire", "SSA", "Fiber", "USB", "RAID", "iSCSI", "SAS", "SATA", "SD kart", "MMC / eMMC", "Sanal", "Dosya", "Depolama Alanı", "NVMe", "SCM", "UFS" };

        static string Dizgi(byte[] b, int konum)
        {
            int k = BitConverter.ToInt32(b, konum); if (k <= 0 || k >= b.Length) return "";
            int s = k; while (s < b.Length && b[s] != 0) s++;
            return Y.Temiz(Encoding.ASCII.GetString(b, k, s - k));
        }
        static byte[] Sorgu(IntPtr h, int oz, int cikN, out int n)
        {
            var g = new byte[12]; BitConverter.GetBytes(oz).CopyTo(g, 0);
            return Win32.Io(h, 0x2D1400, g, cikN, out n);
        }

        public static List<Birim> Birimler()
        {
            var l = new List<Birim>();
            foreach (var s in DriveInfo.GetDrives())
            {
                var b = new Birim { Harf = s.Name.Substring(0, 2), Tur = s.DriveType };
                try { if (s.DriveType == DriveType.Network || s.DriveType == DriveType.NoRootDirectory) { l.Add(b); continue; } if (s.IsReady) { b.Etiket = s.VolumeLabel; b.Bicim = s.DriveFormat; b.Boyut = s.TotalSize; b.Bos = s.TotalFreeSpace; } } catch { }
                IntPtr h = Win32.AcAygit(@"\\.\" + b.Harf, 0);
                if (h != Win32.GECERSIZ)
                {
                    int n; var r = Win32.Io(h, 0x560000, null, 1024, out n);
                    if (r != null) { int say = BitConverter.ToInt32(r, 0); for (int i = 0; i < say && 8 + i * 24 + 4 <= r.Length; i++) b.DiskNo.Add(BitConverter.ToInt32(r, 8 + i * 24)); }
                    Win32.CloseHandle(h);
                }
                l.Add(b);
            }
            return l;
        }

        public static List<FizikselDisk> Oku()
        {
            var l = new List<FizikselDisk>();
            var birimler = Birimler();
            var pd = Y.Wmi(@"root\microsoft\windows\storage", "SELECT DeviceId,FriendlyName,MediaType,HealthStatus,SpindleSpeed,BusType FROM MSFT_PhysicalDisk");
            var bolum = Y.Wmi("SELECT DiskIndex,Type FROM Win32_DiskPartition");
            List<W> tahmin = null, veri = null, esik = null, surucu = null;
            for (int i = 0; i < 24; i++)
            {
                IntPtr h = Win32.AcAygit(@"\\.\PhysicalDrive" + i, 0);
                if (h == Win32.GECERSIZ) continue;
                var d = new FizikselDisk { No = i };
                try
                {
                    int n; var b = Sorgu(h, 0, 2048, out n); int vy = 0;
                    if (b != null)
                    {
                        string sat = Dizgi(b, 12), urun = Dizgi(b, 16);
                        d.Model = (sat + " " + urun).Trim(); d.Surum = Dizgi(b, 20); d.Seri = SeriDuzelt(Dizgi(b, 24));
                        d.Cikarilir = b[10] != 0; vy = BitConverter.ToInt32(b, 28); d.Veriyolu = vy >= 0 && vy < VY.Length ? VY[vy] : vy.ToString();
                    }
                    b = Win32.Io(h, 0x700A0, null, 256, out n); if (b != null) d.Boyut = BitConverter.ToInt64(b, 24);
                    b = Sorgu(h, 7, 64, out n); bool? arama = null; if (b != null && n >= 9) arama = b[8] != 0;
                    b = Sorgu(h, 8, 64, out n); if (b != null && n >= 9) d.Trim = b[8] != 0;
                    var p = pd.FirstOrDefault(x => x.S("DeviceId") == i.ToString());
                    double mt = p == null ? 0 : p.N("MediaType");
                    if (vy == 7 || vy == 12 || (vy == 13 && d.Cikarilir)) d.Tur = d.Cikarilir ? "Takılabilir bellek" : (arama == true ? "Harici HDD" : "Harici disk");
                    else if (vy == 14 || vy == 15) d.Tur = "Sanal disk";
                    else if (vy == 17) d.Tur = "NVMe SSD";
                    else if (mt == 4 || (mt != 3 && arama == false)) d.Tur = "SSD";
                    else if (mt == 3 || arama == true) d.Tur = "HDD";
                    if (p != null)
                    {
                        double s = p.N("HealthStatus"); d.Saglik = s == 0 ? "Sağlam" : s == 1 ? "Uyarı" : s == 2 ? "Arızalı" : "";
                        if (s == 1) { d.D = Durum.Uyari; d.Uyarilar.Add("Windows bu disk için uyarı veriyor."); }
                        if (s == 2) { d.D = Durum.Kotu; d.Uyarilar.Add("Windows bu diski arızalı sayıyor."); }
                        double dv = p.N("SpindleSpeed"); if (dv > 1000 && dv < 20000) d.Devir = dv;
                    }
                    var bl = bolum.Where(x => (int)x.N("DiskIndex") == i).ToList();
                    if (bl.Count > 0) d.Bolumleme = bl.Any(x => x.S("Type").StartsWith("GPT")) ? "GPT" : "MBR";
                    b = Sorgu(h, 52, 512, out n);
                    if (b != null && n >= 32 && BitConverter.ToInt16(b, 12) > 0) { int t = BitConverter.ToInt16(b, 26); if (t > 0 && t < 120) d.Sicaklik = t; int u = BitConverter.ToInt16(b, 10); if (u >= 45 && u < 100) d.UyariIsi = u; }
                    if (vy == 17) Nvme(h, d);
                    else if (vy == 3 || vy == 11 || vy == 8) AtaSmart(i, d);
                    if (!d.SmartOkundu && Y.Yonetici && (vy == 3 || vy == 11 || vy == 8))
                    {
                        if (veri == null)
                        {
                            veri = Y.Wmi(@"root\wmi", "SELECT * FROM MSStorageDriver_FailurePredictData"); esik = Y.Wmi(@"root\wmi", "SELECT * FROM MSStorageDriver_FailurePredictThresholds");
                            tahmin = Y.Wmi(@"root\wmi", "SELECT * FROM MSStorageDriver_FailurePredictStatus"); surucu = Y.Wmi("SELECT Index,PNPDeviceID FROM Win32_DiskDrive");
                        }
                        var sr = surucu.FirstOrDefault(x => (int)x.N("Index") == i);
                        if (sr != null)
                        {
                            string pnp = sr.S("PNPDeviceID"); Func<W, bool> ayni = x => x.S("InstanceName").StartsWith(pnp, StringComparison.OrdinalIgnoreCase);
                            var v = veri.FirstOrDefault(ayni); var e = esik.FirstOrDefault(ayni); var t = tahmin.FirstOrDefault(ayni);
                            if (v != null) SmartCoz(v.O("VendorSpecific") as byte[], e == null ? null : e.O("VendorSpecific") as byte[], d);
                            if (t != null && t.B("PredictFailure")) { d.D = Durum.Kotu; d.Uyarilar.Insert(0, "Disk kendi arızasını öngörüyor. Verilerinizi hemen yedekleyin."); }
                        }
                    }
                }
                catch (Exception ex) { Y.Gunluk("disk " + i, ex); }
                finally { Win32.CloseHandle(h); }
                if (d.Boyut <= 0 && d.Model == "") continue;
                if (d.D == Durum.Yok && d.Saglik == "Sağlam") d.D = Durum.Iyi;
                d.Birimler = birimler.Where(x => x.DiskNo.Contains(i)).ToList();
                l.Add(d);
            }
            return l;
        }

        static string SeriDuzelt(string s)
        {
            // Bazı sürücüler seri numarayı onaltılık metin olarak verir
            if (s.Length >= 20 && s.Length % 2 == 0 && s.All(c => Uri.IsHexDigit(c)))
            {
                var sb = new StringBuilder(); for (int i = 0; i < s.Length; i += 2) { char c = (char)Convert.ToByte(s.Substring(i, 2), 16); if (c < ' ' || c > '~') return s; sb.Append(c); }
                var a = sb.ToString(); var r = new StringBuilder(); for (int i = 0; i + 1 < a.Length; i += 2) { r.Append(a[i + 1]); r.Append(a[i]); }
                return r.ToString().Trim();
            }
            return s.TrimEnd('.');
        }

        static double U128(byte[] b, int k) { return BitConverter.ToUInt64(b, k) + BitConverter.ToUInt64(b, k + 8) * 18446744073709551616.0; }
        static void Nvme(IntPtr h, FizikselDisk d)
        {
            var g = new byte[8 + 40 + 512];
            BitConverter.GetBytes(50).CopyTo(g, 0); BitConverter.GetBytes(3).CopyTo(g, 8); BitConverter.GetBytes(2).CopyTo(g, 12); BitConverter.GetBytes(2).CopyTo(g, 16);
            BitConverter.GetBytes(40).CopyTo(g, 24); BitConverter.GetBytes(512).CopyTo(g, 28);
            int n; var c = Win32.Io(h, 0x2D1400, g, g.Length, out n); if (c == null || n < 48 + 200) return;
            int k = 8 + BitConverter.ToInt32(c, 24); if (k + 200 > c.Length) return; NvmeCoz(c, k, d);
        }
        // NVMe sağlık kaydı (SMART / Health Information, 512 bayt), k: kaydın başladığı yer
        public static void NvmeCoz(byte[] c, int k, FizikselDisk d)
        {
            int t = BitConverter.ToUInt16(c, k + 1) - 273; if (t > 0 && t < 120) d.Sicaklik = t;
            int yedek = c[k + 3], yedekEsik = c[k + 4], kul = c[k + 5], kritik = c[k];
            d.Omur = Math.Max(0, 100 - kul); d.Okunan = U128(c, k + 32) * 512000; d.Yazilan = U128(c, k + 48) * 512000;
            d.Acilis = U128(c, k + 112); d.Saat = U128(c, k + 128); d.AniKapanma = U128(c, k + 144); double hata = U128(c, k + 160);
            d.SmartOkundu = true;
            Action<string, double, Durum, string> ek = (ad, v, dr, y) => d.Smart.Add(new SmartOzellik { Ad = ad, Ham = (ulong)Math.Min(v, 1e19), D = dr, Yorum = y });
            // NVMe: yedek alan eşiğin ALTINA düşünce sorun sayılır (eşite değil). Kritik bayrağın 1. biti yalnız sıcaklık aşımıdır.
            bool yedekAz = yedek < yedekEsik, isiBayragi = (kritik & 2) != 0, digerBayrak = (kritik & ~2) != 0;
            ek("Yedek alan (%)", yedek, yedekAz ? Durum.Kotu : Durum.Iyi, "Eşik %" + yedekEsik);
            ek("Kullanılan ömür (%)", kul, kul >= 90 ? Durum.Kotu : kul >= 75 ? Durum.Uyari : Durum.Iyi, "%100 üreticinin öngördüğü ömrün sonu");
            ek("Ortam / veri bütünlüğü hatası", hata, hata > 0 ? Durum.Kotu : Durum.Iyi, "0 olmalı");
            ek("Ani kapanma", d.AniKapanma.Value, Durum.Yok, "Elektrik kesilerek kapanma sayısı");
            ek("Kritik uyarı bayrağı", kritik, digerBayrak ? Durum.Kotu : isiBayragi ? Durum.Uyari : Durum.Iyi, kritik == 0 ? "0 olmalı" : isiBayragi && !digerBayrak ? "Sıcaklık sınırı aşıldı" : "Disk sorun bildiriyor");
            if (digerBayrak || hata > 0 || yedekAz) { d.D = Durum.Kotu; d.Uyarilar.Add("NVMe sağlık kaydı sorun bildiriyor. Verilerinizi yedekleyin."); }
            else if (isiBayragi) { d.D = Durum.Uyari; d.Uyarilar.Add("Disk sıcaklık sınırını aştığını bildiriyor. Havalandırmayı kontrol edin; disk ısınınca yavaşlar."); }
            else if (kul >= 80) { d.D = Durum.Uyari; d.Uyarilar.Add("SSD ömrünün %" + kul + "'i kullanılmış."); }
            else if (d.D == Durum.Yok) d.D = Durum.Iyi;
        }

        static byte[] AtaOku(IntPtr h, int no, byte ozellik)
        {
            var g = new byte[33]; BitConverter.GetBytes(512).CopyTo(g, 0);
            g[4] = ozellik; g[5] = 1; g[6] = 1; g[7] = 0x4F; g[8] = 0xC2; g[9] = 0xA0; g[10] = 0xB0; g[12] = (byte)no;
            int n; var c = Win32.Io(h, 0x7C088, g, 16 + 512, out n); if (c == null || n < 16 + 300) return null;
            var r = new byte[512]; Array.Copy(c, 16, r, 0, 512); return r;
        }
        static void AtaSmart(int no, FizikselDisk d)
        {
            if (!Y.Yonetici) return;
            IntPtr h = Win32.AcAygit(@"\\.\PhysicalDrive" + no, 0xC0000000); if (h == Win32.GECERSIZ) return;
            try { var v = AtaOku(h, no, 0xD0); if (v != null) SmartCoz(v, AtaOku(h, no, 0xD1), d); }
            finally { Win32.CloseHandle(h); }
        }

        static readonly Dictionary<int, string> SmartAd = new Dictionary<int, string> {
            {1,"Okuma hata oranı"},{2,"Aktarım performansı"},{3,"Dönmeye başlama süresi"},{4,"Başlat/durdur sayısı"},{5,"Yeniden ayrılmış sektör"},{7,"Arama hata oranı"},{8,"Arama süresi"},{9,"Çalışma saati"},{10,"Dönmeyi yeniden deneme"},
            {11,"Kalibrasyon denemesi"},{12,"Açılış sayısı"},{160,"Düzeltilemeyen sektör (üretici)"},{161,"Yedek blok sayısı"},{163,"İlk kötü blok sayısı"},{164,"Toplam silme sayısı"},{165,"En yüksek silme sayısı"},{166,"En düşük silme sayısı"},{167,"Ortalama silme sayısı"},{168,"Üretici silme sınırı"},{169,"Kalan ömür (%)"},
            {170,"Kullanılabilir yedek alan"},{171,"Program hatası"},{172,"Silme hatası"},{173,"Aşınma düzeyi"},{174,"Ani güç kaybı"},{175,"Güç kaybı koruması"},{176,"Silme hatası (yonga)"},{177,"Aşınma dengeleme sayısı"},{178,"Kullanılan yedek blok"},{179,"Kullanılan yedek blok (toplam)"},{180,"Kullanılmamış yedek blok"},
            {181,"Program hatası (toplam)"},{182,"Silme hatası (toplam)"},{183,"SATA hız düşürme"},{184,"Uçtan uca hata"},{187,"Bildirilen düzeltilemeyen hata"},{188,"Komut zaman aşımı"},{189,"Yüksek uçuş yazma"},{190,"Hava akışı sıcaklığı"},{191,"Darbe algılama"},{192,"Ani kapanma / kafa park"},{193,"Kafa yükleme döngüsü"},
            {194,"Sıcaklık"},{195,"ECC ile düzeltilen"},{196,"Yeniden ayırma olayı"},{197,"Bekleyen şüpheli sektör"},{198,"Düzeltilemeyen sektör"},{199,"Kablo / arabirim CRC hatası"},{200,"Yazma hata oranı"},{201,"Yazılım okuma hatası"},{206,"Ortalama silme sayısı"},{210,"RAIN kurtarma"},{218,"CRC hatası"},{231,"SSD kalan ömür"},{232,"Dayanıklılık / yedek alan"},{233,"Ortam aşınma göstergesi"},
            {234,"Ortalama silme"},{235,"Güç kaybı kurtarma"},{240,"Kafa uçuş saati"},{241,"Toplam yazılan"},{242,"Toplam okunan"},{245,"Toplam yazılan (yonga)"},{246,"Toplam yazılan (LBA)"},{249,"Yongaya yazılan"},{250,"Okuma yeniden denemesi"},{254,"Serbest düşme koruması"}};

        // Aynı numarayı bu üretici başka anlamda kullanır
        static readonly Dictionary<int, string> KioxiaAd = new Dictionary<int, string> { {167,"Yazma koruması"},{168,"SATA bağlantı hatası"},{169,"Bozuk blok sayısı"},{173,"Silme sayısı"},{192,"Ani güç kaybı"} };
#if TEST
        public static byte[] SonHam;
#endif
        public static void SmartCoz(byte[] v, byte[] e, FizikselDisk d)
        {
            if (v == null || v.Length < 362) return;
            var esikler = new Dictionary<int, int>();
            if (e != null) for (int i = 0; i < 30; i++) { int k = 2 + i * 12; if (k + 1 < e.Length && e[k] != 0) esikler[e[k]] = e[k + 1]; }
            bool ssd = d.Tur.Contains("SSD"), kioxia = System.Text.RegularExpressions.Regex.IsMatch(d.Model ?? "", "KIOXIA|TOSHIBA", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant), intel = System.Text.RegularExpressions.Regex.IsMatch(d.Model ?? "", @"INTEL|SSDSC", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
            // Kalan ömür için hangi özelliğe güvenilir: 231 > 202 > 177 > 173. 233 yalnız Intel'de ömürdür, başkasında anlamı değişir; 169 başka bilgi yoksa kullanılır.
            int omurSira = 0;
#if TEST
            SonHam = v;
#endif
            for (int i = 0; i < 30; i++)
            {
                int k = 2 + i * 12; int id = v[k]; if (id == 0) continue;
                ulong ham = 0; for (int j = 5; j >= 0; j--) ham = (ham << 8) | v[k + 5 + j];
                var o = new SmartOzellik { Id = id, Deger = v[k + 3], EnKotu = v[k + 4], Ham = ham }; int es; if (esikler.TryGetValue(id, out es)) o.Esik = es;
                string ad; o.Ad = kioxia && ssd && KioxiaAd.TryGetValue(id, out ad) ? ad : SmartAd.TryGetValue(id, out ad) ? ad : "Üreticiye özel (" + id + ")"; o.D = Durum.Yok; o.Yorum = "";
                bool onEk = (v[k + 1] & 1) != 0;
                if (o.Esik > 0 && o.Deger > 0 && o.Deger <= o.Esik)
                {
                    o.D = onEk ? Durum.Kotu : Durum.Uyari; o.Yorum = "Üreticinin eşiğinin altında";
                    d.Uyarilar.Add(o.Ad + " üretici eşiğinin altına düşmüş.");
                }
                uint dusuk = (uint)(ham & 0xFFFFFFFF);
                switch (id)
                {
                    case 5: case 187: case 197: case 198:
                        if (dusuk > 0) { o.D = dusuk > 50 || id == 197 ? Durum.Kotu : Durum.Uyari; o.Yorum = "0 olmalı, artıyorsa yedek alın"; d.Uyarilar.Add(o.Ad + ": " + dusuk + " (0 olmalı)."); }
                        else { o.D = Durum.Iyi; o.Yorum = "0, iyi"; }
                        break;
                    case 199: if (dusuk > 0) { o.D = dusuk > 100 ? Durum.Uyari : Durum.Yok; o.Yorum = "Genelde kablo / bağlantı kaynaklı"; } else o.D = Durum.Iyi; break;
                    case 190: case 194: { int t = (int)(ham & 0xFF); if (t > 0 && t < 120) { if (!d.Sicaklik.HasValue || id == 194) d.Sicaklik = t; o.Yorum = t + " °C"; } break; }
                    case 9: { double s = dusuk; if (s > 200000) s = dusuk & 0xFFFF; d.Saat = s; o.Yorum = Y.Sure(TimeSpan.FromHours(s)) + " çalışmış"; break; }
                    case 12: d.Acilis = dusuk; break;
                    case 174: d.AniKapanma = dusuk; break;
                    case 192: if (!d.AniKapanma.HasValue) d.AniKapanma = dusuk; break;
                    case 169: case 231: case 233: case 177: case 173: case 202:
                        if (kioxia && (id == 169 || id == 173)) { if (id == 169) o.Yorum = dusuk == 0 ? "0, iyi" : ""; break; }
                        if ((id == 169 || id == 173 || id == 177) && ham == 0 && o.Deger == 100) break;      // boş değer, ömür bilgisi değil
                        if (ssd && o.Deger > 0 && o.Deger <= 100)
                        {
                            int sira = id == 233 ? (intel ? 6 : 1) : id == 231 ? 5 : id == 202 ? 4 : id == 177 ? 3 : id == 173 ? 2 : 1;
                            o.Yorum = "Kalan yaklaşık %" + o.Deger + (sira == 1 ? " (bu numaranın anlamı üreticiye göre değişebilir)" : ""); if (sira > omurSira) { d.Omur = o.Deger; omurSira = sira; }
                        }
                        break;
                    case 241: case 246: if (ham > 1000000000UL) { d.Yazilan = ham * 512.0; o.Yorum = "yaklaşık " + Y.Boyut(ham * 512.0); } else o.Yorum = "birimi üreticiye göre değişir"; break;
                    case 242: if (ham > 1000000000UL) { d.Okunan = ham * 512.0; o.Yorum = "yaklaşık " + Y.Boyut(ham * 512.0); } else o.Yorum = "birimi üreticiye göre değişir"; break;
                }
                d.Smart.Add(o);
            }
            if (d.Smart.Count == 0) return;
            d.SmartOkundu = true;
            var enKotu = d.Smart.Max(x => x.D);
            if (enKotu >= Durum.Uyari && enKotu > d.D) d.D = enKotu;
            if (d.Omur.HasValue && d.Omur < 15) { if (d.D < Durum.Uyari) d.D = Durum.Uyari; d.Uyarilar.Add("SSD'nin kalan ömrü yaklaşık %" + d.Omur + "."); }
            if (d.D == Durum.Yok) d.D = Durum.Iyi;
        }
    }

    // ---------------------------------------------------------------- batarya
    class BataryaKaydi { public DateTime T; public double Dolu, Tasarim; public int Dongu; public TimeSpan Pilde, Prizde; }
    class Batarya
    {
        public string Ad = "", Uretici = "", Seri = "", Kimya = ""; public double Tasarim, Dolu, Simdi; public int Dongu; public double Volt, Guc; public int? Sicaklik; public DateTime? Uretim; public bool Goreli;
       
        // Göreli birim bildiren bataryada oran anlamsızdır (çoğu hep 100/100 der)
        public double Saglik { get { return !Goreli && Tasarim > 0 && Dolu > 0 ? Math.Min(1.0, Dolu / Tasarim) : -1; } }
    }
    class BataryaBilgi
    {
        public List<Batarya> L = new List<Batarya>(); public List<BataryaKaydi> Gecmis = new List<BataryaKaydi>();
        public bool Prizde, Sarjda; public int Yuzde = -1, KalanSn = -1;
        public BataryaKaydi SonKayit { get { return Gecmis.LastOrDefault(); } }
    }

    static class Bataryalar
    {
        static string Kimya(string k)
        {
            switch (k.ToUpperInvariant()) { case "LION": case "LI-I": return "Lityum iyon"; case "LIP": case "LIPO": return "Lityum polimer"; case "NIMH": return "Nikel metal hidrür"; case "NICD": return "Nikel kadmiyum"; case "PBAC": return "Kurşun asit"; default: return k; }
        }
        static byte[] Bilgi(IntPtr h, uint etiket, int tur, int n, out int donen)
        {
            var g = new byte[12]; BitConverter.GetBytes(etiket).CopyTo(g, 0); BitConverter.GetBytes(tur).CopyTo(g, 4);
            return Win32.Io(h, 0x294044, g, n, out donen);
        }
        static string Metin(IntPtr h, uint e, int tur) { int n; var b = Bilgi(h, e, tur, 512, out n); return b == null || n < 2 ? "" : Y.Temiz(Encoding.Unicode.GetString(b, 0, n).Split('\0')[0]); }

        public static void Anlik(BataryaBilgi r)
        {
            Win32.SYSTEM_POWER_STATUS s; if (!Win32.GetSystemPowerStatus(out s)) return;
            r.Prizde = s.AC == 1; r.Sarjda = (s.Bayrak & 8) != 0 && s.Bayrak != 255; r.Yuzde = s.Yuzde <= 100 && (s.Bayrak & 128) == 0 ? s.Yuzde : -1; r.KalanSn = s.Kalan;
        }

        public static BataryaBilgi Oku()
        {
            var r = new BataryaBilgi(); Anlik(r);
            foreach (string yol in Aygitlar.ArayuzYollari(new Guid("72631e54-78A4-11d0-bcf7-00aa00b7b32a")))
            {
                IntPtr h = Win32.AcAygit(yol, 0xC0000000); if (h == Win32.GECERSIZ) continue;
                try
                {
                    int n; var t = Win32.Io(h, 0x294040, new byte[4], 4, out n); if (t == null) continue;
                    uint e = BitConverter.ToUInt32(t, 0); if (e == 0) continue;
                    var b = Bilgi(h, e, 0, 36, out n); if (b == null) continue;
                    uint yet = BitConverter.ToUInt32(b, 0); if ((yet & 0x80000000) == 0) continue;     // sistem bataryası değil (UPS, fare vb.)
                    var p = new Batarya { Kimya = Kimya(Encoding.ASCII.GetString(b, 8, 4).Trim('\0', ' ')), Tasarim = BitConverter.ToUInt32(b, 12), Dolu = BitConverter.ToUInt32(b, 16), Dongu = BitConverter.ToInt32(b, 32), Goreli = (yet & 0x40000000) != 0 };
                    p.Ad = Metin(h, e, 4); p.Uretici = Metin(h, e, 6); p.Seri = Metin(h, e, 8);
                    var m = Bilgi(h, e, 5, 4, out n); if (m != null && n >= 4) { try { p.Uretim = new DateTime(BitConverter.ToUInt16(m, 2), m[1], m[0]); } catch { } }
                    m = Bilgi(h, e, 2, 4, out n); if (m != null && n >= 4) { int c = (int)(BitConverter.ToUInt32(m, 0) / 10) - 273; if (c > -20 && c < 100) p.Sicaklik = c; }
                    var ws = new byte[20]; BitConverter.GetBytes(e).CopyTo(ws, 0);
                    var st = Win32.Io(h, 0x29404C, ws, 16, out n);
                    if (st != null)
                    {
                        uint kap = BitConverter.ToUInt32(st, 4), v = BitConverter.ToUInt32(st, 8); int hiz = BitConverter.ToInt32(st, 12);
                        if (kap != 0xFFFFFFFF) p.Simdi = kap; if (v != 0xFFFFFFFF) p.Volt = v / 1000.0; if (hiz != int.MinValue) p.Guc = hiz / 1000.0;
                    }
                    r.L.Add(p);
                }
                catch (Exception ex) { Y.Gunluk("batarya", ex); }
                finally { Win32.CloseHandle(h); }
            }
            // powercfg yalnız batarya varken (ya da dizüstünde batarya görünmüyorsa, eski kayıt için) çalıştırılır
            if (r.L.Count > 0 || Veri.Sis.D.Dizustu) try { r.Gecmis = Gecmis(); } catch (Exception ex) { Y.Gunluk("batarya geçmişi", ex); }
            // Bazı bataryalar döngü sayısını doğrudan bildirmez ama Windows'un raporunda vardır
            var sk = r.SonKayit; if (r.L.Count == 1 && r.L[0].Dongu <= 0 && sk != null && sk.Dongu > 0 && (DateTime.Now - sk.T).TotalDays < 15) r.L[0].Dongu = sk.Dongu;
            return r;
        }

        static TimeSpan Sure(string s) { try { return string.IsNullOrEmpty(s) ? TimeSpan.Zero : XmlConvert.ToTimeSpan(s); } catch { return TimeSpan.Zero; } }
        static List<BataryaKaydi> Gecmis()
        {
            var l = new List<BataryaKaydi>();
            string f = Path.Combine(Path.GetTempPath(), "pcr_bat_" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                Y.Komut(Y.System32("powercfg.exe"), "/batteryreport /xml /output \"" + f + "\"", 40000);
                if (!File.Exists(f)) return l;
                var x = new XmlDocument { XmlResolver = null }; x.Load(f);
                foreach (XmlNode k in x.GetElementsByTagName("HistoryEntry"))
                {
                    Func<string, string> o = a => { var n = k.Attributes[a]; return n == null ? "" : n.Value; };
                    double dolu, tas; int dg; DateTime t;
                    double.TryParse(o("FullChargeCapacity"), NumberStyles.Any, CultureInfo.InvariantCulture, out dolu); double.TryParse(o("DesignCapacity"), NumberStyles.Any, CultureInfo.InvariantCulture, out tas); int.TryParse(o("CycleCount"), out dg);
                    if (dolu <= 0 || tas <= 0 || !DateTime.TryParse(o("LocalEndDate"), CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) continue;
                    l.Add(new BataryaKaydi { T = t, Dolu = dolu, Tasarim = tas, Dongu = dg, Pilde = Sure(o("ActiveDcTime")), Prizde = Sure(o("ActiveAcTime")) });
                }
            }
            finally { try { File.Delete(f); } catch { } }
            return l.OrderBy(k => k.T).ToList();
        }
    }
}
