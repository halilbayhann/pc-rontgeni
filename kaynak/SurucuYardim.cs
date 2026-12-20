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
        static readonly string[] ONEMLI = { "0106", "0104", "0108", "0200", "0280", "0300", "0302", "0380", "0401", "0403", "0C03" };
        static readonly Dictionary<string, string> PCIMARKA = new Dictionary<string, string> { { "8086", "Intel" }, { "1002", "AMD" }, { "1022", "AMD" }, { "10DE", "NVIDIA" }, { "10EC", "Realtek" }, { "14E4", "Broadcom" }, { "168C", "Qualcomm Atheros" }, { "1969", "Qualcomm Atheros" }, { "17CB", "Qualcomm" }, { "14C3", "MediaTek" }, { "1814", "Ralink" }, { "1B21", "ASMedia" }, { "1106", "VIA" }, { "197B", "JMicron" }, { "1180", "Ricoh" }, { "1217", "O2Micro" }, { "144D", "Samsung" }, { "15B7", "SanDisk / WD" }, { "1179", "Toshiba" }, { "1912", "Renesas" }, { "11AB", "Marvell" }, { "1B4B", "Marvell" }, { "104C", "Texas Instruments" } };

        // Kataloğa giden kimlik: yalnız parça türü, seri numarası ve bilgisayara özgü kısım yok
        public static string Kimlik(Aygit a)
        {
            var l = a.Kimlikler.Count > 0 ? a.Kimlikler : new List<string> { a.Id }; foreach (string s in l) { var m = Regex.Match(s, @"^(PCI\\VEN_[0-9A-F]{4}&DEV_[0-9A-F]{4}|USB\\VID_[0-9A-F]{4}&PID_[0-9A-F]{4}(&MI_\d\d)?|HDAUDIO\\FUNC_\d\d&VEN_[0-9A-F]{4}&DEV_[0-9A-F]{4})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); if (m.Success) return m.Value.ToUpperInvariant(); }
            foreach (string s in l) { var m = Regex.Match(s, @"^(?:ACPI\\|\*)([A-Z]{3}[0-9A-F]{4}|[A-Z]{4}[0-9A-F]{4})$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); if (m.Success) return "ACPI\\" + m.Groups[1].Value.ToUpperInvariant(); } string id = a.Id.Split('\\').Length > 1 ? string.Join("\\", a.Id.Split('\\').Take(2).ToArray()) : a.Id; return Regex.Replace(id, "&SUBSYS.*", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
        static string Anahtar(string k) { var m = Regex.Match(k, "VEN_(....)&DEV_(....)"); return m.Success ? m.Groups[1].Value + ":" + m.Groups[2].Value : k.Substring(k.IndexOf('\\') + 1); }
        static string SinifKodu(Aygit a) { foreach (string s in a.Kimlikler) { var m = Regex.Match(s, @"^PCI\\(?:VEN_....&(?:DEV_....&)?)?CC_([0-9A-F]{4})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); if (m.Success) return m.Groups[1].Value.ToUpperInvariant(); } return ""; }
        public static string[] Bilgi(Aygit a)      // ad, ne işe yarar, olmazsa, üretici
        {
            string k = Kimlik(a), an = Anahtar(k), mk = "", sk = SinifKodu(a); if (k.StartsWith("PCI")) PCIMARKA.TryGetValue(an.Substring(0, 4), out mk); else if (an.StartsWith("INT")) mk = "Intel"; else if (an.StartsWith("HPQ")) mk = "HP"; else if (k.StartsWith("USB")) mk = Aygitlar.UsbMarka(k.Substring(8, 4)); if (string.IsNullOrEmpty(mk)) mk = a.Uretici.StartsWith("(") ? "" : a.Uretici;
            var b = BILINEN.Select(x => x.Split('|')).FirstOrDefault(x => x[0].Split(',').Contains(an)); if (b != null) return new[] { b[1], b[2], b[3], mk };
            var s = SINIF.Select(x => x.Split('|')).FirstOrDefault(x => x[0] == sk); if (s != null) return new[] { (mk != "" ? mk + " " : "") + s[1], "", ONEMLI.Contains(sk) ? "Bu parça sürücüsüz çalışmaz ya da yavaş çalışır. Kurmanız gerekir." : "", mk }; return new[] { a.GorunenAd, "", "", mk };
        }
        public static string KatalogAdresi(string kimlik) { return "https://www.catalog.update.microsoft.com/Search.aspx?q=" + Uri.EscapeDataString(kimlik); }
        // Üreticinin sürücü sayfası; tanınmıyorsa model adıyla arama
        public static string[] UreticiSayfasi(SistemBilgi s)
        {
            string u = (s.Uretici + " " + (s.Dizustu || s.Uretici != "" ? "" : s.AnaUretici)).ToLowerInvariant(); foreach (string x in new[] { "hp|hewlett|HP|https://support.hp.com/tr-tr/drivers", "lenovo|lenovo|Lenovo|https://pcsupport.lenovo.com/tr/tr", "dell|alienware|Dell|https://www.dell.com/support/home/tr-tr", "asus|asustek|ASUS|https://www.asus.com/tr/support/download-center/", "casper|casper|Casper|https://www.casper.com.tr/destek", "monster|monster|Monster|https://www.monsternotebook.com.tr/", "samsung|samsung|Samsung|https://www.samsung.com/tr/support/", "toshiba|dynabook|Toshiba / Dynabook|https://support.dynabook.com/drivers", "huawei|huawei|Huawei|https://consumer.huawei.com/tr/support/", "msi|micro-star|MSI|https://www.msi.com/support/download", "gigabyte|giga-byte|Gigabyte|https://www.gigabyte.com/tr/Support" }) { var p = x.Split('|'); if (Regex.IsMatch(u, @"\b(" + p[0] + "|" + p[1] + @")\b")) return new[] { p[2] + " sürücü sayfasını aç", p[3] }; }
            string m = (s.Uretici + " " + s.Model).Trim(); if (m == "") m = (s.AnaUretici + " " + s.AnaModel).Trim(); return m == "" ? null : new[] { "Sürücü sayfasını internette ara", "https://www.bing.com/search?q=" + Uri.EscapeDataString(m + " sürücü indir") };
        }
        public static List<object> Bolum()
        {
            var l = new List<object>(); var s = Veri.Sis.D; var so = Veri.Aygit.D.Where(x => x.Var && x.Sorun != 0 && x.Sorun != 45).ToList(); var us = UreticiSayfasi(s);
            if (so.Count == 0) l.Add(new Not { Metin = "Sürücüsü eksik ya da sorunlu parça yok.", D = Durum.Iyi });
            else l.Add(new Not { Metin = "Önce Windows Update'e bakın: \"İsteğe bağlı güncellemeler\" içinde bu parçaların sürücüsü hazır bekliyor olabilir. Orada yoksa aşağıdaki düğmeleri kullanın.", Dugme = "İsteğe bağlı güncellemeler", Eylem = "ac:ms-settings:windowsupdate-optionalupdates" });
            foreach (var a in so)
            {
                var b = Bilgi(a); string y, k = Kimlik(a); bool kapali = a.Sorun == 22; var kt = new Kart(b[0], Aygitlar.Sorunlar.TryGetValue(a.Sorun, out y) ? y : "Sorun kodu " + a.Sorun); kt.D = kapali ? Durum.Bilgi : Durum.Uyari; kt.Ekle("Ne işe yarar", b[1]).Ekle("Olmazsa", b[2]).Ekle("Parçanın üreticisi", b[3]).Ekle("Windows'taki adı", a.GorunenAd != b[0] ? a.GorunenAd : "").Ekle("Donanım kimliği", k).Ekle("Sorun kodu", a.Sorun.ToString());
                if (kapali) kt.Ekle("Ne yapmalı", "Bilerek kapatılmış. Aygıt Yöneticisi'nde sağ tıklayıp Aygıtı etkinleştir deyin.").Dugme("Aygıt Yöneticisi", "ac:devmgmt.msc"); else { kt.Dugme("Microsoft kataloğunda ara", "ac:" + KatalogAdresi(k)); if (us != null) kt.Dugme(us[0], "ac:" + us[1]); } l.Add(kt);
            }
            var pc = new Kart("Bu bilgisayar", "Üreticinin sayfası bu adı sorar"); pc.Ekle("Üretici", s.Uretici).Ekle("Model", s.Model).Ekle("Ürün kodu", s.Sku).Ekle("Anakart", (s.AnaUretici + " " + s.AnaModel).Trim()).Ekle("BIOS", s.BiosSurum + (s.BiosTarih.HasValue ? ", " + s.BiosTarih.Value.ToString("dd.MM.yyyy") : "")); if (us != null) pc.Dugme(us[0], "ac:" + us[1]); if (s.Model != "") pc.Dugme("Model adını kopyala", "kopyala:" + s.Model); l.Add(pc);
            var ek = new Kart("Ekran kartı sürücüsü", "Üreticinin kendi sayfası"); bool n = false, am = false, i = false; foreach (var g in Veri.Gpu.D) { string t = (g.Ad + " " + g.Uretici).ToLowerInvariant(); ek.Ekle(g.Ad, g.Surucu + (g.Tarih.HasValue ? ", " + g.Tarih.Value.ToString("dd.MM.yyyy") : "")); n |= t.Contains("nvidia"); am |= t.Contains("amd") || t.Contains("radeon"); i |= t.Contains("intel"); } if (n) ek.Dugme("NVIDIA sürücüleri", "ac:https://www.nvidia.com/tr-tr/drivers/"); if (am) ek.Dugme("AMD sürücüleri", "ac:https://www.amd.com/en/support/download/drivers.html"); if (i) ek.Dugme("Intel sürücü yardımcısı", "ac:https://www.intel.com.tr/content/www/tr/tr/support/detect.html"); if (ek.S.Count > 0) l.Add(ek);
            if (so.Any(x => x.Sorun != 22)) l.Add(new Not { Metin = "Katalogdan inen .cab dosyasını çift tıklayıp içindekileri bir klasöre çıkarın. Aygıt Yöneticisi'nde parçaya sağ tıklayın, \"Sürücüyü güncelleştir\" ve \"Sürücüler için bilgisayarıma gözat\" deyip o klasörü gösterin.", Dugme = "Aygıt Yöneticisi", Eylem = "ac:devmgmt.msc" });
            var tb = new Tablo("Önemli parçaların sürücüleri", "Parça", "Tür", "Sürüm", "Sürücü tarihi", "Yaşı", "Veren") { Aciklama = "Eski sürücü kötü demek değildir. Parça sorunsuz çalışıyorsa değiştirmeyin." }.Genislik(3.4, 1.6, 1.6, 1.3, 1.6, 1.8); var sn = new[] { "Display", "Net", "MEDIA", "Bluetooth", "HDC", "SCSIAdapter", "Camera", "Image", "Mouse", "Biometric", "Printer" };
            foreach (var a in Veri.Aygit.D.Where(x => x.Var && sn.Contains(x.Sinif) && x.Surucu != "" && !Regex.IsMatch(x.Id, @"^(ROOT|SWD|BTH|HID|\{)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)).GroupBy(x => x.GorunenAd + x.Surucu).Select(g => g.First()).OrderBy(x => x.SurucuTarih ?? DateTime.MaxValue)) { bool win = a.SurucuTarih.HasValue && a.SurucuTarih.Value.Date == new DateTime(2006, 6, 21) || a.SurucuVeren == "Microsoft"; double yil = a.SurucuTarih.HasValue ? (DateTime.Now - a.SurucuTarih.Value).TotalDays / 365.25 : 0; tb.Ekle(a.GorunenAd, Aygitlar.SinifTr(a.Sinif), a.Surucu, win ? new Hucre { M = "", S = 0L } : Hucre.Gun(a.SurucuTarih), win ? new Hucre { M = "Windows'a ait", S = -1.0 } : new Hucre { M = yil < 1 ? "1 yıldan yeni" : yil.ToString("0") + " yıl", S = yil }, a.SurucuVeren); } l.Add(tb); return l;
        }
    }
}
