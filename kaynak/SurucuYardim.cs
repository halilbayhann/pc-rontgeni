// Sürücü yardımcısı: sürücüsüz parçanın ne olduğu, gerekli olup olmadığı ve nereden alınacağı
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PCRontgeni
{
    static class SurucuYardim
    {
        // kimlik | ad | ne işe yarar | olmazsa
        static readonly string[] BILINEN = {
            "INT3400|Intel ısı ve güç yöneticisi (DPTF)|Isınmaya göre işlemcinin hızını ayarlayan Intel yazılımının ana parçası.|Bilgisayar onsuz da çalışır. Kurulursa ısı ve hız dengesi üreticinin ayarıyla yürür.",
            "INT3403|Intel ısı algılayıcısı (DPTF)|Kasa içindeki sıcaklık algılayıcılarını Intel'in ısı yöneticisine bağlar.|Bilgisayar onsuz da çalışır.",
            "INT3404|Intel fan denetimi (DPTF)|Fanı Intel'in ısı yöneticisine bağlar.|Fan yine BIOS tarafından yönetilir.",
            "INT33A0|Intel Smart Connect|Uykudayken e-posta gibi şeyleri güncelleyen eski bir özellik.|Gerekli değil, Intel bu özelliği bıraktı.",
            "INT33D5|Intel klavye kısayolları (HID Event Filter)|Parlaklık, uçak modu gibi özel tuşları Windows'a iletir.|Bazı Fn tuşları çalışmayabilir.",
            "8086:1903|İşlemcinin ısı denetimi|İşlemcinin sıcaklık ve güç sınırlarını Intel'in ısı yöneticisine bildirir.|Bilgisayar onsuz da çalışır; ısı koruması işlemcinin içinde ayrıca vardır.",
            "8086:1911|Intel GMM hızlandırıcı|Ses tanıma gibi işleri az güçle yapan küçük yardımcı birim.|Günlük kullanımda eksikliği fark edilmez.",
            "8086:9D21|Yonga setinin güç yöneticisi|Anakart yongasının uyku ve güç durumlarını yönetir.|Bilgisayar çalışır. Yonga seti (chipset) paketi kurulunca adı görünür.",
            "8086:9D31|Yonga setinin ısı algılayıcısı|Anakart yongasının sıcaklığını ölçer.|Bilgisayar çalışır. Yonga seti (chipset) paketi kurulunca adı görünür.",
            "8086:A121|Yonga setinin güç yöneticisi|Anakart yongasının uyku ve güç durumlarını yönetir.|Bilgisayar çalışır. Yonga seti (chipset) paketi kurulunca adı görünür.",
            "8086:A131|Yonga setinin ısı algılayıcısı|Anakart yongasının sıcaklığını ölçer.|Bilgisayar çalışır. Yonga seti (chipset) paketi kurulunca adı görünür.",
            "8086:9D60|Intel Serial IO (I2C)|Çoğu dizüstünde touchpad ve dokunmatik ekran buna bağlıdır.|Touchpad çalışmayabilir ya da çok parmak hareketlerini tanımaz.",
            "8086:9D61|Intel Serial IO (I2C)|Çoğu dizüstünde touchpad ve dokunmatik ekran buna bağlıdır.|Touchpad çalışmayabilir ya da çok parmak hareketlerini tanımaz.",
            "8086:1C3A,8086:1E3A,8086:8C3A,8086:9C3A,8086:9CBA,8086:9D3A,8086:A13A|Intel Yönetim Motoru arabirimi (MEI)|İşlemci, BIOS ve Windows arasında güç ve güvenlik bilgisi taşır.|Bilgisayar geç kapanabilir ya da uykudan kalkınca takılabilir. Kurmanız iyi olur.",
            "8086:1C22,8086:1E22,8086:8C22,8086:9C22,8086:9D23,8086:A123,1022:790B|SMBus denetleyicisi|Sıcaklık algılayıcıları ve RAM bilgisi gibi küçük verilerin geçtiği hat.|Bilgisayar onsuz da çalışır.",
            "SMO8800,SMO8810|Dell düşme algılayıcısı|Bilgisayar düşerken döner diski korur.|SSD'li bilgisayarda gerekmez.",
            "HPQ0004|HP 3D DriveGuard|Bilgisayar düşerken döner diski korur.|SSD'li bilgisayarda gerekmez.",
            "HPQ6001|HP kablosuz düğmesi|Uçak modu tuşunu Windows'a iletir.|Uçak modu tuşu çalışmayabilir.",
            "VPC2004|Lenovo güç yönetimi|Fn tuşları ve pil koruma ayarı için gereken bağlantı.|Bazı Fn tuşları ve Lenovo Vantage ayarları çalışmaz.",
            "ATK4001,ATK4002|ASUS kablosuz denetimi|Uçak modu tuşunu Windows'a iletir.|Uçak modu tuşu çalışmayabilir.",
            "MSFT0101|Güvenlik yongası (TPM 2.0)|Şifreleme anahtarlarını saklar; BitLocker ve Windows 11 kullanır.|BitLocker ve Windows Hello sorun çıkarabilir." };
        // PCI sınıf kodundan parça türü
        static readonly string[] SINIF = { "0106|SATA disk denetleyicisi", "0104|RAID denetleyicisi", "0108|NVMe disk denetleyicisi", "0200|Kablolu ağ kartı (Ethernet)", "0280|Kablosuz ağ kartı (Wi-Fi)", "0300|Ekran kartı", "0302|Ekran kartı", "0380|Ekran kartı", "0401|Ses kartı", "0403|Ses kartı", "0480|Ses ya da görüntü birimi", "0580|Bellek denetleyicisi", "0604|PCI köprüsü", "0700|Seri bağlantı noktası", "0780|İletişim denetleyicisi", "0805|SD kart okuyucu", "0880|Sistem birimi", "0C03|USB denetleyicisi", "0C05|SMBus denetleyicisi", "0C80|Seri veri yolu (touchpad bağlantısı olabilir)", "0D11|Bluetooth", "0D80|Kablosuz birim", "1080|Güvenlik işlemcisi", "1180|Isı ya da sinyal birimi", "FF00|Kart okuyucu olabilir" };
        // USB sınıfı (U + sınıf [+ alt sınıf]) ve HD Audio işlevi (H + işlev) için tür adları
        static readonly string[] USBSINIF = { "UE001|Bluetooth", "UE0|Kablosuz birim (Bluetooth olabilir)", "U0E|Kamera", "U01|Ses aygıtı (USB)", "U02|Modem ya da ağ bağdaştırıcısı (USB)", "U03|Klavye, fare ya da oyun kolu", "U07|Yazıcı", "U08|USB bellek ya da disk", "U0B|Akıllı kart okuyucu", "U0D|Güvenlik aygıtı", "U10|Ses ve görüntü aygıtı", "U11|USB-C bağlantı bilgisi", "UEF|Çok işlevli USB aygıtı", "UFF|Üreticiye özel USB aygıtı (telefon, Wi-Fi ya da parmak izi okuyucu olabilir)", "H01|Ses yongası (HD Audio)", "H02|Modem (HD Audio)" };
        static readonly string[] ONEMLI = { "0106", "0104", "0108", "0200", "0280", "0300", "0302", "0380", "0401", "0403", "0C03", "H01" };
        static readonly Dictionary<string, string> PCIMARKA = new Dictionary<string, string> { { "8086", "Intel" }, { "1002", "AMD" }, { "1022", "AMD" }, { "10DE", "NVIDIA" }, { "10EC", "Realtek" }, { "14E4", "Broadcom" }, { "168C", "Qualcomm Atheros" }, { "1969", "Qualcomm Atheros" }, { "17CB", "Qualcomm" }, { "14C3", "MediaTek" }, { "1814", "Ralink" }, { "1B21", "ASMedia" }, { "1106", "VIA" }, { "197B", "JMicron" }, { "1180", "Ricoh" }, { "1217", "O2Micro" }, { "144D", "Samsung" }, { "15B7", "SanDisk / WD" }, { "1179", "Toshiba" }, { "1912", "Renesas" }, { "11AB", "Marvell" }, { "1B4B", "Marvell" }, { "104C", "Texas Instruments" }, { "14F1", "Conexant" }, { "111D", "IDT" } };

        // Sorun koduna göre kullanıcının yapabileceği ilk iş
        public static string NeYapmali(int kod)
        {
            switch (kod)
            {
                case 1: case 18: case 31: case 32: case 37: case 39: case 40: return "Sürücü bozuk ya da eksik yüklenmiş. Aygıt Yöneticisi'nde parçaya sağ tıklayıp \"Cihazı kaldır\" deyin, sonra aşağıdaki \"Donanımı yeniden tara\" düğmesine basın. Düzelmezse sürücüyü üreticinin sitesinden yeniden kurun.";
                case 3: return "Sürücü bozuk olabilir ya da bellek yetmiyor. Açık programları kapatıp bilgisayarı yeniden başlatın; sürerse sürücüyü yeniden kurun.";
                case 10: return "Parça başlatılamadı. Önce bilgisayarı yeniden başlatın. Düzelmezse sürücüyü üreticinin sitesinden yeniden kurun; USB ise başka bir bağlantı noktası deneyin.";
                case 12: return "Başka bir parçayla kaynak çakışması var. BIOS güncellemesi ya da yeni eklenen bir kartı çıkarmak gerekebilir; emin değilseniz servise danışın.";
                case 14: case 38: case 21: case 49: return "Bilgisayarı yeniden başlatın; çoğunlukla bu kadarı yeter.";
                case 19: return "Bu parçanın kayıt defteri bilgisi bozuk. Aygıt Yöneticisi'nde parçayı kaldırıp \"Donanımı yeniden tara\" deyin.";
                case 22: return "Bilerek kapatılmış. Aygıt Yöneticisi'nde sağ tıklayıp \"Cihazı etkinleştir\" deyin.";
                case 24: return "Parça takılı değil ya da tam algılanmıyor. Takılıp çıkarılan bir parçaysa çıkarıp yeniden takın.";
                case 28: return "Sürücüsü hiç kurulmamış. Önce Windows Update'in isteğe bağlı güncellemelerine, sonra aşağıdaki katalog ve üretici düğmelerine bakın.";
                case 29: return "BIOS ayarlarından kapatılmış. BIOS'a girip bu parçayı açın (dizüstünde çoğunlukla Fn tuşlarıyla açılan kablosuz kart ya da kamera olur).";
                case 41: return "Sürücü yüklendi ama parça bulunamadı. Takılıp çıkarılan bir parçaysa yeniden takın; değilse sürücüyü kaldırıp yeniden kurun.";
                case 43: return "Parça kendi arızasını bildirdi. USB ise başka bir bağlantı noktası ve başka bir kablo deneyin; bilgisayarı tamamen kapatıp fişini çekin, bir dakika sonra açın. Sürerse parçanın kendisi arızalı olabilir.";
                case 47: return "Güvenle kaldırılmak üzere durdurulmuş. Çıkarıp yeniden takın.";
                case 48: return "Bu sürücü Windows ile uyumsuz olduğu için engellendi. Üreticinin sitesinden yeni sürümünü kurun.";
                case 52: return "Sürücünün dijital imzası doğrulanamadı. Üreticinin imzalı, güncel sürücüsünü kurun.";
                default: return "Aygıt Yöneticisi'nde parçaya sağ tıklayıp \"Cihazı kaldır\" deyin, sonra \"Donanımı yeniden tara\" düğmesine basın.";
            }
        }

        // Aygıt Yöneticisi'ndeki "Donanım değişikliklerini tara" ile aynı iş. Bitince hata metni (yoksa null) bildirilir.
        [System.Runtime.InteropServices.DllImport("cfgmgr32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out uint dn, string id, int bayrak);
        [System.Runtime.InteropServices.DllImport("cfgmgr32.dll")] static extern int CM_Reenumerate_DevNode(uint dn, int bayrak);
        static int taraniyor;
        public static void YenidenTara(Action<string> bitti)
        {
            if (System.Threading.Interlocked.Exchange(ref taraniyor, 1) == 1) return;
            new System.Threading.Thread(() =>
            {
                string h = null; int once = Veri.Aygit.D.Count(x => x.Var && x.Sorun != 0 && x.Sorun != 45);
                try
                {
                    uint kok; int r = CM_Locate_DevNodeW(out kok, null, 0); if (r == 0) r = CM_Reenumerate_DevNode(kok, 1);       // 1: bitene kadar bekle
                    if (r != 0 && Y.Yonetici && Y.Yapi >= 19041) { Y.Komut(Y.System32("pnputil.exe"), "/scan-devices", 60000); r = 0; }
                    if (r != 0) h = "Donanım taranamadı (kod " + r + ")." + (Y.Yonetici ? "" : " Yönetici olarak açıp yeniden deneyin.");
                    System.Threading.Thread.Sleep(1500); Veri.Aygit.Yenile(); Veri.Usb.Yenile();
                    if (h == null) { int simdi = Veri.Aygit.D.Count(x => x.Var && x.Sorun != 0 && x.Sorun != 45); h = "Tarama bitti. Sorunlu parça: önce " + once + ", şimdi " + simdi + "."; }
                }
                catch (Exception e) { h = "Donanım taranamadı: " + e.Message; }
                finally { System.Threading.Interlocked.Exchange(ref taraniyor, 0); }
                bitti(h);
            }) { IsBackground = true }.Start();
        }

        // Kataloğa giden kimlik: yalnız parça türü, seri numarası ve bilgisayara özgü kısım yok
        public static string Kimlik(Aygit a)
        {
            var l = a.Kimlikler.Count > 0 ? a.Kimlikler : new List<string> { a.Id }; foreach (string s in l) { var m = Regex.Match(s, @"^(PCI\\VEN_[0-9A-F]{4}&DEV_[0-9A-F]{4}|USB\\VID_[0-9A-F]{4}&PID_[0-9A-F]{4}(&MI_\d\d)?|HDAUDIO\\FUNC_\d\d&VEN_[0-9A-F]{4}&DEV_[0-9A-F]{4})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); if (m.Success) return m.Value.ToUpperInvariant(); }
            foreach (string s in l) { var m = Regex.Match(s, @"^(?:ACPI\\|\*)([A-Z]{3}[0-9A-F]{4}|[A-Z]{4}[0-9A-F]{4})$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); if (m.Success) return "ACPI\\" + m.Groups[1].Value.ToUpperInvariant(); } string id = a.Id.Split('\\').Length > 1 ? string.Join("\\", a.Id.Split('\\').Take(2).ToArray()) : a.Id; return Regex.Replace(id, "&SUBSYS.*", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
        static string Anahtar(string k) { var m = Regex.Match(k, "VEN_(....)&DEV_(....)"); return m.Success ? m.Groups[1].Value + ":" + m.Groups[2].Value : k.Substring(k.IndexOf('\\') + 1); }
        static string SinifKodu(Aygit a)
        {
            var l = a.Kimlikler.Count > 0 ? a.Kimlikler : new List<string> { a.Id }; const RegexOptions o = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
            foreach (string s in l) { var m = Regex.Match(s, @"^PCI\\(?:VEN_....&(?:DEV_....&)?)?CC_([0-9A-F]{4})", o); if (m.Success) return m.Groups[1].Value.ToUpperInvariant(); }
            foreach (string s in l) { var m = Regex.Match(s, @"^USB\\Class_([0-9A-F]{2})(?:&SubClass_([0-9A-F]{2}))?", o); if (m.Success) return ("U" + m.Groups[1].Value + m.Groups[2].Value).ToUpperInvariant(); }
            foreach (string s in l) { var m = Regex.Match(s, @"^HDAUDIO\\FUNC_([0-9A-F]{2})", o); if (m.Success) return "H" + m.Groups[1].Value.ToUpperInvariant(); }
            return "";
        }
        static string[] SinifBul(string sk)
        {
            if (sk == "") return null; var s = SINIF.Concat(USBSINIF).Select(x => x.Split('|')).FirstOrDefault(x => x[0] == sk); if (s == null && sk.StartsWith("U") && sk.Length > 3) s = USBSINIF.Select(x => x.Split('|')).FirstOrDefault(x => x[0] == sk.Substring(0, 3)); return s;
        }
        public static string[] Bilgi(Aygit a)      // ad, ne işe yarar, olmazsa, üretici
        {
            string k = Kimlik(a), an = Anahtar(k), mk = "", sk = SinifKodu(a); if (k.StartsWith("PCI") || k.StartsWith("HDAUDIO")) PCIMARKA.TryGetValue(an.Substring(0, 4), out mk); else if (an.StartsWith("INT")) mk = "Intel"; else if (an.StartsWith("HPQ")) mk = "HP"; else if (k.StartsWith("USB")) mk = Aygitlar.UsbMarka(k.Substring(8, 4)); if (string.IsNullOrEmpty(mk)) mk = a.Uretici.StartsWith("(") ? "" : a.Uretici;
            var b = BILINEN.Select(x => x.Split('|')).FirstOrDefault(x => x[0].Split(',').Contains(an)); if (b != null) return new[] { b[1], b[2], b[3], mk };
            var s = SinifBul(sk); if (s != null) return new[] { (mk != "" ? mk + " " : "") + s[1], "", ONEMLI.Contains(sk) ? "Bu parça sürücüsüz çalışmaz ya da yavaş çalışır. Kurmanız gerekir." : "", mk }; return new[] { a.GorunenAd, "", "", mk };
        }
        public static string KatalogAdresi(string kimlik) { return "https://www.catalog.update.microsoft.com/Search.aspx?q=" + Uri.EscapeDataString(kimlik); }
        // Üreticinin sürücü sayfası; tanınmıyorsa model adıyla arama
        public static string[] UreticiSayfasi(SistemBilgi s)
        {
            string u = (s.Uretici + " " + (s.Dizustu || s.Uretici != "" ? "" : s.AnaUretici)).ToLowerInvariant();
            if (u.Contains("microsoft") && s.Model.IndexOf("Surface", StringComparison.OrdinalIgnoreCase) >= 0) return new[] { "Surface sürücü sayfasını aç", "https://support.microsoft.com/tr-tr/surface/download-drivers-and-firmware-for-surface-09bb2e09-2a4b-cb69-0951-078a7739e120" };
            foreach (string x in new[] { "hp|hewlett|HP|https://support.hp.com/tr-tr/drivers", "acer|acer|Acer|https://www.acer.com/tr-tr/support/drivers-and-manuals", "lenovo|lenovo|Lenovo|https://pcsupport.lenovo.com/tr/tr", "dell|alienware|Dell|https://www.dell.com/support/home/tr-tr", "asus|asustek|ASUS|https://www.asus.com/tr/support/download-center/", "casper|casper|Casper|https://www.casper.com.tr/destek", "monster|monster|Monster|https://www.monsternotebook.com.tr/", "samsung|samsung|Samsung|https://www.samsung.com/tr/support/", "toshiba|dynabook|Toshiba / Dynabook|https://support.dynabook.com/drivers", "huawei|huawei|Huawei|https://consumer.huawei.com/tr/support/", "msi|micro-star|MSI|https://www.msi.com/support/download", "gigabyte|giga-byte|Gigabyte|https://www.gigabyte.com/tr/Support" }) { var p = x.Split('|'); if (Regex.IsMatch(u, @"\b(" + p[0] + "|" + p[1] + @")\b")) return new[] { p[2] + " sürücü sayfasını aç", p[3] }; }
            string m = (s.Uretici + " " + s.Model).Trim(); if (m == "") m = (s.AnaUretici + " " + s.AnaModel).Trim(); return m == "" ? null : new[] { "Sürücü sayfasını internette ara", "https://www.bing.com/search?q=" + Uri.EscapeDataString(m + " sürücü indir") };
        }
        public static List<object> Bolum()
        {
            var l = new List<object>(); var s = Veri.Sis.D; var so = Veri.Aygit.D.Where(x => x.Var && x.Sorun != 0 && x.Sorun != 45).ToList(); var us = UreticiSayfasi(s);
            if (so.Count == 0) l.Add(new Not { Metin = "Sürücüsü eksik ya da sorunlu parça yok.", D = Durum.Iyi });
            else if (so.All(x => x.Sorun == 22)) l.Add(new Not { Metin = "Yalnız bilerek kapatılmış parçalar var; sürücü gerekmez. İsterseniz Aygıt Yöneticisi'nden yeniden açabilirsiniz.", Dugme = "Aygıt Yöneticisi", Eylem = "ac:devmgmt.msc" });
            else l.Add(new Not { Metin = Y.Win10 ? "Önce Windows Update'e bakın: \"İsteğe bağlı güncellemeler\" içinde bu parçaların sürücüsü hazır bekliyor olabilir. Orada yoksa aşağıdaki düğmeleri kullanın." : "Önce Windows Update'e bakın: isteğe bağlı güncellemeler arasında bu parçaların sürücüsü olabilir. Orada yoksa aşağıdaki düğmeleri kullanın.", Dugme = Y.Win10 ? "İsteğe bağlı güncellemeler" : "Windows Update", Eylem = "ayar:ms-settings:windowsupdate-optionalupdates~control.exe|/name Microsoft.WindowsUpdate" });
            if (so.Count > 0) l.Add(new Not { Metin = "Bir parçayı yeni taktıysanız, sürücü kurduysanız ya da Aygıt Yöneticisi'nde kaldırdıysanız Windows'a donanımı yeniden taratın.", Dugme = "Donanımı yeniden tara", Eylem = "tara-aygit" });
            foreach (var a in so)
            {
                var b = Bilgi(a); string y, k = Kimlik(a); bool kapali = a.Sorun == 22; var kt = new Kart(b[0], Aygitlar.Sorunlar.TryGetValue(a.Sorun, out y) ? y : "Sorun kodu " + a.Sorun); kt.D = kapali ? Durum.Bilgi : Durum.Uyari; kt.Ekle("Ne yapmalı", NeYapmali(a.Sorun), kapali ? Durum.Bilgi : Durum.Uyari).Ekle("Ne işe yarar", b[1]).Ekle("Olmazsa", b[2]).Ekle("Parçanın üreticisi", b[3]).Ekle("Windows'taki adı", a.GorunenAd != b[0] ? a.GorunenAd : "").Ekle("Donanım kimliği", k).Ekle("Sorun kodu", a.Sorun.ToString());
                if (kapali || a.Sorun == 43 || a.Sorun == 19 || a.Sorun == 24 || a.Sorun == 47) kt.Dugme("Aygıt Yöneticisi", "ac:devmgmt.msc"); if (!kapali) { kt.Dugme("Microsoft kataloğunda ara", "ac:" + KatalogAdresi(k)); if (us != null) kt.Dugme(us[0], "ac:" + us[1]); } l.Add(kt);
            }
            var pc = new Kart("Bu bilgisayar", "Üreticinin sayfası bu adı sorar"); pc.Ekle("Üretici", s.Uretici).Ekle("Model", s.Model).Ekle("Ürün kodu", s.Sku).Ekle("Anakart", (s.AnaUretici + " " + s.AnaModel).Trim()).Ekle("BIOS", s.BiosSurum + (s.BiosTarih.HasValue ? ", " + s.BiosTarih.Value.ToString("dd.MM.yyyy") : "")); if (us != null) pc.Dugme(us[0], "ac:" + us[1]); if (s.Model != "") pc.Dugme("Model adını kopyala", "kopyala:" + s.Model); l.Add(pc);
            var ek = new Kart("Ekran kartı sürücüsü", "Üreticinin kendi sayfası"); bool n = false, am = false, i = false; foreach (var g in Veri.Gpu.D) { string t = (g.Ad + " " + g.Uretici).ToLowerInvariant(); ek.Ekle(g.Ad, g.Surucu + (g.Tarih.HasValue ? ", " + g.Tarih.Value.ToString("dd.MM.yyyy") : "")); n |= t.Contains("nvidia"); am |= t.Contains("amd") || t.Contains("radeon"); i |= t.Contains("intel"); } if (n) ek.Dugme("NVIDIA sürücüleri", "ac:https://www.nvidia.com/tr-tr/drivers/"); if (am) ek.Dugme("AMD sürücüleri", "ac:https://www.amd.com/en/support/download/drivers.html"); if (i) ek.Dugme("Intel sürücü yardımcısı", "ac:https://www.intel.com.tr/content/www/tr/tr/support/detect.html"); if (ek.S.Count > 0) l.Add(ek);
            if (so.Any(x => x.Sorun != 22)) l.Add(new Not { Metin = "Katalogdan inen .cab dosyasını çift tıklayıp içindekileri bir klasöre çıkarın. Aygıt Yöneticisi'nde parçaya sağ tıklayın, \"Sürücüyü güncelleştir\" ve \"Sürücüler için bilgisayarıma gözat\" deyip o klasörü gösterin.", Dugme = "Aygıt Yöneticisi", Eylem = "ac:devmgmt.msc" });
            var tb = new Tablo("Önemli parçaların sürücüleri", "Parça", "Tür", "Sürüm", "Sürücü tarihi", "Yaşı", "Veren") { Aciklama = "Eski sürücü kötü demek değildir. Parça sorunsuz çalışıyorsa değiştirmeyin." }.Genislik(3.4, 1.6, 1.6, 1.3, 1.6, 1.8); var sn = new[] { "Display", "Net", "MEDIA", "Bluetooth", "HDC", "SCSIAdapter", "Camera", "Image", "Mouse", "Biometric", "Printer" };
            foreach (var a in Veri.Aygit.D.Where(x => x.Var && sn.Contains(x.Sinif) && x.Surucu != "" && !Regex.IsMatch(x.Id, @"^(ROOT|SWD|BTH|HID|\{)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)).GroupBy(x => x.GorunenAd + x.Surucu).Select(g => g.First()).OrderBy(x => x.SurucuTarih ?? DateTime.MaxValue)) { bool win = a.SurucuTarih.HasValue && a.SurucuTarih.Value.Date == new DateTime(2006, 6, 21) || a.SurucuVeren == "Microsoft"; double yil = a.SurucuTarih.HasValue ? (DateTime.Now - a.SurucuTarih.Value).TotalDays / 365.25 : 0; tb.Ekle(a.GorunenAd, Aygitlar.SinifTr(a.Sinif), a.Surucu, win ? new Hucre { M = "", S = 0L } : Hucre.Gun(a.SurucuTarih), win ? new Hucre { M = "Windows'a ait", S = -1.0 } : new Hucre { M = yil < 1 ? "1 yıldan yeni" : yil.ToString("0") + " yıl", S = yil }, a.SurucuVeren); } l.Add(tb); return l;
        }
    }
}
