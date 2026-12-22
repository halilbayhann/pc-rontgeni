// Parçalar: işlemci, bellek, ekran kartı, monitör, anakart, ağ, aygıtlar
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace PCRontgeni
{
    class Tembel<T> where T : class
    {
        readonly Func<T> f; T v; readonly object k = new object();
        public Tembel(Func<T> f) { this.f = f; }
        public T D { get { lock (k) { if (v == null) v = f(); return v; } } }
        public T Hazir { get { return v; } }
        public void Sifirla() { lock (k) v = null; }
        public void Yenile() { var y = f(); lock (k) v = y; } // eskisi silinmeden, hazır olunca değişir
    }

    class Islemci { public string Ad = "", Uretici = "", Soket = "", Tanim = "", Kimlik = ""; public int Cekirdek, Is, Adet = 1; public double Mhz, L2, L3; public bool? Sanal; public int Mimari, Genislik; }   // Genislik: işlemcinin kendi bit genişliği (32 bit Windows'ta da 64 çıkar)
    class RamModul { public string Yuva = "", Tur = "", Uretici = "", Parca = "", Seri = "", Bicim = ""; public double Boyut, Hiz, AyarliHiz, Volt; public bool Lehimli; }
    class RamBilgi { public List<RamModul> L = new List<RamModul>(); public int Yuva; public double EnCok, Toplam; public bool Ecc; public bool Lehimli { get { return L.Count > 0 && L.All(x => x.Lehimli); } } }
    class Gpu { public string Ad = "", Surucu = "", Cip = "", Uretici = ""; public double Vram; public DateTime? Tarih; public int W, H, Hz; public bool Dahili; }
    class Ekran { public string Ad = "", Marka = "", Seri = "", Id = "", Baglanti = ""; public int Yil, Hafta, W, H; public double Inc; public bool Var; public DateTime? Ilk, SonTakma, SonCikarma; public bool Dahili; }
    class WifiBilgi { public string Ad = "", Bssid = "", Standart = "", Guvenlik = ""; public int Sinyal, Kanal; public double Alma, Verme; }
    class SistemBilgi { public string Uretici = "", Model = "", Seri = "", Tur = "", AnaUretici = "", AnaModel = "", AnaSurum = "", AnaSeri = "", BiosUretici = "", BiosSurum = "", Uuid = "", Sku = ""; public DateTime? BiosTarih; public bool Dizustu, Sanal; }

    static class Veri
    {
        public static readonly Tembel<List<Aygit>> Aygit = new Tembel<List<Aygit>>(Aygitlar.Oku);
        public static readonly Tembel<List<UsbAygit>> Usb = new Tembel<List<UsbAygit>>(() => Aygitlar.UsbGecmisi(Aygit.D));
        public static readonly Tembel<List<TakmaOlayi>> Takma = new Tembel<List<TakmaOlayi>>(Aygitlar.TakmaCikarma);
        public static readonly Tembel<List<FizikselDisk>> Disk = new Tembel<List<FizikselDisk>>(Diskler.Oku);
        public static readonly Tembel<BataryaBilgi> Bat = new Tembel<BataryaBilgi>(Bataryalar.Oku);
        public static readonly Tembel<Islemci> Cpu = new Tembel<Islemci>(Donanim.CpuOku);
        public static readonly Tembel<RamBilgi> Ram = new Tembel<RamBilgi>(Donanim.RamOku);
        public static readonly Tembel<List<Gpu>> Gpu = new Tembel<List<Gpu>>(Donanim.GpuOku);
        public static readonly Tembel<List<Ekran>> Ekran = new Tembel<List<Ekran>>(Donanim.EkranOku);
        public static readonly Tembel<SistemBilgi> Sis = new Tembel<SistemBilgi>(Donanim.SistemOku);
        public static readonly Tembel<GucBilgi> Guc = new Tembel<GucBilgi>(GucGecmisi.Oku);
        public static readonly Tembel<List<HataGrubu>> Hata = new Tembel<List<HataGrubu>>(Hatalar.Oku);
        public static void Sifirla()
        {
            Aygit.Sifirla(); Usb.Sifirla(); Takma.Sifirla(); Disk.Sifirla(); Bat.Sifirla(); Cpu.Sifirla(); Ram.Sifirla(); Gpu.Sifirla(); Ekran.Sifirla(); Sis.Sifirla(); Guc.Sifirla(); Hata.Sifirla();
        }
    }

    static class Donanim
    {
        // ------------------------------------------------------------ işlemci
        public static Islemci CpuOku()
        {
            var r = new Islemci();
            var w = Y.Wmi("SELECT * FROM Win32_Processor");
            if (w.Count > 0)
            {
                var a = w[0]; r.Adet = w.Count;
                r.Ad = Regex.Replace(a.S("Name"), @"\s+", " "); r.Uretici = a.S("Manufacturer").Replace("GenuineIntel", "Intel").Replace("AuthenticAMD", "AMD"); r.Soket = a.S("SocketDesignation"); r.Tanim = a.S("Description"); r.Kimlik = a.S("ProcessorId");
                r.Cekirdek = (int)w.Sum(x => x.N("NumberOfCores")); r.Is = (int)w.Sum(x => x.N("NumberOfLogicalProcessors")); r.Mhz = a.N("MaxClockSpeed"); r.L2 = a.N("L2CacheSize") * 1024; r.L3 = a.N("L3CacheSize") * 1024;
                r.Mimari = (int)a.N("Architecture"); r.Genislik = (int)a.N("DataWidth"); if (a.O("VirtualizationFirmwareEnabled") != null) r.Sanal = a.B("VirtualizationFirmwareEnabled");
            }
            if (r.Ad == "") r.Ad = Regex.Replace(Y.RegS(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString"), @"\s+", " ");
            if (r.Mhz <= 0) r.Mhz = Y.RegL(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0", "~MHz");
            if (r.Is == 0) r.Is = Environment.ProcessorCount;
            return r;
        }
        public static string CpuKisa(string ad) { return Regex.Replace(Regex.Replace(ad, @"\((R|TM|tm)\)|CPU|Processor|\d+-Core|with Radeon.*$|@.*$|^\d+th Gen ", ""), @"\s+", " ").Trim(); }

        public static List<KeyValuePair<string, double>> Isilar()
        {
            var l = new List<KeyValuePair<string, double>>();
            foreach (var w in Y.Wmi(@"root\cimv2", "SELECT Name,HighPrecisionTemperature,Temperature FROM Win32_PerfFormattedData_Counters_ThermalZoneInformation", 8))
            {
                double t = w.N("HighPrecisionTemperature") / 10.0 - 273.15; if (t < 1) t = w.N("Temperature") - 273.15;
                if (t > 12 && t < 125) l.Add(new KeyValuePair<string, double>(w.S("Name").Split('.').Last(), Math.Round(t)));
            }
            return l;
        }

        static int IntelNesil(string ad) { var m = Regex.Match(ad, @"i[3579]-(\d{4,5})"); if (!m.Success) return 0; string s = m.Groups[1].Value; return s.Length == 5 ? int.Parse(s.Substring(0, 2)) : (s[0] == '1' ? int.Parse(s.Substring(0, 2)) : s[0] - '0'); }

        public static List<object> CpuBolum()
        {
            var c = Veri.Cpu.D; var l = new List<object>();
            string[] mim = { "x86 (32 bit)", "MIPS", "Alpha", "PowerPC", "", "ARM", "Itanium", "", "", "x64 (64 bit)", "", "", "ARM64" };
            var k = new Kart("İşlemci", c.Uretici);
            k.Ekle("Model", c.Ad).Ekle("Çekirdek / iş parçacığı", c.Cekirdek > 0 ? c.Cekirdek + " / " + c.Is : c.Is.ToString()).Ekle("Temel hız", c.Mhz > 0 ? (c.Mhz / 1000).ToString("0.00", Y.TR) + " GHz" : "");
            if (c.Adet > 1) k.Ekle("İşlemci sayısı", c.Adet);
            int nesil = IntelNesil(c.Ad); if (nesil > 0) k.Ekle("Nesil", "Intel " + nesil + ". nesil");
            k.Ekle("L2 önbellek", c.L2 > 0 ? Y.Boyut(c.L2) : "").Ekle("L3 önbellek", c.L3 > 0 ? Y.Boyut(c.L3) : "").Ekle("Soket", c.Soket).Ekle("Mimari", c.Mimari == 0 && c.Genislik == 64 ? "x64 (64 bit); Windows 32 bit kurulu" : c.Mimari >= 0 && c.Mimari < mim.Length ? mim[c.Mimari] : "").Ekle("Aile / model", c.Tanim);
            if (c.Sanal.HasValue) { var hv = Y.Wmi("SELECT HypervisorPresent FROM Win32_ComputerSystem").FirstOrDefault(); k.Ekle("Sanallaştırma", c.Sanal.Value ? "BIOS'ta açık" : hv != null && hv.B("HypervisorPresent") ? "Açık, Windows kullanıyor (Hyper-V)" : "BIOS'ta kapalı"); }
            k.Ekle("İşlemci kimliği", c.Kimlik, Durum.Yok, true);
            l.Add(k);
            var isi = Isilar();
            var t = new Kart("Isı bölgeleri", "Anakartın bildirdiği bölgeler; çekirdek sıcaklığı değildir");
            foreach (var i in isi) t.Ekle(i.Key, i.Value.ToString("0") + " °C", i.Value >= 90 ? Durum.Kotu : i.Value >= 75 ? Durum.Uyari : Durum.Yok);
            if (t.S.Count > 0) l.Add(t); else l.Add(new Not { Metin = "Bu bilgisayarın anakartı Windows'a sıcaklık bildirmiyor." });
            return l;
        }

        // ------------------------------------------------------------ bellek
        static string RamTur(int t, string yedek)
        {
            switch (t) { case 20: return "DDR"; case 21: case 22: return "DDR2"; case 24: return "DDR3"; case 26: return "DDR4"; case 27: return "LPDDR"; case 28: return "LPDDR2"; case 29: return "LPDDR3"; case 30: return "LPDDR4"; case 34: return "DDR5"; case 35: return "LPDDR5"; default: return yedek; }
        }
        static string RamUretici(string u, string parca)
        {
            string s = u.ToUpperInvariant().Replace("0X", "").Trim();
            string[,] t = { { "80CE", "Samsung" }, { "CE00", "Samsung" }, { "CE80", "Samsung" }, { "80AD", "SK Hynix" }, { "AD00", "SK Hynix" }, { "AD80", "SK Hynix" }, { "802C", "Micron" }, { "2C00", "Micron" }, { "2C80", "Micron" }, { "0198", "Kingston" }, { "9801", "Kingston" }, { "859B", "Crucial" }, { "9B85", "Crucial" }, { "04CD", "G.Skill" }, { "029E", "Corsair" }, { "9E02", "Corsair" }, { "830B", "Nanya" }, { "0B83", "Nanya" }, { "04CB", "ADATA" }, { "CB04", "ADATA" }, { "8551", "Qimonda" }, { "0443", "Ramaxel" }, { "4304", "Ramaxel" }, { "014F", "Transcend" }, { "04EF", "Team Group" }, { "059B", "Crucial" } };
            for (int i = 0; i < t.GetLength(0); i++) if (s.StartsWith(t[i, 0])) return t[i, 1];
            if (s == "" || s == "UNKNOWN" || s == "UNDEFINED" || s.Trim('0') == "") return parca.StartsWith("M4", StringComparison.OrdinalIgnoreCase) ? "Samsung" : parca.StartsWith("HMA", StringComparison.OrdinalIgnoreCase) || parca.StartsWith("HMT", StringComparison.OrdinalIgnoreCase) ? "SK Hynix" : "";
            return u.Trim();
        }
        public static RamBilgi RamOku()
        {
            var r = new RamBilgi();
            foreach (var w in Y.Wmi("SELECT * FROM Win32_PhysicalMemory"))
            {
                string[] bic = { "", "", "", "", "", "", "", "SIMM", "DIMM", "", "", "", "SODIMM" }; int f = (int)w.N("FormFactor");
                var m = new RamModul { Boyut = w.N("Capacity"), Yuva = (w.S("DeviceLocator") + (w.S("BankLabel") != "" && w.S("BankLabel") != w.S("DeviceLocator") ? " / " + w.S("BankLabel") : "")).Trim(), Parca = w.S("PartNumber"), Seri = w.S("SerialNumber"), Hiz = w.N("Speed"), AyarliHiz = w.N("ConfiguredClockSpeed"), Volt = w.N("ConfiguredVoltage") / 1000.0 };
                m.Tur = RamTur((int)w.N("SMBIOSMemoryType"), RamTur((int)w.N("MemoryType"), "")); m.Bicim = f < bic.Length ? bic[f] : ""; m.Uretici = RamUretici(w.S("Manufacturer"), m.Parca);
                // LPDDR her zaman lehimlidir; bazı üreticiler yuva adına da yazar
                m.Lehimli = m.Tur.StartsWith("LPDDR") || Regex.IsMatch(m.Yuva, @"on\s?board|soldered|lehim", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); if (m.Bicim == "" && m.Lehimli) m.Bicim = "Anakarta lehimli";
                if (w.N("TotalWidth") > w.N("DataWidth") && w.N("DataWidth") > 0) r.Ecc = true;
                r.L.Add(m);
            }
            foreach (var w in Y.Wmi("SELECT * FROM Win32_PhysicalMemoryArray"))
            {
                if (w.N("Use") != 3 && w.N("Use") != 0) continue;
                r.Yuva += (int)w.N("MemoryDevices"); double e = w.N("MaxCapacityEx"); if (e <= 0) e = w.N("MaxCapacity"); r.EnCok += e * 1024;
            }
            if (r.Yuva < r.L.Count || r.Lehimli) r.Yuva = r.L.Count;     // lehimli bellekte "boş yuva" yoktur, anakart ne derse desin
            r.Toplam = r.L.Sum(x => x.Boyut);
            if (r.Toplam <= 0) { var m = new Win32.MEMORYSTATUSEX(); if (Win32.GlobalMemoryStatusEx(m)) r.Toplam = m.TopFiz; }
            return r;
        }
        public static List<object> RamBolum()
        {
            var r = Veri.Ram.D; var l = new List<object>(); var m = new Win32.MEMORYSTATUSEX(); Win32.GlobalMemoryStatusEx(m);
            var k = new Kart("Bellek özeti"); double kul = m.TopFiz - m.BosFiz;
            k.Olcu(m.TopFiz > 0 ? kul / m.TopFiz : 0, Y.Boyut(kul) + " kullanılıyor, " + Y.Boyut(m.BosFiz) + " boş", m.Yuk >= 90 ? Durum.Kotu : m.Yuk >= 80 ? Durum.Uyari : Durum.Bilgi);
            k.Ekle("Takılı toplam", Y.Boyut(r.Toplam)).Ekle("Windows'un kullandığı", Y.Boyut(m.TopFiz));
            k.Ekle("Yuva", r.Lehimli ? "Bellek anakarta lehimli; eklenemez, değiştirilemez" : r.Yuva > 0 ? r.L.Count + " dolu, " + Math.Max(0, r.Yuva - r.L.Count) + " boş (toplam " + r.Yuva + ")" : "");
            if (r.EnCok > 0) k.Ekle("Anakartın bildirdiği üst sınır", Y.Boyut(r.EnCok));
            k.Ekle("Çalışma düzeni", r.L.Count >= 2 ? "Birden çok modül (çift kanal olabilir)" : r.L.Count == 1 ? "Tek modül (tek kanal)" : "").Ekle("Hata düzeltme (ECC)", r.L.Count > 0 ? (r.Ecc ? "Var" : "Yok") : "");
            double sayfaTop = (double)m.TopSayfa - m.TopFiz; if (sayfaTop > 0) k.Ekle("Disk belleği (pagefile)", Y.Boyut(sayfaTop));
            l.Add(k);
            int i = 1;
            foreach (var x in r.L)
            {
                var a = new Kart("Modül " + i++, x.Yuva);
                a.Ekle("Kapasite", Y.Boyut(x.Boyut)).Ekle("Tür", (x.Tur + " " + x.Bicim).Trim()).Ekle("Hız", x.Hiz > 0 ? x.Hiz.ToString("0") + " MT/s" : "");
                if (x.AyarliHiz > 0) a.Ekle("Çalıştığı hız", x.AyarliHiz.ToString("0") + " MT/s", x.Hiz > 0 && x.AyarliHiz < x.Hiz ? Durum.Bilgi : Durum.Yok);
                a.Ekle("Üretici", x.Uretici).Ekle("Parça numarası", x.Parca).Ekle("Gerilim", x.Volt > 0 ? x.Volt.ToString("0.00", Y.TR) + " V" : "").Ekle("Seri numarası", x.Seri, Durum.Yok, true);
                l.Add(a);
            }
            for (int b = r.L.Count; b < r.Yuva && b < 8; b++) l.Add(new Kart("Boş yuva", "Buraya modül eklenebilir") { });
            if (r.Yuva > r.L.Count && r.L.Count > 0 && !r.L.Any(x => x.Lehimli))
            {
                var x = r.L[0];
                l.Add(new Not { Metin = "Bellek eklemek isterseniz aynı türden alın: " + (x.Tur + " " + x.Bicim).Trim() + ", " + x.Hiz.ToString("0") + " MT/s" + (x.Volt > 0 ? ", " + x.Volt.ToString("0.0#", Y.TR) + " V" : "") + ". Boş görünen yuva bazı dizüstülerde anakartta lehimli olmayabilir; kapağı açmadan önce model sayfasından doğrulayın." });
            }
            return l;
        }

        // ------------------------------------------------------------ ekran kartı
        public static List<Gpu> GpuOku()
        {
            var l = new List<Gpu>(); const string yol = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
            var vram = new Dictionary<string, double>();
            foreach (string a in Y.RegAlt(yol).Where(x => x.Length == 4))
            {
                string ad = Y.RegS(yol + "\\" + a, "DriverDesc"); double v = Y.RegL(yol + "\\" + a, "HardwareInformation.qwMemorySize");
                if (v <= 0) { object o = Y.Reg(yol + "\\" + a, "HardwareInformation.MemorySize"); var b = o as byte[]; if (b != null && b.Length >= 4) v = BitConverter.ToUInt32(b, 0); else if (o is int) v = (uint)(int)o; }
                if (ad != "" && v > 0) vram[ad] = v;
            }
            foreach (var w in Y.Wmi("SELECT * FROM Win32_VideoController"))
            {
                var g = new Gpu { Ad = w.S("Name"), Surucu = w.S("DriverVersion"), Tarih = w.T("DriverDate"), Cip = w.S("VideoProcessor"), Uretici = w.S("AdapterCompatibility"), W = (int)w.N("CurrentHorizontalResolution"), H = (int)w.N("CurrentVerticalResolution"), Hz = (int)w.N("CurrentRefreshRate") };
                double v; g.Vram = vram.TryGetValue(g.Ad, out v) ? v : w.N("AdapterRAM");
                // Radeon 680M / 780M / 890M / 8060S gibi işlemci içi birimler "RX" taşımaz; harici mobil kartlar "RX 6650M" biçimindedir
                g.Dahili = Regex.IsMatch(g.Ad, @"Intel.*(HD|UHD|Iris|Graphics)|Radeon\(TM\) (Graphics|Vega)|Radeon Graphics|Radeon(\(TM\))?\s+\d{3,4}[MS]\b|Adreno", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) && !Regex.IsMatch(g.Ad, @"Arc.*[AB]\d{3}");
                l.Add(g);
            }
            return l;
        }

        // ------------------------------------------------------------ monitör (EDID)
        static readonly Dictionary<string, string> PNP = "SAM:Samsung|GSM:LG|LGD:LG Display|DEL:Dell|AUO:AU Optronics|BOE:BOE|CMN:Innolux|CMO:Chi Mei|SDC:Samsung Display|SEC:Samsung|PHL:Philips|ACR:Acer|HWP:HP|HPN:HP|BNQ:BenQ|AOC:AOC|SNY:Sony|VES:Vestel|LEN:Lenovo|ACI:ASUS|AUS:ASUS|APP:Apple|IVM:iiyama|VSC:ViewSonic|MEI:Panasonic|TSB:Toshiba|SHP:Sharp|MSI:MSI|GBT:Gigabyte|XMI:Xiaomi|HSD:HannStar|IVO:InfoVision|CSO:CSOT|NCP:Panda|EPI:Envision|MEL:Mitsubishi|NEC:NEC|FUS:Fujitsu|GRU:Grundig|BEK:Beko|ARC:Arçelik|EPS:Epson|OPT:Optoma|HEC:Hisense|TCL:TCL|HRE:Haier|SAN:Sanyo|PKB:Packard Bell|GWY:Gateway|MED:Medion|HIT:Hitachi|BBY:Insignia|LTN:Lite-On|SUN:Sunny|AXN:Axen".Split('|').ToDictionary(x => x.Split(':')[0], x => x.Split(':')[1]);
        public static void EdidCoz(byte[] e, Ekran r)
        {
            if (e == null || e.Length < 128) return;
            int k = (e[8] << 8) | e[9]; string kod = new string(new[] { (char)(64 + ((k >> 10) & 31)), (char)(64 + ((k >> 5) & 31)), (char)(64 + (k & 31)) });
            string m; r.Marka = PNP.TryGetValue(kod, out m) ? m : kod; r.Hafta = e[16]; r.Yil = 1990 + e[17];
            uint sn = BitConverter.ToUInt32(e, 12); if (sn != 0 && sn != 0x01010101) r.Seri = sn.ToString();
            double en = e[21], boy = e[22];
            for (int i = 54; i <= 108; i += 18)
            {
                if (e[i] == 0 && e[i + 1] == 0)
                {
                    string s = Y.Temiz(Encoding.ASCII.GetString(e, i + 5, 13).Split('\n')[0]);
                    if (e[i + 3] == 0xFC) r.Ad = s; else if (e[i + 3] == 0xFF && s != "") r.Seri = s; else if (e[i + 3] == 0xFE && r.Ad == "" && s.Length > 3) r.Ad = s;
                }
                else if (r.W == 0)
                {
                    r.W = e[i + 2] | ((e[i + 4] & 0xF0) << 4); r.H = e[i + 5] | ((e[i + 7] & 0xF0) << 4);
                    double mw = e[i + 12] | ((e[i + 14] & 0xF0) << 4), mh = e[i + 13] | ((e[i + 14] & 0x0F) << 8); if (mw > 50 && mh > 30) { en = mw / 10; boy = mh / 10; }
                }
            }
            if (en > 0 && boy > 0) r.Inc = Math.Round(Math.Sqrt(en * en + boy * boy) / 2.54, 1);
        }
        public static List<Ekran> EkranOku()
        {
            var l = new List<Ekran>(); var bag = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            foreach (var w in Y.Wmi(@"root\wmi", "SELECT InstanceName,VideoOutputTechnology FROM WmiMonitorConnectionParams", 8)) bag[Regex.Replace(w.S("InstanceName"), @"_\d+$", "")] = w.N("VideoOutputTechnology");
            foreach (var a in Veri.Aygit.D.Where(x => x.Id.StartsWith("DISPLAY\\", StringComparison.OrdinalIgnoreCase)))
            {
                var e = new Ekran { Id = a.Id, Var = a.Var, Ilk = a.IlkKurulum, SonTakma = a.SonTakma, SonCikarma = a.SonCikarma };
                EdidCoz(Y.Reg(@"SYSTEM\CurrentControlSet\Enum\" + a.Id + @"\Device Parameters", "EDID") as byte[], e);
                if (e.Marka == "" && a.Id.IndexOf("Default_Monitor", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                double v; if (bag.TryGetValue(a.Id, out v))
                {
                    uint u = (uint)v; e.Dahili = u == 0x80000000 || u == 11 || u == 13 || u == 6;
                    e.Baglanti = e.Dahili ? "Dahili panel" : u == 0 ? "VGA" : u == 4 ? "DVI" : u == 5 ? "HDMI" : u == 10 ? "DisplayPort" : u == 15 ? "Miracast (kablosuz)" : u == 1 ? "S-Video" : "";
                }
                if (e.Ad == "") e.Ad = e.Marka != "" && a.Id.Split((char)92).Length > 1 ? a.Id.Split((char)92)[1] : a.GorunenAd; l.Add(e);
            }
            return l.OrderByDescending(x => x.Var).ThenByDescending(x => x.SonTakma ?? x.Ilk ?? DateTime.MinValue).ToList();
        }
        public static List<object> EkranBolum()
        {
            var l = new List<object>();
            foreach (var g in Veri.Gpu.D)
            {
                var k = new Kart(g.Ad, g.Dahili ? "İşlemciyle tümleşik" : "Ekran kartı");
                k.Ekle("Ayrılmış bellek (VRAM)", g.Vram > 0 ? Y.Boyut(g.Vram) : "").Ekle("Üretici", g.Uretici).Ekle("Yonga", g.Cip).Ekle("Sürücü sürümü", g.Surucu);
                if (g.Tarih.HasValue) k.Ekle("Sürücü tarihi", g.Tarih.Value.ToString("dd.MM.yyyy") + " (" + Y.Once(g.Tarih.Value) + ")");
                if (g.W > 0) k.Ekle("Kullandığı çözünürlük", g.W + " × " + g.H + (g.Hz > 0 ? ", " + g.Hz + " Hz" : ""));
                if (g.Dahili) k.Ekle("Not", "Asıl belleği sistem RAM'inden paylaşır");
                l.Add(k);
            }
            foreach (var e in Veri.Ekran.D.Where(x => x.Var))
            {
                var k = new Kart(((e.Marka + " " + e.Ad).Trim()), e.Baglanti != "" ? e.Baglanti : "Monitör");
                k.Ekle("Boyut", e.Inc > 0 ? e.Inc.ToString("0.#", Y.TR) + " inç" : "").Ekle("Doğal çözünürlük", e.W > 0 ? e.W + " × " + e.H : "");
                if (e.W > 0 && e.Inc > 0) k.Ekle("Piksel yoğunluğu", (Math.Sqrt((double)e.W * e.W + (double)e.H * e.H) / e.Inc).ToString("0") + " ppi");
                k.Ekle("Üretim", e.Yil > 1995 ? e.Yil + (e.Hafta > 0 && e.Hafta < 54 ? ", " + e.Hafta + ". hafta" : "") : "").Ekle("Seri numarası", e.Seri, Durum.Yok, true);
                l.Add(k);
            }
            var md = new Kart("Ekran düzeni"); var d = new Win32.DISPLAY_DEVICE(); d.cb = Marshal.SizeOf(typeof(Win32.DISPLAY_DEVICE));
            for (uint i = 0; Win32.EnumDisplayDevices(null, i, ref d, 0); i++)
            {
                var m = new Win32.DEVMODE(); m.dmSize = (short)Marshal.SizeOf(typeof(Win32.DEVMODE));
                if ((d.StateFlags & 1) != 0 && Win32.EnumDisplaySettings(d.DeviceName, -1, ref m))
                {
                    int enHz = m.dmDisplayFrequency; var y = new Win32.DEVMODE(); y.dmSize = m.dmSize;
                    for (int j = 0; Win32.EnumDisplaySettings(d.DeviceName, j, ref y); j++) if (y.dmPelsWidth == m.dmPelsWidth && y.dmPelsHeight == m.dmPelsHeight && y.dmDisplayFrequency > enHz) enHz = y.dmDisplayFrequency;
                    md.Ekle(d.DeviceName.Replace(@"\\.\", "") + ((d.StateFlags & 4) != 0 ? " (ana)" : ""), m.dmPelsWidth + " × " + m.dmPelsHeight + ", " + m.dmDisplayFrequency + " Hz" + (enHz > m.dmDisplayFrequency ? " (en çok " + enHz + " Hz)" : "") + ", " + m.dmBitsPerPel + " bit");
                }
                d.cb = Marshal.SizeOf(typeof(Win32.DISPLAY_DEVICE));
            }
            if (md.S.Count > 0) l.Add(md);
            var t = new Tablo("Bugüne kadar bağlanan ekranlar", "Ekran", "Boyut", "Çözünürlük", "Üretim", "İlk bağlantı", "Son bağlantı", "Durum") { Aciklama = "Monitör, televizyon ve projektörler. Windows'un kayıtlı ekran listesinden." }.Genislik(3, 1, 1.4, 1, 1.6, 1.6, 1.2);
            foreach (var e in Veri.Ekran.D) t.Ekle((e.Marka + " " + e.Ad).Trim(), e.Inc > 0 ? new Hucre { M = e.Inc.ToString("0.#", Y.TR) + " inç", S = e.Inc } : null, e.W > 0 ? e.W + " × " + e.H : "", e.Yil > 1995 ? e.Yil.ToString() : "", Hucre.Tarih(e.Ilk), Hucre.Tarih(e.SonTakma), e.Var ? Hucre.Dr("Bağlı", Durum.Iyi) : new Hucre { M = "Bağlı değil" });
            if (t.Satirlar.Count > 0) l.Add(t);
            return l;
        }

        // ------------------------------------------------------------ diskler
        public static List<object> DiskBolum()
        {
            var l = new List<object>(); var dl = Veri.Disk.D;
            if (!Y.Yonetici && dl.Any(x => !x.SmartOkundu && (x.Veriyolu == "SATA" || x.Veriyolu == "RAID" || x.Veriyolu == "ATA")))
                l.Add(new Not { Metin = "Çalışma saati, kalan ömür ve ayrıntılı sağlık (SMART) değerleri için yönetici izni gerekiyor.", Dugme = "Yönetici olarak aç", Eylem = "yonetici" });
            foreach (var d in dl)
            {
                var k = new Kart(d.Model != "" ? d.Model : "Disk " + d.No, "Disk " + d.No + ", " + d.Tur);
                if (d.Omur.HasValue) k.Olcu(d.Omur.Value / 100.0, "Kalan ömür yaklaşık %" + d.Omur, d.Omur < 15 ? Durum.Kotu : d.Omur < 35 ? Durum.Uyari : Durum.Iyi);
                k.Ekle("Boyut", d.Boyut > 0 ? Y.SatisBoyut(d.Boyut) + " (Windows'ta " + Y.Boyut(d.Boyut) + ")" : "").Ekle("Sağlık", d.D == Durum.Kotu ? "Sorunlu" : d.D == Durum.Uyari ? "Dikkat" : d.Saglik != "" ? d.Saglik : d.D == Durum.Iyi ? "Sağlam" : "", d.D == Durum.Yok && d.Saglik == "Sağlam" ? Durum.Iyi : d.D);
                k.Ekle("Sıcaklık", d.Sicaklik.HasValue ? d.Sicaklik + " °C" + (d.UyariIsi.HasValue ? " (diskin kendi uyarı sınırı " + d.UyariIsi + " °C)" : "") : "", d.Sicaklik >= d.IsiSiniri ? Durum.Uyari : Durum.Yok).Ekle("Bağlantı", d.Veriyolu).Ekle("Dönüş hızı", d.Devir.HasValue ? d.Devir.Value.ToString("N0", Y.TR) + " devir/dk" : "");
                if (d.SmartOkundu && !d.Omur.HasValue && d.Tur.Contains("SSD")) k.Ekle("Kalan ömür", "Bu disk bildirmiyor");
                if (d.Saat.HasValue) k.Ekle("Toplam çalışma", d.Saat.Value.ToString("N0", Y.TR) + " saat (" + Y.Sure(TimeSpan.FromHours(d.Saat.Value)) + ")");
                if (d.Acilis.HasValue) k.Ekle("Açılış sayısı", d.Acilis.Value.ToString("N0", Y.TR));
                if (d.AniKapanma.HasValue) k.Ekle("Ani güç kaybı", d.AniKapanma.Value.ToString("N0", Y.TR));
                if (d.Yazilan.HasValue) k.Ekle("Toplam yazılan", Y.SatisBoyut(d.Yazilan.Value)); if (d.Okunan.HasValue) k.Ekle("Toplam okunan", Y.SatisBoyut(d.Okunan.Value));
                k.Ekle("Bölümleme", d.Bolumleme); if (d.Trim.HasValue && d.Tur.Contains("SSD")) k.Ekle("TRIM desteği", d.Trim.Value);
                k.Ekle("Sürücüler", string.Join(", ", d.Birimler.Select(x => x.Harf).ToArray())).Ekle("Bellenim", d.Surum).Ekle("Seri numarası", d.Seri, Durum.Yok, true);
                foreach (var u in d.Uyarilar) k.Ekle("Uyarı", u, d.D == Durum.Kotu ? Durum.Kotu : Durum.Uyari);
                l.Add(k); l.AddRange(DiskGecmisi.Icerik(d));
            }
            foreach (var b in Diskler.Birimler().Where(x => x.Boyut > 0))
            {
                double dolu = b.Boyut - b.Bos, o = dolu / b.Boyut;
                var k = new Kart(b.Harf + (string.IsNullOrEmpty(b.Etiket) ? "" : "  " + b.Etiket), b.Tur == DriveType.Removable ? "Takılabilir sürücü" : b.Tur == DriveType.CDRom ? "CD/DVD" : "Sürücü");
                k.Olcu(o, "%" + (o * 100).ToString("0") + " dolu, " + Y.Boyut(b.Bos) + " boş", b.Tur == DriveType.CDRom ? Durum.Bilgi : o > 0.95 ? Durum.Kotu : o > 0.88 ? Durum.Uyari : Durum.Bilgi);
                k.Ekle("Toplam", Y.Boyut(b.Boyut)).Ekle("Dosya sistemi", b.Bicim).Ekle("BitLocker", BitLocker(b.Harf)); l.Add(k);
            }
            foreach (var d in dl.Where(x => x.Smart.Count > 0))
            {
                bool nv = d.Veriyolu == "NVMe"; var t = nv ? new Tablo("Sağlık kaydı: " + d.Model, "Özellik", "Değer", "Açıklama", "Durum").Genislik(3, 1.5, 3, 1) : new Tablo("SMART değerleri: " + d.Model, "No", "Özellik", "Değer", "En kötü", "Eşik", "Ham değer", "Açıklama", "Durum").Genislik(0.6, 2.8, 0.8, 0.9, 0.7, 1.5, 2.6, 1);
                foreach (var s in d.Smart)
                {
                    var dr = Hucre.Dr(s.D == Durum.Kotu ? "Sorun" : s.D == Durum.Uyari ? "Dikkat" : s.D == Durum.Iyi ? "İyi" : "", s.D);
                    if (nv) t.Ekle(s.Ad, Hucre.Sayi(s.Ham), s.Yorum, dr); else t.Ekle(s.Id, s.Ad, s.Deger, s.EnKotu, s.Esik, Hucre.Sayi(s.Ham), s.Yorum, dr);
                }
                l.Add(t);
            }
            return l;
        }
        static string BitLocker(string harf)
        {
            try
            {
                var t = Type.GetTypeFromProgID("Shell.Application"); if (t == null) return ""; dynamic sh = Activator.CreateInstance(t);
                object o = sh.NameSpace(harf + "\\").Self.ExtendedProperty("System.Volume.BitLockerProtection"); if (o == null) return "";
                switch (Convert.ToInt32(o)) { case 1: return "Açık"; case 2: return "Kapalı"; case 3: return "Şifreleniyor"; case 4: return "Şifre çözülüyor"; case 5: return "Askıda"; case 6: return "Kilitli"; default: return ""; }
            }
            catch { return ""; }
        }

        // ------------------------------------------------------------ batarya
        public static List<object> BataryaBolum()
        {
            var l = new List<object>(); var b = Veri.Bat.D; Bataryalar.Anlik(b);
            if (b.L.Count == 0)
            {
                var son = b.SonKayit;
                string m = Veri.Sis.D.Dizustu ? "Windows şu an takılı bir batarya görmüyor. Batarya çıkarılmış, bitmiş ya da bağlantısı kopmuş olabilir." : "Bu bilgisayarda batarya yok.";
                if (son != null) m += " Windows'un kayıtlarına göre batarya en son " + son.T.ToString("dd.MM.yyyy") + " haftasında görülmüş; o gün sağlığı %" + (100 * son.Dolu / son.Tasarim).ToString("0") + "'ti.";
                l.Add(new Not { Metin = m, D = son != null && Veri.Sis.D.Dizustu ? Durum.Uyari : Durum.Bilgi });
            }
            int i = 1;
            foreach (var p in b.L)
            {
                var k = new Kart(b.L.Count > 1 ? "Batarya " + i++ : "Batarya", (p.Uretici + " " + p.Ad).Trim()); double s = p.Saglik; string br = p.Goreli ? "" : " mWh";
                if (p.Goreli) k.Ekle("Sağlık", "Hesaplanamıyor: bu batarya kapasiteyi mWh değil göreli birimle bildiriyor");
                if (s >= 0) k.Olcu(s, "Sağlık %" + (s * 100).ToString("0") + " (aşınma %" + ((1 - s) * 100).ToString("0") + ")", s < 0.5 ? Durum.Kotu : s < 0.7 ? Durum.Uyari : Durum.Iyi);
                if (b.Yuzde >= 0) k.Ekle("Doluluk", "%" + b.Yuzde);
                k.Ekle("Durum", b.Sarjda ? "Şarj oluyor" : b.Prizde ? "Prizde, şarj olmuyor" : "Pilden çalışıyor");
                if (!b.Prizde && b.KalanSn > 0) k.Ekle("Tahminî kalan süre", TimeSpan.FromSeconds(b.KalanSn));
                k.Ekle("Fabrika kapasitesi", p.Tasarim > 0 ? p.Tasarim.ToString("N0", Y.TR) + br : "").Ekle("Şimdiki tam kapasite", p.Dolu > 0 ? p.Dolu.ToString("N0", Y.TR) + br : "").Ekle("Şarj döngüsü", p.Dongu > 0 ? p.Dongu.ToString("N0", Y.TR) : "Bildirilmiyor");
                k.Ekle("Gerilim", p.Volt > 0 ? p.Volt.ToString("0.00", Y.TR) + " V" : "").Ekle(p.Guc < 0 ? "Harcanan güç" : "Şarj gücü", Math.Abs(p.Guc) > 0.05 ? Math.Abs(p.Guc).ToString("0.0", Y.TR) + " W" : "").Ekle("Sıcaklık", p.Sicaklik.HasValue ? p.Sicaklik + " °C" : "");
                k.Ekle("Kimya", p.Kimya).Ekle("Üretim tarihi", p.Uretim.HasValue ? p.Uretim.Value.ToString("dd.MM.yyyy") : "").Ekle("Seri numarası", p.Seri, Durum.Yok, true); l.Add(k);
            }
            if (b.Gecmis.Count > 0)
            {
                var g = new Grafik { Baslik = "Batarya sağlığının geçmişi", Aciklama = "Tam şarj kapasitesinin fabrika kapasitesine oranı. Windows'un haftalık kayıtları.", Birim = "%", Tur = "cizgi", EnAzUst = 100 };
                foreach (var x in b.Gecmis) { g.Etiket.Add(x.T.ToString("dd.MM.yy")); g.Deger.Add(Math.Round(100 * x.Dolu / x.Tasarim, 1)); g.Ipucu.Add(x.T.ToString("dd.MM.yyyy") + ": %" + (100 * x.Dolu / x.Tasarim).ToString("0") + ", " + x.Dongu + " döngü"); }
                if (b.Gecmis.Count > 1) l.Add(g);
                var t = new Tablo("Batarya kayıtları", "Hafta", "Tam kapasite", "Fabrika kapasitesi", "Sağlık", "Döngü", "Pilde kullanım", "Prizde kullanım") { Aciklama = "Windows bu kayıtları haftalık tutar; pil süresi sıfır görünen haftalarda bilgisayar hep prizdedir." };
                foreach (var x in b.Gecmis.AsEnumerable().Reverse()) t.Ekle(Hucre.Gun(x.T), new Hucre { M = x.Dolu.ToString("N0", Y.TR) + " mWh", S = x.Dolu }, new Hucre { M = x.Tasarim.ToString("N0", Y.TR) + " mWh", S = x.Tasarim }, new Hucre { M = "%" + (100 * x.Dolu / x.Tasarim).ToString("0"), S = x.Dolu / x.Tasarim }, x.Dongu, Hucre.Sure(x.Pilde), Hucre.Sure(x.Prizde));
                l.Add(t);
            }
            return l;
        }

        // ------------------------------------------------------------ sistem, anakart
        static string Anlamli(string s) { string t = s.Trim(); return Regex.IsMatch(t, @"^(To be filled.*|Default string|System (Product Name|manufacturer|Version)|None|N/A|Not (Specified|Applicable)|O\.E\.M\.?|0+|x+|\.+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) ? "" : t; }
        public static SistemBilgi SistemOku()
        {
            var r = new SistemBilgi();
            foreach (var w in Y.Wmi("SELECT Manufacturer,Model,PCSystemType,SystemSKUNumber FROM Win32_ComputerSystem")) { r.Uretici = Anlamli(w.S("Manufacturer")); r.Model = Anlamli(w.S("Model")); r.Sku = Anlamli(w.S("SystemSKUNumber")); r.Dizustu = w.N("PCSystemType") == 2; }
            foreach (var w in Y.Wmi("SELECT ChassisTypes FROM Win32_SystemEnclosure"))
            {
                var a = w.O("ChassisTypes") as Array; if (a == null || a.Length == 0) continue; int t = Convert.ToInt32(a.GetValue(0));
                if (new[] { 8, 9, 10, 11, 12, 14, 18, 21, 30, 31, 32 }.Contains(t)) r.Dizustu = true;
                r.Tur = t == 3 || t == 4 || t == 5 || t == 6 || t == 7 || t == 15 ? "Masaüstü" : t == 13 ? "Hepsi bir arada" : t == 30 ? "Tablet" : t == 31 || t == 32 ? "Dönüştürülebilir" : t == 35 || t == 36 ? "Mini bilgisayar" : t == 17 || t == 23 ? "Sunucu" : r.Dizustu ? "Dizüstü" : "";
            }
            foreach (var w in Y.Wmi("SELECT * FROM Win32_BaseBoard")) { r.AnaUretici = Anlamli(w.S("Manufacturer")); r.AnaModel = Anlamli(w.S("Product")); r.AnaSurum = Anlamli(w.S("Version")); r.AnaSeri = Anlamli(w.S("SerialNumber")); }
            foreach (var w in Y.Wmi("SELECT * FROM Win32_BIOS")) { r.BiosUretici = w.S("Manufacturer"); r.BiosSurum = w.S("SMBIOSBIOSVersion"); r.BiosTarih = w.T("ReleaseDate"); r.Seri = Anlamli(w.S("SerialNumber")); }
            foreach (var w in Y.Wmi("SELECT UUID FROM Win32_ComputerSystemProduct")) r.Uuid = w.S("UUID");
            if (r.Uretici != "" && r.Model.StartsWith(r.Uretici + " ", StringComparison.OrdinalIgnoreCase)) r.Model = r.Model.Substring(r.Uretici.Length + 1);
            r.Sanal = Regex.IsMatch(r.Uretici + " " + r.Model, "VMware|VirtualBox|Virtual Machine|QEMU|KVM|Xen|Parallels", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            return r;
        }
        public static string Firmware() { int t; try { if (Win32.GetFirmwareType(out t)) return t == 2 ? "UEFI" : t == 1 ? "Eski BIOS (Legacy)" : ""; } catch { } return Y.Reg(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State", "UEFISecureBootEnabled") != null ? "UEFI" : ""; }
        public static int TpmSurum() { try { var b = new byte[16]; if (Win32.Tbsi_GetDeviceInfo(16, b) == 0) { uint v = BitConverter.ToUInt32(b, 4); return v == 2 ? 20 : v == 1 ? 12 : 0; } } catch { } return 0; }

        public static List<object> AnakartBolum()
        {
            var s = Veri.Sis.D; var l = new List<object>();
            l.Add(new Kart("Bilgisayar", s.Tur).Ekle("Üretici", s.Uretici).Ekle("Model", s.Model).Ekle("Ürün kodu (SKU)", s.Sku).Ekle("Sanal makine", s.Sanal ? "Evet" : "").Ekle("Seri numarası", s.Seri, Durum.Yok, true).Ekle("UUID", s.Uuid, Durum.Yok, true));
            l.Add(new Kart("Anakart").Ekle("Üretici", s.AnaUretici).Ekle("Model", s.AnaModel).Ekle("Sürüm", s.AnaSurum).Ekle("Seri numarası", s.AnaSeri, Durum.Yok, true));
            int tpm = TpmSurum(); long sb = Y.RegL(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State", "UEFISecureBootEnabled", -1);
            var b = new Kart("BIOS / UEFI").Ekle("Üretici", s.BiosUretici).Ekle("Sürüm", s.BiosSurum).Ekle("Tarih", s.BiosTarih.HasValue ? s.BiosTarih.Value.ToString("dd.MM.yyyy") + " (" + Y.Once(s.BiosTarih.Value) + ")" : "").Ekle("Önyükleme türü", Firmware());
            b.Ekle("Güvenli önyükleme", sb == 1 ? "Açık" : sb == 0 ? "Kapalı" : "Desteklenmiyor ya da bilinmiyor", sb == 1 ? Durum.Iyi : Durum.Yok).Ekle("TPM güvenlik yongası", tpm == 20 ? "2.0" : tpm == 12 ? "1.2" : "Bulunamadı", tpm == 20 ? Durum.Iyi : Durum.Yok); l.Add(b);
            var yv = Y.Wmi("SELECT SlotDesignation,CurrentUsage,Description FROM Win32_SystemSlot");
            if (yv.Count > 0) { var t = new Tablo("Genişleme yuvaları", "Yuva", "Tür", "Durum"); foreach (var w in yv) t.Ekle(w.S("SlotDesignation"), w.S("Description"), w.N("CurrentUsage") == 4 ? "Dolu" : w.N("CurrentUsage") == 3 ? "Boş" : "Bilinmiyor"); l.Add(t); }
            return l;
        }

        // ------------------------------------------------------------ ağ
        [DllImport("wlanapi.dll")] static extern int WlanOpenHandle(uint v, IntPtr r, out uint s, out IntPtr h);
        [DllImport("wlanapi.dll")] static extern int WlanCloseHandle(IntPtr h, IntPtr r);
        [DllImport("wlanapi.dll")] static extern int WlanEnumInterfaces(IntPtr h, IntPtr r, out IntPtr l);
        [DllImport("wlanapi.dll")] static extern int WlanQueryInterface(IntPtr h, ref Guid g, int kod, IntPtr r, out int n, out IntPtr d, IntPtr t);
        [DllImport("wlanapi.dll")] static extern void WlanFreeMemory(IntPtr p);
        public static WifiBilgi Wifi()
        {
            IntPtr h = IntPtr.Zero;
            try
            {
                uint v; if (WlanOpenHandle(2, IntPtr.Zero, out v, out h) != 0) return null; IntPtr l; if (WlanEnumInterfaces(h, IntPtr.Zero, out l) != 0) return null;
                int n = Marshal.ReadInt32(l); WifiBilgi r = null;
                for (int i = 0; i < n && r == null; i++)
                {
                    var gb = new byte[16]; Marshal.Copy(new IntPtr(l.ToInt64() + 8 + i * 532), gb, 0, 16); var g = new Guid(gb); int b; IntPtr d;
                    if (WlanQueryInterface(h, ref g, 7, IntPtr.Zero, out b, out d, IntPtr.Zero) != 0) continue;
                    var a = new byte[b]; Marshal.Copy(d, a, 0, b); WlanFreeMemory(d); if (b < 604) continue;
                    int su = Math.Min(32, BitConverter.ToInt32(a, 520)); int ph = BitConverter.ToInt32(a, 568), au = BitConverter.ToInt32(a, 596);
                    r = new WifiBilgi { Ad = Encoding.UTF8.GetString(a, 524, su), Bssid = BitConverter.ToString(a, 560, 6).Replace('-', ':'), Sinyal = BitConverter.ToInt32(a, 576), Alma = BitConverter.ToUInt32(a, 580) / 1000.0, Verme = BitConverter.ToUInt32(a, 584) / 1000.0 };
                    r.Standart = ph == 4 ? "802.11a" : ph == 5 ? "802.11b" : ph == 6 ? "802.11g" : ph == 7 ? "802.11n (Wi-Fi 4)" : ph == 8 ? "802.11ac (Wi-Fi 5)" : ph == 10 ? "802.11ax (Wi-Fi 6)" : ph == 11 ? "802.11be (Wi-Fi 7)" : "";
                    r.Guvenlik = au == 1 ? "Açık ağ (şifresiz)" : au == 2 ? "WEP (zayıf)" : au == 3 || au == 4 ? "WPA" : au == 6 ? "WPA2 kurumsal" : au == 7 ? "WPA2" : au == 9 ? "WPA3" : au == 8 ? "WPA3 kurumsal" : "";
                    if (WlanQueryInterface(h, ref g, 8, IntPtr.Zero, out b, out d, IntPtr.Zero) == 0) { r.Kanal = Marshal.ReadInt32(d); WlanFreeMemory(d); }
                }
                WlanFreeMemory(l); return r;
            }
            catch (Exception e) { Y.Gunluk("wifi", e); return null; }
            finally { if (h != IntPtr.Zero) WlanCloseHandle(h, IntPtr.Zero); }
        }
        static bool SanalAg(NetworkInterface n) { return Regex.IsMatch(n.Description + " " + n.Name, "Loopback|Pseudo|Teredo|isatap|6to4|WAN Miniport|Kernel Debug|Wi-Fi Direct|Npcap|WFP|QoS|Filter", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); }
        public static List<object> AgBolum()
        {
            var l = new List<object>(); var w = Wifi();
            if (w != null && w.Ad != "")
            {
                var k = new Kart("Wi-Fi bağlantısı", w.Standart).Olcu(w.Sinyal / 100.0, "Sinyal %" + w.Sinyal, w.Sinyal < 35 ? Durum.Kotu : w.Sinyal < 60 ? Durum.Uyari : Durum.Iyi);
                k.Ekle("Ağ adı", w.Ad, Durum.Yok, true).Ekle("Standart", w.Standart).Ekle("Kanal", w.Kanal > 0 ? w.Kanal + (w.Kanal <= 14 ? " (2,4 GHz)" : " (5 / 6 GHz)") : "").Ekle("Bağlantı hızı", w.Alma.ToString("0", Y.TR) + " / " + w.Verme.ToString("0", Y.TR) + " Mbps (indirme / yükleme)").Ekle("Güvenlik", w.Guvenlik, w.Guvenlik.StartsWith("Açık") || w.Guvenlik.StartsWith("WEP") ? Durum.Uyari : Durum.Yok).Ekle("Modem adresi (BSSID)", w.Bssid, Durum.Yok, true);
                l.Add(k);
            }
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces().Where(x => x.NetworkInterfaceType != NetworkInterfaceType.Loopback && x.NetworkInterfaceType != NetworkInterfaceType.Tunnel && !SanalAg(x)).OrderByDescending(x => x.OperationalStatus == OperationalStatus.Up))
            {
                bool acik = n.OperationalStatus == OperationalStatus.Up; var k = new Kart(n.Name, n.Description);
                k.Ekle("Durum", acik ? "Bağlı" : "Bağlı değil", acik ? Durum.Iyi : Durum.Yok); if (acik && n.Speed > 0) k.Ekle("Hız", n.Speed >= 1000000000 ? (n.Speed / 1e9).ToString("0.#", Y.TR) + " Gbps" : (n.Speed / 1e6).ToString("0") + " Mbps");
                k.Ekle("Fiziksel adres (MAC)", string.Join(":", n.GetPhysicalAddress().GetAddressBytes().Select(x => x.ToString("X2")).ToArray()), Durum.Yok, true);
                try
                {
                    if (acik)
                    {
                        var p = n.GetIPProperties();
                        foreach (var a in p.UnicastAddresses.Where(x => x.Address.AddressFamily == AddressFamily.InterNetwork)) k.Ekle("IPv4 adresi", a.Address.ToString(), Durum.Yok, true);
                        k.Ekle("Ağ geçidi (modem)", string.Join(", ", p.GatewayAddresses.Select(x => x.Address).Where(x => x.AddressFamily == AddressFamily.InterNetwork).Select(x => x.ToString()).ToArray()), Durum.Yok, true);
                        k.Ekle("DNS", string.Join(", ", p.DnsAddresses.Where(x => x.AddressFamily == AddressFamily.InterNetwork).Select(x => x.ToString()).ToArray()), Durum.Yok, true);
                        var i = n.GetIPv4Statistics(); k.Ekle("Açılıştan beri", "↓ " + Y.Boyut(i.BytesReceived) + "   ↑ " + Y.Boyut(i.BytesSent));
                    }
                }
                catch (Exception e) { Y.Gunluk("ağ " + n.Name, e); }
                l.Add(k);
            }
            return l;
        }

        // ------------------------------------------------------------ ses, kamera, yazıcı, giriş
        public static List<object> CevreBolum()
        {
            var l = new List<object>(); var a = Veri.Aygit.D.Where(x => x.Var).ToList();
            Action<string, Func<Aygit, bool>> ek = (b, f) => { var u = a.Where(f).GroupBy(x => x.GorunenAd).Select(g => g.First()).ToList(); if (u.Count == 0) return; var k = new Kart(b); foreach (var x in u) k.Ekle(x.GorunenAd, (x.SurucuVeren != "" && x.SurucuVeren != "Microsoft" ? x.SurucuVeren + " " : "") + (x.Surucu != "" ? "sürücü " + x.Surucu : "Takılı"), x.Sorun != 0 ? Durum.Uyari : Durum.Yok); l.Add(k); };
            ek("Ses donanımı", x => x.Sinif == "MEDIA"); ek("Hoparlör ve mikrofonlar", x => x.Sinif == "AudioEndpoint"); ek("Kamera", x => x.Sinif == "Camera" || x.Sinif == "Image"); ek("Klavyeler", x => x.Sinif == "Keyboard"); ek("Fare ve touchpad", x => x.Sinif == "Mouse");
            ek("Bluetooth", x => x.Sinif == "Bluetooth" && (x.Id.StartsWith("USB") || x.Id.StartsWith("BTHENUM\\DEV") || x.Id.StartsWith("BTHLE\\DEV"))); ek("CD/DVD ve kart okuyucu", x => x.Sinif == "CDROM" || x.Sinif == "MTD" || x.Sinif == "SmartCardReader"); ek("Parmak izi / yüz tanıma", x => x.Sinif == "Biometric");
            var yz = Y.Wmi("SELECT Name,DriverName,PortName,Default,WorkOffline,Network FROM Win32_Printer");
            if (yz.Count > 0) { var t = new Tablo("Yazıcılar", "Yazıcı", "Sürücü", "Bağlantı noktası", "Durum").Genislik(3, 3, 2, 1.5); Func<string, bool> ozel = s => Regex.IsMatch(s, @"^\\\\|\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}|://|^IP_", RegexOptions.CultureInvariant); foreach (var w in yz) { string ad = w.S("Name"), port = w.S("PortName").Length > 40 ? "" : w.S("PortName"); t.Ekle(ozel(ad) ? Hucre.Gizli(ad) : (object)ad, w.S("DriverName"), ozel(port) ? Hucre.Gizli(port) : (object)port, w.B("WorkOffline") ? "Çevrimdışı" : w.B("Default") ? "Varsayılan" : ""); } l.Add(t); }
            return l;
        }

        public static List<object> TumAygitBolum()
        {
            var l = new List<object>(); var a = Veri.Aygit.D; var s = a.Where(x => x.Var && x.Sorun != 0).ToList();
            var t = new Tablo("Sorunlu aygıtlar", "Aygıt", "Tür", "Sorun", "Kod", "Donanım kimliği") { Aciklama = "Sürücü ararken üreticinin sitesinde bilgisayar modelini, bulamazsanız donanım kimliğini aratın.", Bos = "Aygıt yöneticisinde sorunlu aygıt yok." }.Genislik(3, 1.5, 2.6, 0.7, 2.6);
            foreach (var x in s) { string y; t.Ekle(x.GorunenAd, Aygitlar.SinifTr(x.Sinif), Hucre.Dr(Aygitlar.Sorunlar.TryGetValue(x.Sorun, out y) ? y : "Bilinmeyen sorun", x.Sorun == 22 ? Durum.Bilgi : Durum.Uyari), x.Sorun, Regex.Replace(x.Id, @"(&SUBSYS.*|\\[^\\]*$)", "")); } l.Add(t);
            var v = new Tablo("Takılı aygıtlar ve sürücüleri", "Aygıt", "Adet", "Tür", "Üretici", "Sürücü", "Sürücü tarihi", "Sürücüyü veren") { Aciklama = "Microsoft kendi sürücülerine bilerek 21.06.2006 tarihini yazar; bu tarih sürücünün eski olduğu anlamına gelmez." }.Genislik(3.4, 0.6, 1.7, 1.8, 1.6, 1.2, 1.7);
            foreach (var x in a.Where(x => x.Var && x.Sinif != "VolumeSnapshot" && x.Sinif != "Volume" && x.Id != @"HTREE\ROOT\0").GroupBy(x => x.Sinif + "|" + x.GorunenAd + "|" + x.Surucu).Select(q => new { A = q.First(), N = q.Count() }).OrderBy(x => Aygitlar.SinifTr(x.A.Sinif), StringComparer.CurrentCulture).ThenBy(x => x.A.GorunenAd)) v.Ekle(x.A.GorunenAd, x.N, Aygitlar.SinifTr(x.A.Sinif), x.A.Uretici, x.A.Surucu, Hucre.Gun(x.A.SurucuTarih), x.A.SurucuVeren); l.Add(v);
            var g = new Tablo("Eskiden takılı olan diğer aygıtlar", "Aygıt", "Tür", "İlk görülme", "Son görülme") { Aciklama = "Windows'un hatırladığı ama şu an takılı olmayan parçalar. Değişen disk, ekran kartı ya da kablosuz kart burada görünür." }.Genislik(4, 2, 1.6, 1.6);
            var atla = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "VolumeSnapshot", "Volume", "SoftwareDevice", "AudioEndpoint", "PrintQueue", "SoftwareComponent", "HIDClass", "System" };
            foreach (var x in a.Where(x => !x.Var && !atla.Contains(x.Sinif) && !x.Id.StartsWith("SWD") && !x.Id.StartsWith("ROOT") && x.Sinif != "").OrderByDescending(x => x.SonCikarma ?? x.SonTakma ?? x.IlkKurulum ?? DateTime.MinValue)) g.Ekle(x.GorunenAd, Aygitlar.SinifTr(x.Sinif), Hucre.Tarih(x.IlkKurulum), Hucre.Tarih(x.SonCikarma ?? x.SonTakma)); l.Add(g);
            return l;
        }

        public static string Win11Uygunluk(out List<string> eksik)
        {
            eksik = new List<string>(); var c = Veri.Cpu.D;
            if (TpmSurum() != 20) eksik.Add("TPM 2.0 bulunamadı"); if (Firmware().StartsWith("Eski")) eksik.Add("UEFI yerine eski BIOS kullanılıyor"); if (Y.Reg(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State", "UEFISecureBootEnabled") == null) eksik.Add("Güvenli önyükleme desteği görünmüyor");
            if (Veri.Ram.D.Toplam < 3.9 * 1073741824.0) eksik.Add("Bellek 4 GB'tan az"); if (c.Cekirdek == 1) eksik.Add("İşlemci tek çekirdekli"); if (!Environment.Is64BitOperatingSystem && c.Mimari != 9 && c.Mimari != 12 && c.Genislik != 64) eksik.Add("İşlemci 64 bit değil");
            int n = IntelNesil(c.Ad); if (n > 0 && n < 8) eksik.Add("İşlemci Intel " + n + ". nesil (8. nesil ve üstü destekleniyor)");
            var m = Regex.Match(c.Ad, @"Ryzen\s+\w+\s+(?:PRO\s+)?(\d)\d{3}"); if (m.Success && m.Groups[1].Value == "1") eksik.Add("Ryzen 1000 serisi destek listesinde değil");
            if (Regex.IsMatch(c.Ad, @"Core\(TM\)2|Pentium\(R\) (Dual|4)|Athlon|Phenom|\bFX\b|A\d{1,2}-\d{4}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) eksik.Add("İşlemci destek listesinden eski");
            return eksik.Count == 0 ? "Temel koşulları karşılıyor" : "Karşılamıyor";
        }
    }
}
