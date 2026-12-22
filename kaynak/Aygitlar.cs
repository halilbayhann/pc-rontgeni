// SetupAPI ile tüm aygıtlar (şu an takılı olan ve olmayan), USB geçmişi ve olay günlüğü okuyucu
using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace PCRontgeni
{
    class Aygit
    {
        public string Id = "", Ad = "", Tanim = "", Sinif = "", Uretici = "", BusAd = "", Konum = "", Ust = "", Servis = "", Surucu = "", SurucuVeren = "", Sayan = "";
        public Guid Konteyner, SinifGuid;
        public bool Var;
        public int Sorun;
        public DateTime? IlkKurulum, SonTakma, SonCikarma, SurucuTarih;
        public List<string> Kimlikler = new List<string>();       // yalnız sorunlu aygıtta okunur
        public string GorunenAd { get { return Ad != "" ? Ad : (Tanim != "" ? Tanim : (BusAd != "" ? BusAd : "Adı bilinmeyen parça (" + (Id.Split((char)92).Length > 1 ? Id.Split((char)92)[1].Split((char)38)[0] : Id) + ")")); } }
    }

    class UsbAygit
    {
        public string Ad = "", Tur = "", Seri = "", Vid = "", Pid = "", Marka = "", Harf = "", Id = "", Etiket = "";
        public bool Var, Dahili;
        public DateTime? Ilk, SonTakma, SonCikarma;
        public List<string> Parcalar = new List<string>();
    }

    class TakmaOlayi { public DateTime T; public bool Takma; public string Ad = "", Seri = ""; public double Boyut; public TimeSpan? Kaldi; public int No; }

    static class Aygitlar
    {
        [StructLayout(LayoutKind.Sequential)] struct DEVINFO { public int cb; public Guid g; public uint inst; public IntPtr r; }
        [StructLayout(LayoutKind.Sequential)] struct IFDATA { public int cb; public Guid g; public int f; public IntPtr r; }
        [StructLayout(LayoutKind.Sequential)] struct KEY { public Guid g; public uint pid; }
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr SetupDiGetClassDevsW(IntPtr guid, string sayan, IntPtr hwnd, uint bayrak);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr SetupDiGetClassDevsW(ref Guid guid, string sayan, IntPtr hwnd, uint bayrak);
        [DllImport("setupapi.dll", SetLastError = true)] static extern bool SetupDiEnumDeviceInfo(IntPtr h, uint i, ref DEVINFO d);
        [DllImport("setupapi.dll", SetLastError = true)] static extern bool SetupDiDestroyDeviceInfoList(IntPtr h);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool SetupDiGetDeviceInstanceIdW(IntPtr h, ref DEVINFO d, StringBuilder s, int n, out int g);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool SetupDiGetDevicePropertyW(IntPtr h, ref DEVINFO d, ref KEY k, out uint tur, byte[] b, int n, out int g, uint f);
        [DllImport("setupapi.dll", SetLastError = true)]
        static extern bool SetupDiEnumDeviceInterfaces(IntPtr h, IntPtr d, ref Guid g, uint i, ref IFDATA f);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool SetupDiGetDeviceInterfaceDetailW(IntPtr h, ref IFDATA f, IntPtr det, int n, out int g, IntPtr d);

        static readonly Guid G_DEV = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0");
        static readonly Guid G_DURUM = new Guid("4340a6c5-93fa-4706-972c-7b648008a5a7");
        static readonly Guid G_BUS = new Guid("540b947e-8b40-45bc-a8a2-6a0b894cbda2");
        static readonly Guid G_TARIH = new Guid("83da6326-97a6-4088-9453-a1923f573b29");
        static readonly Guid G_SUR = new Guid("a8b865dd-2e3d-4094-ad97-e593a70c75d6");
        static readonly Guid G_KON = new Guid("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c");
        public static readonly Guid DAHILI = new Guid("00000000-0000-0000-ffff-ffffffffffff");

        [ThreadStatic] static byte[] tampon;
        static byte[] Oz(IntPtr h, ref DEVINFO d, Guid g, uint pid, out int n)
        {
            if (tampon == null) tampon = new byte[8192];
            var k = new KEY { g = g, pid = pid }; uint tur;
            if (!SetupDiGetDevicePropertyW(h, ref d, ref k, out tur, tampon, tampon.Length, out n, 0)) { n = 0; return null; }
            return tampon;
        }
        static string Metin(IntPtr h, ref DEVINFO d, Guid g, uint pid)
        {
            int n; var b = Oz(h, ref d, g, pid, out n); if (b == null || n < 2) return "";
            return Y.Temiz(Encoding.Unicode.GetString(b, 0, n).Split('\0')[0]);
        }
        static DateTime? Zaman(IntPtr h, ref DEVINFO d, Guid g, uint pid)
        {
            int n; var b = Oz(h, ref d, g, pid, out n); if (b == null || n < 8) return null;
            var t = Y.Ft(BitConverter.ToInt64(b, 0)); return t.HasValue && t.Value.Year > 1985 ? t : null;
        }

        public static List<Aygit> Oku()
        {
            var l = new List<Aygit>();
            IntPtr h = SetupDiGetClassDevsW(IntPtr.Zero, null, IntPtr.Zero, 4);
            if (h == Win32.GECERSIZ) return l;
            try
            {
                var d = new DEVINFO(); d.cb = Marshal.SizeOf(typeof(DEVINFO));
                var sb = new StringBuilder(1024);
                for (uint i = 0; SetupDiEnumDeviceInfo(h, i, ref d); i++)
                {
                    int n; sb.Length = 0;
                    if (!SetupDiGetDeviceInstanceIdW(h, ref d, sb, sb.Capacity, out n)) continue;
                    var a = new Aygit { Id = sb.ToString(), SinifGuid = d.g };
                    a.Ad = Metin(h, ref d, G_DEV, 14); a.Tanim = Metin(h, ref d, G_DEV, 2); a.Sinif = Metin(h, ref d, G_DEV, 9);
                    a.Uretici = Metin(h, ref d, G_DEV, 13); a.Konum = Metin(h, ref d, G_DEV, 15); a.Servis = Metin(h, ref d, G_DEV, 6);
                    a.Sayan = Metin(h, ref d, G_DEV, 24); if (a.Sayan == "") a.Sayan = a.Id.Split('\\')[0];
                    a.BusAd = Metin(h, ref d, G_BUS, 4); a.Ust = Metin(h, ref d, G_DURUM, 8);
                    a.Surucu = Metin(h, ref d, G_SUR, 3); a.SurucuVeren = Metin(h, ref d, G_SUR, 9); a.SurucuTarih = Zaman(h, ref d, G_SUR, 2);
                    a.IlkKurulum = Zaman(h, ref d, G_TARIH, 101); a.SonTakma = Zaman(h, ref d, G_TARIH, 102); a.SonCikarma = Zaman(h, ref d, G_TARIH, 103);
                    var b = Oz(h, ref d, G_KON, 2, out n); if (b != null && n >= 16) { var g = new byte[16]; Array.Copy(b, g, 16); a.Konteyner = new Guid(g); }
                    b = Oz(h, ref d, G_DURUM, 2, out n); a.Var = b != null && n >= 4;      // DevNodeStatus yalnız takılı aygıtta var
                    b = Oz(h, ref d, G_BUS, 5, out n); if (b != null && n >= 1) a.Var = b[0] != 0;
                    b = Oz(h, ref d, G_DURUM, 3, out n); if (b != null && n >= 4) a.Sorun = BitConverter.ToInt32(b, 0);
                    if (!a.Var) a.Sorun = 0;
                    if (a.Sorun != 0) foreach (uint p in new uint[] { 3, 4 }) { b = Oz(h, ref d, G_DEV, p, out n); if (b != null) a.Kimlikler.AddRange(Encoding.Unicode.GetString(b, 0, n).Split('\0').Where(x => x != "")); }
                    l.Add(a);
                }
            }
            finally { SetupDiDestroyDeviceInfoList(h); }
            return l;
        }

        public static List<string> ArayuzYollari(Guid g)
        {
            var l = new List<string>();
            IntPtr h = SetupDiGetClassDevsW(ref g, null, IntPtr.Zero, 0x12);
            if (h == Win32.GECERSIZ) return l;
            try
            {
                var f = new IFDATA(); f.cb = Marshal.SizeOf(typeof(IFDATA));
                for (uint i = 0; i < 64 && SetupDiEnumDeviceInterfaces(h, IntPtr.Zero, ref g, i, ref f); i++)
                {
                    int n; SetupDiGetDeviceInterfaceDetailW(h, ref f, IntPtr.Zero, 0, out n, IntPtr.Zero);
                    if (n <= 0) continue;
                    IntPtr p = Marshal.AllocHGlobal(n);
                    try
                    {
                        Marshal.WriteInt32(p, IntPtr.Size == 8 ? 8 : 6);
                        if (SetupDiGetDeviceInterfaceDetailW(h, ref f, p, n, out n, IntPtr.Zero)) l.Add(Marshal.PtrToStringUni(new IntPtr(p.ToInt64() + 4)));
                    }
                    finally { Marshal.FreeHGlobal(p); }
                }
            }
            finally { SetupDiDestroyDeviceInfoList(h); }
            return l;
        }

        // ---------------------------------------------------------------- USB geçmişi
        static readonly Dictionary<string, string> Markalar = MarkaTablosu();
        public static string UsbMarka(string vid) { string m; return Markalar.TryGetValue(vid, out m) ? m : ""; }
        static Dictionary<string, string> MarkaTablosu()
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in ("0951:Kingston|0781:SanDisk|04E8:Samsung|05AC:Apple|046D:Logitech|045E:Microsoft|1058:Western Digital|0BC2:Seagate|0480:Toshiba|0930:Toshiba|13FE:Phison|" +
                "090C:Silicon Motion|058F:Alcor|8564:Transcend|125F:ADATA|18A5:Verbatim|0BDA:Realtek|8087:Intel|413C:Dell|03F0:HP|17EF:Lenovo|04F2:Chicony|05C8:Cheng Uei|0408:Quanta|5986:Bison|" +
                "04D9:Holtek|1A2C:China Resource|258A:Sino Wealth|1BCF:Sunplus|0C45:Microdia|1532:Razer|1038:SteelSeries|1B1C:Corsair|0B05:ASUS|1462:MSI|0D8C:C-Media|04A9:Canon|04B8:Epson|04F9:Brother|" +
                "0482:Kyocera|0924:Xerox|18D1:Google|2717:Xiaomi|12D1:Huawei|22D9:Oppo|2A70:OnePlus|0FCE:Sony|054C:Sony|057E:Nintendo|0BB4:HTC|1004:LG|22B8:Motorola|1BBB:Alcatel|0E8D:MediaTek|05C6:Qualcomm|1782:Spreadtrum|" +
                "067B:Prolific|0403:FTDI|1A86:QinHeng (CH340)|10C4:Silicon Labs|2341:Arduino|174C:ASMedia|152D:JMicron|05E3:Genesys Logic|2109:VIA Labs|1A40:Terminus|2357:TP-Link|148F:Ralink|0CF3:Atheros|0A5C:Broadcom|" +
                "0E0F:VMware|80EE:VirtualBox|24AE:Rapoo|062A:MosArt|093A:Pixart|1C4F:SiGma Micro|0A12:Cambridge Silicon Radio|08BB:Texas Instruments|154B:PNY|0DD8:Netac|048D:ITE|1F75:Innostor|05DC:Lexar|21C4:Lexar|" +
                "0634:Micron|0411:Buffalo|059F:LaCie|04C5:Fujitsu|04DA:Panasonic|07B4:Olympus|04B0:Nikon|2207:Rockchip|1F3A:Allwinner|2C7C:Quectel").Split('|'))
            { var a = p.Split(new[] { ':' }, 2); d[a[0]] = a[1]; }
            return d;
        }

        static string TurBul(List<Aygit> p, Aygit kok)
        {
            Func<string, bool> sinif = s => p.Any(x => x.Sinif.Equals(s, StringComparison.OrdinalIgnoreCase));
            Func<string, bool> servis = s => p.Any(x => x.Servis.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0);
            bool depo = p.Any(x => x.Id.StartsWith("USBSTOR", StringComparison.OrdinalIgnoreCase)) || servis("USBSTOR") || servis("UASPStor");
            if (kok.Servis.IndexOf("hub", StringComparison.OrdinalIgnoreCase) >= 0) return "USB çoklayıcı";
            if (depo && sinif("CDROM") && !sinif("DiskDrive")) return "CD/DVD sürücü";
            if (sinif("Printer") || servis("usbprint")) return "Yazıcı";
            if (sinif("Camera") || sinif("Image") || servis("usbvideo")) return "Kamera";
            if (p.Any(x => x.Servis.StartsWith("WUDFWpdMtp", StringComparison.OrdinalIgnoreCase)) || kok.Sinif == "WPD" || kok.Id.IndexOf("VID_05AC&PID_12", StringComparison.OrdinalIgnoreCase) >= 0 || sinif("AndroidUsbDeviceClass")) return "Telefon / tablet";
            if (depo) return "USB bellek / disk";
            if (sinif("Bluetooth")) return "Bluetooth alıcı";
            if (sinif("Net")) return "Ağ / Wi-Fi alıcı";
            if (sinif("MEDIA") || sinif("AudioEndpoint")) return "Ses aygıtı";
            bool kl = sinif("Keyboard"), fr = sinif("Mouse");
            if (kl && fr) return "Klavye + fare";
            if (kl) return "Klavye"; if (fr) return "Fare";
            if (sinif("Ports")) return "Seri port dönüştürücü";
            if (sinif("SmartCardReader")) return "Kart okuyucu";
            if (sinif("HIDClass")) return "Giriş aygıtı";
            return "Diğer";
        }

        public static List<UsbAygit> UsbGecmisi(List<Aygit> tum)
        {
            var harfler = HarfEslesme();
            var sonuc = new List<UsbAygit>();
            var cocuk = tum.Where(a => a.Ust != "").ToLookup(a => a.Ust, StringComparer.OrdinalIgnoreCase);
            var kont = tum.Where(a => a.Konteyner != Guid.Empty && a.Konteyner != DAHILI).ToLookup(a => a.Konteyner);
            var rx = new Regex(@"^USB\\VID_([0-9A-F]{4})&PID_([0-9A-F]{4})\\(.+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            foreach (var k in tum)
            {
                var m = rx.Match(k.Id); if (!m.Success) continue;
                var p = new List<Aygit> { k };
                var kuyruk = new Queue<Aygit>(); kuyruk.Enqueue(k);
                bool hub = k.Servis.IndexOf("hub", StringComparison.OrdinalIgnoreCase) >= 0;
                while (!hub && kuyruk.Count > 0 && p.Count < 80)
                    foreach (var c in cocuk[kuyruk.Dequeue().Id]) if (!p.Contains(c)) { p.Add(c); kuyruk.Enqueue(c); }
                if (!hub && k.Konteyner != Guid.Empty && k.Konteyner != DAHILI)
                    foreach (var c in kont[k.Konteyner]) if (!p.Contains(c) && !rx.IsMatch(c.Id)) p.Add(c);
                var u = new UsbAygit { Id = k.Id, Vid = m.Groups[1].Value.ToUpperInvariant(), Pid = m.Groups[2].Value.ToUpperInvariant(), Var = k.Var, Dahili = k.Konteyner == DAHILI };
                string seri = m.Groups[3].Value; u.Seri = seri.Contains("&") ? "" : seri;
                string marka; u.Marka = Markalar.TryGetValue(u.Vid, out marka) ? marka : "";
                u.Tur = TurBul(p, k);
                var depo = p.FirstOrDefault(x => x.Id.StartsWith("USBSTOR\\DISK", StringComparison.OrdinalIgnoreCase) || (x.Sinif == "DiskDrive" && x != k));
                var wpd = p.FirstOrDefault(x => x.Sinif == "WPD");
                var adli = p.FirstOrDefault(x => x != k && x.Ad != "" && (x.Sinif == "Printer" || x.Sinif == "MEDIA" || x.Sinif == "Camera" || x.Sinif == "Image" || x.Sinif == "Net"));
                if (depo != null) u.Ad = Regex.Replace(depo.GorunenAd, @"\s+(USB Device|SCSI Disk Device)$", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                else if (u.Tur == "Telefon / tablet" && wpd != null) u.Ad = wpd.GorunenAd;
                else if (k.BusAd != "") u.Ad = k.BusAd;
                else if (adli != null) u.Ad = adli.Ad;
                else u.Ad = k.GorunenAd;
                if (wpd != null && depo != null) u.Etiket = wpd.GorunenAd;
                if (u.Marka == "" && k.Uretici != "" && !k.Uretici.StartsWith("(")) u.Marka = k.Uretici;
                foreach (var x in p) { string s = x.GorunenAd; if (s != u.Ad && !u.Parcalar.Contains(s)) u.Parcalar.Add(s); }
                u.Ilk = p.Where(x => x.IlkKurulum.HasValue).Select(x => x.IlkKurulum).DefaultIfEmpty(null).Min();
                u.SonTakma = k.SonTakma; u.SonCikarma = k.SonCikarma;
                if (u.Seri != "") { string hf; if (harfler.TryGetValue(u.Seri, out hf)) u.Harf = hf; }
                sonuc.Add(u);
            }
            return sonuc.OrderByDescending(u => u.Var).ThenByDescending(u => u.SonTakma ?? u.Ilk ?? DateTime.MinValue).ToList();
        }

        static Dictionary<string, string> HarfEslesme()
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (var k = Y.Kok(Microsoft.Win32.RegistryHive.LocalMachine))
                using (var m = k.OpenSubKey(@"SYSTEM\MountedDevices"))
                    if (m != null) foreach (string ad in m.GetValueNames())
                        {
                            if (!ad.StartsWith(@"\DosDevices\")) continue;
                            var b = m.GetValue(ad) as byte[]; if (b == null || b.Length < 40) continue;
                            var x = Regex.Match(Encoding.Unicode.GetString(b), @"USBSTOR#[^#]+#([^#&]+)"); if (x.Success) d[x.Groups[1].Value] = ad.Substring(12);
                        }
            }
            catch (Exception e) { Y.Gunluk("MountedDevices", e); }
            return d;
        }

        // Windows'un bölüm günlüğü: USB disklerin her takılıp çıkarılışı (Windows 10+)
        public static List<TakmaOlayi> TakmaCikarma()
        {
            var l = new List<TakmaOlayi>();
            foreach (var e in Olay.Oku("Microsoft-Windows-Partition/Diagnostic", "*[System[EventID=1006]]", 6000))
            {
                string bus = e.V("BusType"); if (bus != "7" && bus != "12" && bus != "13") continue;
                string uretici = e.V("Manufacturer"), model = e.V("Model"), seri = e.V("SerialNumber");
                if (uretici == "NULL") uretici = ""; if (model == "NULL") model = ""; if (seri == "NULL") seri = "";
                double boy; double.TryParse(e.V("Capacity"), NumberStyles.Any, CultureInfo.InvariantCulture, out boy);
                int no; int.TryParse(e.V("DiskNumber"), out no);
                l.Add(new TakmaOlayi { T = e.T, Takma = boy > 0, Ad = Regex.Replace((uretici.Trim() + " " + model.Trim()).Trim(), @"\s+", " "), Seri = seri.Trim(), Boyut = boy, No = no });
            }
            l = l.OrderBy(x => x.T).ToList();
            // Windows çıkarmayı bazen kapasitesiyle birlikte ikinci kez yazar: arada açılış yoksa ikinci kayıt çıkarmadır
            var acilis = Veri.Guc.D.L.Where(x => x.Baslangic.StartsWith("Açılış")).Select(x => x.Bas).ToList();
            var acik = new Dictionary<int, TakmaOlayi>();
            foreach (var o in l)
            {
                TakmaOlayi a;
                if (o.Takma && acik.TryGetValue(o.No, out a) && a.Seri == o.Seri && a.Ad == o.Ad && (DateTime.Now - a.T).TotalDays < 400 && !acilis.Any(t => t > a.T && t <= o.T.AddMinutes(1))) o.Takma = false;
                if (o.Takma) acik[o.No] = o;
                else if (acik.TryGetValue(o.No, out a))
                {
                    if (o.Ad == "") o.Ad = a.Ad; if (o.Seri == "") o.Seri = a.Seri;
                    o.Boyut = a.Boyut; o.Kaldi = o.T - a.T; acik.Remove(o.No);
                }
            }
            l.Reverse();
            return l.Where(x => x.Ad != "" || x.Takma).ToList();
        }

        public static readonly Dictionary<int, string> Sorunlar = new Dictionary<int, string> {
            {1,"Aygıt doğru yapılandırılmamış"},{3,"Sürücü bozuk olabilir ya da bellek yetersiz"},{10,"Aygıt başlatılamıyor"},{12,"Yeterli boş kaynak yok"},{14,"Bilgisayar yeniden başlatılmalı"},
            {16,"Kullandığı kaynaklar belirlenemedi"},{18,"Sürücü yeniden yüklenmeli"},{19,"Kayıt defteri bilgisi bozuk"},{21,"Windows aygıtı kaldırıyor"},{22,"Aygıt devre dışı bırakılmış"},
            {24,"Aygıt yok, düzgün çalışmıyor ya da sürücüsü eksik"},{28,"Sürücüsü yüklü değil"},{29,"BIOS'ta kapatılmış"},{31,"Sürücü yüklenemedi"},{32,"Sürücü hizmeti kapalı"},{33,"Kaynak belirlenemedi"},
            {35,"BIOS kaynak bilgisi eksik"},{37,"Sürücü başlatılamadı"},{38,"Sürücünün eski kopyası bellekte, yeniden başlatın"},{39,"Sürücü bozuk ya da eksik"},{40,"Sürücü kayıt bilgisi hatalı"},
            {41,"Sürücü yüklendi ama donanım bulunamadı"},{43,"Aygıt sorun bildirdiği için durduruldu"},{44,"Bir uygulama aygıtı kapattı"},{45,"Aygıt şu an takılı değil"},{47,"Güvenli çıkarma için hazırlanmış"},
            {48,"Sorunlu sürücü engellendi"},{50,"Ayarlar uygulanamadı"},{52,"Sürücünün dijital imzası doğrulanamadı"},{54,"Aygıt sıfırlanıyor"}};

        static readonly Dictionary<string, string> siniflar = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            {"AudioEndpoint","Ses giriş/çıkış"},{"Battery","Batarya"},{"Biometric","Biyometrik"},{"Camera","Kamera"},{"CDROM","CD/DVD"},{"Computer","Bilgisayar"},{"DiskDrive","Disk"},{"Display","Ekran kartı"},
            {"Firmware","Bellenim"},{"HDC","Disk denetleyici"},{"HIDClass","Giriş aygıtı (HID)"},{"Image","Görüntüleme"},{"Keyboard","Klavye"},{"MEDIA","Ses / video"},{"Monitor","Monitör"},{"Mouse","Fare / touchpad"},
            {"MTD","Kart okuyucu"},{"Net","Ağ bağdaştırıcısı"},{"Ports","Bağlantı noktası"},{"Printer","Yazıcı"},{"PrintQueue","Yazdırma kuyruğu"},{"Processor","İşlemci"},{"SCSIAdapter","Depolama denetleyici"},
            {"SecurityDevices","Güvenlik (TPM)"},{"SmartCardReader","Akıllı kart okuyucu"},{"SoftwareDevice","Yazılım aygıtı"},{"SoftwareComponent","Yazılım bileşeni"},{"System","Sistem aygıtı"},{"Volume","Birim"},
            {"VolumeSnapshot","Birim gölgesi"},{"WPD","Taşınabilir aygıt"},{"","Bilinmeyen"}};
        public static string SinifTr(string s) { string t; return siniflar.TryGetValue(s ?? "", out t) ? t : s; }
    }

    // ---------------------------------------------------------------- olay günlüğü
    class OlayKaydi
    {
        public DateTime T; public int Id; public string Kaynak; public long No; public byte[] Ikili;
        public List<string> P = new List<string>(); public Dictionary<string, string> Adli = new Dictionary<string, string>();
        public string V(string ad) { string s; return Adli.TryGetValue(ad, out s) ? s : ""; }
        public string V(int i) { return i < P.Count ? P[i] : ""; }
    }

    static class Olay
    {
        // hata verilirse okuma hatası günlüğe yazılmaz, ona bildirilir (izin gerektiren günlükler için)
        public static List<OlayKaydi> Oku(string gunluk, string xpath, int enCok = 20000, Action<Exception> hata = null)
        {
            var l = new List<OlayKaydi>();
            try
            {
                var q = new EventLogQuery(gunluk, PathType.LogName, xpath) { ReverseDirection = true };
                using (var r = new EventLogReader(q) { BatchSize = 128 })
                {
                    EventRecord e;
                    while (l.Count < enCok && (e = r.ReadEvent()) != null)
                        using (e)
                        {
                            var o = new OlayKaydi { Id = e.Id, Kaynak = e.ProviderName, T = (e.TimeCreated ?? DateTime.MinValue), No = e.RecordId ?? 0 };
                            try { Coz(e.ToXml(), o); } catch { }
                            l.Add(o);
                        }
                }
            }
            catch (Exception ex) { if (hata != null) hata(ex); else Y.Gunluk("günlük " + gunluk, ex); }
            return l;
        }
        static readonly Regex rxVeri = new Regex(@"<Data(?: Name=(?:'([^']*)'|""([^""]*)""))?\s*(?:/>|>([^<]*)</Data>)", RegexOptions.Compiled);
        static readonly Regex rxIkili = new Regex(@"<Binary>([0-9A-Fa-f]+)</Binary>", RegexOptions.Compiled);
        static void Coz(string xml, OlayKaydi o)
        {
            foreach (Match m in rxVeri.Matches(xml))
            {
                string ad = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value, v = m.Groups[3].Value;
                if (v.IndexOf('&') >= 0) v = System.Net.WebUtility.HtmlDecode(v);
                o.P.Add(v); if (ad != "") o.Adli[ad] = v;
            }
            var b = rxIkili.Match(xml);
            if (b.Success) { string h = b.Groups[1].Value; o.Ikili = new byte[h.Length / 2]; for (int i = 0; i < o.Ikili.Length; i++) o.Ikili[i] = Convert.ToByte(h.Substring(i * 2, 2), 16); }
        }
    }
}
