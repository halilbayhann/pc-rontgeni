// Rapor çıktıları: HTML, düz metin, CSV
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace PCRontgeni
{
    static class Rapor
    {
        const string GIZ = "gizlendi";
        static string H(string s) { return System.Net.WebUtility.HtmlEncode(Maskele(s ?? "")); }
        // Gizli işaretli alanların dışında kalan yerlerde de (aygıt adı, yol, ağ adı) kişisel adları siler
        static List<System.Text.RegularExpressions.Regex> maske; static readonly object kilit = new object();
        // Kişi adı sanılıp maskelenirse raporu bozacak genel sözcükler ve markalar (tam ad için de geçerli: kullanıcı adı "Lenovo" ise markayı silmeyiz)
        static readonly HashSet<string> Genel = new HashSet<string>(new[] { "DESKTOP", "LAPTOP", "WINDOWS", "USER", "USERS", "ADMIN", "ADMINISTRATOR", "YÖNETİCİ", "KULLANICI", "KULLANICI1", "HOME", "OFFICE", "TEST", "PC", "PC1", "PC2", "WINDOWS USER", "NETWORK", "ETHERNET", "DATA", "VERİ", "YEREL DİSK", "LOCAL DISK", "NEW VOLUME", "YENİ BİRİM", "SYSTEM", "SİSTEM", "RECOVERY", "BOOT", "OS", "WINRE", "ESD-USB", "USB", "DISK", "DİSK", "YEDEK", "BACKUP", "ARŞİV", "ARSIV", "OYUN", "GAMES", "DEPO", "MÜZİK", "FİLM", "BELGELER", "PROGRAMLAR", "DRIVE", "VOLUME", "UNTITLED", "NO NAME",
            "INTEL", "AMD", "NVIDIA", "LENOVO", "ASUS", "ACER", "DELL", "HP", "CASPER", "MONSTER", "MICROSOFT", "SAMSUNG", "TOSHIBA", "KINGSTON", "SANDISK", "TRANSCEND", "WD", "SEAGATE", "CRUCIAL", "KIOXIA", "ADATA", "LEXAR", "SONY", "LG", "XIAOMI", "HUAWEI", "APPLE", "MSI", "GIGABYTE", "TOSHIBA EXT", "VERBATIM", "PHILIPS", "VESTEL", "EXCALIBUR", "HUAWEI", "REALTEK", "TP-LINK", "ZYXEL", "TURKCELL", "SUPERONLINE", "TÜRK TELEKOM", "TURKTELEKOM", "VODAFONE", "TTNET" }, StringComparer.OrdinalIgnoreCase);
        static bool Genelmi(string s) { return Genel.Contains(s.Trim()) || Genel.Contains(s.Trim().ToUpperInvariant()); }
        static void MaskeKur(bool ac)
        {
            maske = null; if (!ac) return; var l = new List<string> { Environment.UserName, Environment.MachineName, Y.RegS(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "RegisteredOwner"), Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)) };
            foreach (string s in l.ToList()) l.AddRange((s ?? "").Split(' ', '.', '_', '-', '@').Where(x => x.Length >= 3));
            try { var w = Donanim.Wifi(); if (w != null) l.Add(w.Ad); } catch { } try { l.AddRange(Olay.Oku("Microsoft-Windows-NetworkProfile/Operational", "*[System[EventID=10000]]", 4000).Select(x => x.V("Name")).Distinct()); } catch { }
            // Sürücü (birim) etiketleri ve takılan aygıtların görünen adları kişi adı taşıyabilir ("Ayşe'nin diski")
            try { l.AddRange(Diskler.Birimler().Select(x => x.Etiket)); } catch { } try { var u = Veri.Usb.Hazir; if (u != null) l.AddRange(u.Select(x => x.Etiket)); } catch { }
            var r = l.Where(x => x != null && x.Trim().Length >= 3 && !Genelmi(x)).Select(x => x.Trim()).ToList();
            // Kullanıcının raporda ayrıca gizlenmesini istediği sözcükler (şirket adı, oda numarası…): kısa da olsa, genel de olsa alınır
            r.AddRange(Ayar.Al("gizle_ek").Split(',', ';', '\n').Select(x => x.Trim()).Where(x => x.Length >= 2));
            var rx = r.Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(x => x.Length).Select(x => new System.Text.RegularExpressions.Regex(@"(?<![\p{L}\p{N}])" + System.Text.RegularExpressions.Regex.Escape(x) + @"(?![\p{L}\p{N}])", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant)).ToList();
            const string CIHAZ = "iPhone|iPad|Galaxy|AirPods|Watch|Tab|S\\d|A\\d|Redmi|Phone|Buds|MacBook|Pixel|Telefonu|Tableti|Bilgisayarı|Kulaklığı";
            rx.Insert(0, new System.Text.RegularExpressions.Regex(@"[^<>|\[\]:\r\n]{1,40}? adlı kişi(ye ait|nin)(?= )")); rx.Insert(1, new System.Text.RegularExpressions.Regex(@"\p{L}+( \p{L}+)?['’]s(?= (" + CIHAZ + "))", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
            rx.Insert(2, new System.Text.RegularExpressions.Regex(@"\p{Lu}\p{L}+( \p{Lu}\p{L}+)?['’](n?[ıiuü]n)(?= (" + CIHAZ + "))", System.Text.RegularExpressions.RegexOptions.IgnoreCase)); maske = rx;
        }
        static string Maskele(string s) { var m = maske; if (m == null || string.IsNullOrEmpty(s)) return s; foreach (var r in m) s = r.Replace(s, "(" + GIZ + ")"); return s; }
        // Gizli işaretli hücrenin rapordaki hâli
        static string HucreMetni(Hucre x, bool gizle) { return gizle && x.G && x.M != "" ? x.GM ?? GIZ : x.M; }
        static bool HucreGizli(Hucre x, bool gizle) { return gizle && x.G && x.M != "" && x.GM == null; }
        static string C(double d) { return d.ToString("0.##", CultureInfo.InvariantCulture); }
        static string Sinif(Durum d) { return d == Durum.Iyi ? "iyi" : d == Durum.Uyari ? "uyari" : d == Durum.Kotu ? "kotu" : d == Durum.Bilgi ? "bilgi" : ""; }
        static string Isaret(Durum d) { return d == Durum.Iyi ? "✓ " : d == Durum.Uyari ? "! " : d == Durum.Kotu ? "✕ " : ""; }

        public static IEnumerable<Bolum> Secilen(bool gecmis, bool gizle) { return Bolumler.L.Where(b => b.Oku != null && b.Kod != "kayitlar" && !(gizle && b.Kod == "yavas") && (gecmis || b.Grup != "Geçmiş") && !(gizle && b.Kod == "dosya") && !(b.Kod == "karakutu" && !Kayitci.Var("karakutu")) && !(b.Kod == "sure" && !Kayitci.Var("sure"))); }

        // Üretilen dosyanın özeti: "kopyala" düğmesi ve metin raporunun başı
        public static string KisaOzet()
        {
            var s = Veri.Sis.D; var c = Veri.Cpu.D; var r = Veri.Ram.D; var b = new StringBuilder();
            b.AppendLine((s.Uretici + " " + s.Model).Trim() + (s.Tur != "" ? " (" + s.Tur + ")" : "")); b.AppendLine("Windows: " + Saglik.WindowsAdi() + ", " + (Environment.Is64BitOperatingSystem ? "64 bit" : "32 bit"));
            b.AppendLine("İşlemci: " + Donanim.CpuKisa(c.Ad) + ", " + c.Cekirdek + " çekirdek / " + c.Is + " iş parçacığı"); b.AppendLine("RAM: " + Y.Boyut(r.Toplam) + (r.L.Count > 0 ? " " + r.L[0].Tur + ", " + r.L.Count + " modül" + (r.Yuva > r.L.Count ? ", " + (r.Yuva - r.L.Count) + " boş yuva" : "") : ""));
            foreach (var g in Veri.Gpu.D) b.AppendLine("Ekran kartı: " + g.Ad + (g.Vram > 0 && !g.Dahili ? ", " + Y.Boyut(g.Vram) : "")); foreach (var d in Veri.Disk.D.Where(x => x.Veriyolu != "USB" && x.Veriyolu != "SD kart")) b.AppendLine("Disk: " + Y.SatisBoyut(d.Boyut) + " " + d.Tur + ", " + d.Model);
            foreach (var e in Veri.Ekran.D.Where(x => x.Var)) b.AppendLine("Ekran: " + (e.Marka + " " + (e.Inc > 0 ? e.Inc.ToString("0.#", Y.TR) + " inç " : "") + (e.W > 0 ? e.W + "×" + e.H : "")).Trim());
            var bt = Veri.Bat.D; b.AppendLine("Batarya: " + (bt.L.Count == 0 ? "yok / algılanmıyor" : string.Join("; ", bt.L.Select(x => x.Saglik >= 0 ? "sağlık %" + (x.Saglik * 100).ToString("0") + (x.Dongu > 0 ? ", " + x.Dongu + " döngü" : "") : "var").ToArray()))); return b.ToString().TrimEnd();
        }

        public static string Metin(bool gizle, bool gecmis, Action<string> adim = null) { lock (kilit) { MaskeKur(gizle); try { return Maskele(MetinYaz(gizle, gecmis, adim)); } finally { maske = null; } } }
        static string MetinYaz(bool gizle, bool gecmis, Action<string> adim)
        {
            var b = new StringBuilder(); b.AppendLine("PC RÖNTGENİ RAPORU   " + Y.Tarih(DateTime.Now)); b.AppendLine(new string('=', 60)); b.AppendLine(KisaOzet());
            foreach (var bo in Secilen(gecmis, gizle))
            {
                if (adim != null) adim(bo.Ad); b.AppendLine(); b.AppendLine(bo.Ad.ToUpper(Y.TR)); b.AppendLine(new string('-', 60));
                foreach (var o in bo.Getir())
                {
                    var k = o as Kart; var t = o as Tablo;
                    if (k != null) { b.AppendLine("[" + k.Baslik + (string.IsNullOrEmpty(k.Alt) ? "" : " | " + k.Alt) + "]"); if (k.Oran >= 0) b.AppendLine("  " + k.OranYazi); foreach (var s in k.S) b.AppendLine("  " + Isaret(s.D) + s.Ad + ": " + (gizle && s.Gizli ? GIZ : s.Deger)); }
                    else if (t != null) { b.AppendLine("[" + t.Baslik + "]"); if (t.Satirlar.Count == 0) b.AppendLine("  " + t.Bos); foreach (var r in t.Satirlar.Take(500)) b.AppendLine("  " + string.Join(" | ", r.Select(x => (x.M != "" && !HucreGizli(x, gizle) ? Isaret(x.D) : "") + HucreMetni(x, gizle)).ToArray())); if (t.Satirlar.Count > 500) b.AppendLine("  ... " + (t.Satirlar.Count - 500) + " satır daha"); }
                }
            }
            return b.ToString();
        }

        public static string Csv(Tablo t, bool gizle = false)
        {
            // Excel formül olarak yorumlamasın: = + - @ ve sekme / satır başıyla başlayan hücreler metne çevrilir
            Func<string, string> q = s => { s = s ?? ""; if (s.Length > 0 && "=+-@\t\r".IndexOf(s[0]) >= 0) s = "'" + s; return "\"" + s.Replace("\"", "\"\"") + "\""; };
            var b = new StringBuilder(); b.AppendLine(string.Join(";", t.Kolon.Select(q).ToArray())); foreach (var r in t.Satirlar) b.AppendLine(string.Join(";", r.Select(x => q(HucreMetni(x, gizle))).ToArray())); return b.ToString();
        }

        static void GrafikYaz(StringBuilder b, Grafik g)
        {
            b.Append("<figure><figcaption><b>" + H(g.Baslik) + "</b> " + H(g.Aciklama) + "</figcaption>"); const double W = 960, Hh = 180, sol = 36;
            if (g.Tur == "serit")
            {
                int n = g.Gun; double sh = 13; b.Append("<svg viewBox='0 0 " + W + " " + C(n * sh + 22) + "' role='img' aria-label='" + H(g.Baslik) + "'>"); double gen = W - 60;
                for (int s = 0; s <= 24; s += 3) b.Append("<line class='iz' x1='" + C(60 + gen * s / 24) + "' x2='" + C(60 + gen * s / 24) + "' y1='0' y2='" + C(n * sh) + "'/><text x='" + C(60 + gen * s / 24) + "' y='" + C(n * sh + 15) + "' text-anchor='middle'>" + s.ToString("00") + "</text>");
                for (int i = 0; i < n; i++)
                {
                    var d = DateTime.Today.AddDays(-i); if (i % 2 == 0) b.Append("<text x='52' y='" + C(i * sh + 10) + "' text-anchor='end'>" + d.ToString("dd.MM") + "</text>");
                    foreach (var a in g.Araliklar) { var x1 = a.Bas > d ? a.Bas : d; var x2 = a.Son < d.AddDays(1) ? a.Son : d.AddDays(1); if (x2 <= x1) continue; b.Append("<rect class='cb' x='" + C(60 + gen * (x1 - d).TotalDays) + "' y='" + C(i * sh + 2) + "' width='" + C(Math.Max(1.5, gen * (x2 - x1).TotalDays)) + "' height='9' rx='2'><title>" + H(a.Ipucu) + "</title></rect>"); }
                }
                b.Append("</svg></figure>"); return;
            }
            double en = Math.Max(g.EnAzUst, g.Deger.DefaultIfEmpty(0).Max()); if (en <= 0) en = 1; double ust = Grafikler.GuzelUst(en, g.Birim); int k = g.Deger.Count; double ad = (W - sol) / Math.Max(1, k); b.Append("<svg viewBox='0 0 " + W + " " + (Hh + 24) + "' role='img' aria-label='" + H(g.Baslik) + "'>");
            for (int i = 0; i <= 2; i++) { double y = Hh - (Hh - 12) * i / 2; b.Append("<line class='iz' x1='" + sol + "' x2='" + W + "' y1='" + C(y) + "' y2='" + C(y) + "'/><text x='" + (sol - 6) + "' y='" + C(y + 4) + "' text-anchor='end'>" + (ust * i / 2).ToString("0.#", Y.TR) + "</text>"); }
            if (g.Tur == "cizgi") { var p = new StringBuilder(); for (int i = 0; i < k; i++) p.Append((i == 0 ? "M" : "L") + C(sol + ad * (i + .5)) + " " + C(Hh - (Hh - 12) * g.Deger[i] / ust)); b.Append("<path class='cz' d='" + p + "'/>"); }
            for (int i = 0; i < k; i++)
            {
                double h = (Hh - 12) * g.Deger[i] / ust; string ip = i < g.Ipucu.Count ? g.Ipucu[i] : g.Etiket[i] + ": " + g.Deger[i] + g.Birim; if (g.Tur == "cizgi") b.Append("<circle class='nk' cx='" + C(sol + ad * (i + .5)) + "' cy='" + C(Hh - h) + "' r='4'><title>" + H(ip) + "</title></circle>"); else if (h > 0) { double bw = Math.Min(24, ad - 2); b.Append("<rect class='cb' x='" + C(sol + ad * i + (ad - bw) / 2) + "' y='" + C(Hh - h) + "' width='" + C(bw) + "' height='" + C(h) + "' rx='2'><title>" + H(ip) + "</title></rect>"); }
                if (i % Math.Max(1, k / 10) == 0) b.Append("<text x='" + C(sol + ad * (i + .5)) + "' y='" + (Hh + 17) + "' text-anchor='middle'>" + H(g.Etiket[i]) + "</text>");
            }
            b.Append("</svg></figure>");
        }

        const string CSS = @":root{--z:#edf0f3;--y:#fff;--m:#17202a;--i:#5b6875;--c:#dce2e8;--v:#2370cd;--iyi:#0b7a24;--uy:#8a5a00;--ko:#b4262a}
@media(prefers-color-scheme:dark){:root{--z:#0c1116;--y:#141b22;--m:#e6edf3;--i:#93a1ae;--c:#26313b;--v:#338ced;--iyi:#53c556;--uy:#f0b440;--ko:#f07a78}}
*{box-sizing:border-box}body{margin:0;background:var(--z);color:var(--m);font:15px/1.5 'Segoe UI',system-ui,sans-serif}
header{background:#0a1118;color:#dcebf2;padding:28px 32px}header h1{margin:0 0 4px;font:600 26px Bahnschrift,'Segoe UI',sans-serif}header pre{margin:14px 0 0;font:14px/1.6 'Segoe UI',sans-serif;color:#b9d3df;white-space:pre-wrap}
.duz{display:grid;grid-template-columns:210px minmax(0,1fr);gap:28px;max-width:1280px;margin:0 auto;padding:24px 32px}nav{position:sticky;top:16px;align-self:start;display:flex;flex-direction:column;gap:2px}nav a{color:var(--i);text-decoration:none;padding:4px 8px;border-radius:5px}nav a:hover{background:var(--y);color:var(--m)}
section{margin-bottom:40px;scroll-margin-top:12px}h2{font:600 21px Bahnschrift,'Segoe UI',sans-serif;margin:0 0 2px}.ac{color:var(--i);margin:0 0 14px}
.kartlar{display:grid;grid-template-columns:repeat(auto-fill,minmax(340px,1fr));gap:14px;margin-bottom:14px}.kart{background:var(--y);border:1px solid var(--c);border-radius:8px;padding:14px 16px}.kart h3{margin:0;font-size:16px}.kart small{color:var(--i)}
dl{display:grid;grid-template-columns:minmax(110px,42%) 1fr;gap:5px 12px;margin:10px 0 0}dt{color:var(--i)}dd{margin:0;overflow-wrap:anywhere}.olc{height:8px;border-radius:4px;background:var(--c);margin:10px 0 4px;overflow:hidden}.olc i{display:block;height:100%;background:var(--v)}
.iyi{color:var(--iyi)}.uyari{color:var(--uy)}.kotu{color:var(--ko)}.giz{color:var(--i);font-style:italic}
.tablo{background:var(--y);border:1px solid var(--c);border-radius:8px;margin-bottom:14px;overflow:auto;max-height:560px}.tablo h3{margin:0;padding:12px 16px 2px;font-size:16px}.tablo p{margin:0;padding:0 16px 10px;color:var(--i)}table{border-collapse:collapse;width:100%;font-size:13.5px}th{position:sticky;top:0;background:var(--y);text-align:left;color:var(--i);font-weight:600;box-shadow:0 1px var(--c)}th,td{padding:6px 16px;vertical-align:top}tr+tr td{border-top:1px solid var(--c)}
figure{background:var(--y);border:1px solid var(--c);border-radius:8px;margin:0 0 14px;padding:14px 16px}figcaption{color:var(--i);margin-bottom:8px}figcaption b{color:var(--m)}svg{width:100%;height:auto;font:11px 'Segoe UI',sans-serif}svg text{fill:var(--i)}.iz{stroke:var(--c)}.cb,.nk{fill:var(--v)}.cz{fill:none;stroke:var(--v);stroke-width:2}
@media(max-width:820px){.duz{grid-template-columns:1fr;padding:16px}nav{position:static;flex-flow:row wrap}.kartlar{grid-template-columns:1fr}}
@media print{:root{--z:#fff;--y:#fff;--m:#000;--i:#444;--c:#aaa;--v:#2a62a8;--iyi:#0b6a1f;--uy:#7a4f00;--ko:#a01c20}body{background:#fff;color:#000;font-size:12.5px}header{background:#fff;color:#000;border-bottom:2px solid #000;padding:0 0 12px}header pre{color:#222}nav{display:none}.duz{display:block;padding:12px 0}.tablo{max-height:none;overflow:visible}th{position:static}section{break-inside:auto}.kart,figure{break-inside:avoid}.olc{border:1px solid #888}.olc i{background:#555}}";

        public static string Html(bool gizle, bool gecmis, Action<string> adim = null) { lock (kilit) { MaskeKur(gizle); try { return HtmlYaz(gizle, gecmis, adim); } finally { maske = null; } } }
        static string HtmlYaz(bool gizle, bool gecmis, Action<string> adim)
        {
            var b = new StringBuilder(); string pc = gizle ? "" : Environment.MachineName + ", "; b.Append("<!DOCTYPE html><html lang='tr'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'><title>PC Röntgeni raporu</title><style>" + CSS + "</style></head><body>");
            b.Append("<header><h1>PC Röntgeni raporu</h1>" + H(pc) + Y.Tarih(DateTime.Now) + (gizle ? ", kişisel bilgiler gizlendi" : "") + "<pre>" + H(KisaOzet()) + "</pre></header><div class='duz'><nav>"); var sec = Secilen(gecmis, gizle).ToList(); foreach (var bo in sec) b.Append("<a href='#" + bo.Kod + "'>" + H(bo.Ad) + "</a>"); b.Append("</nav><main>");
            foreach (var bo in sec)
            {
                if (adim != null) adim(bo.Ad); b.Append("<section id='" + bo.Kod + "'><h2>" + H(bo.Ad) + "</h2><p class='ac'>" + H(bo.Aciklama) + "</p>"); bool acik = false; Action kapat = () => { if (acik) { b.Append("</div>"); acik = false; } };
                foreach (var o in bo.Getir())
                {
                    var k = o as Kart; var t = o as Tablo; var g = o as Grafik; var n = o as Not;
                    if (k != null)
                    {
                        if (!acik) { b.Append("<div class='kartlar'>"); acik = true; } KartYaz(b, k, gizle);
                    }
                    else { kapat(); }
                    if (n != null && string.IsNullOrEmpty(n.Eylem)) b.Append("<p class='" + Sinif(n.D) + "'>" + H(Isaret(n.D) + n.Metin) + "</p>"); if (g != null) GrafikYaz(b, g);
                    if (t != null) TabloYaz(b, t, gizle, 1500);
                }
                kapat(); b.Append("</section>");
            }
            b.Append("</main></div></body></html>"); return b.ToString();
        }
        static void TabloYaz(StringBuilder b, Tablo t, bool gizle, int enCok)
        {
            b.Append("<div class='tablo'><h3>" + H(t.Baslik) + "</h3><p>" + H(t.Satirlar.Count == 0 ? t.Bos : t.Aciklama) + "</p>"); if (t.Satirlar.Count > 0) { b.Append("<table><thead><tr>"); foreach (string x in t.Kolon) b.Append("<th>" + H(x) + "</th>"); b.Append("</tr></thead><tbody>"); foreach (var r in t.Satirlar.Take(enCok)) { b.Append("<tr>"); foreach (var x in r) { bool gz = HucreGizli(x, gizle); b.Append("<td class='" + (gz ? "giz" : Sinif(x.D)) + "'>" + (gz ? GIZ : H((x.M != "" ? Isaret(x.D) : "") + HucreMetni(x, gizle))) + "</td>"); } b.Append("</tr>"); } b.Append("</tbody></table>"); if (t.Satirlar.Count > enCok) b.Append("<p>İlk " + enCok.ToString("N0", Y.TR) + " satır gösteriliyor, toplam " + t.Satirlar.Count.ToString("N0", Y.TR) + ".</p>"); } b.Append("</div>");
        }
        static void KartYaz(StringBuilder b, Kart k, bool gizle)
        {
            b.Append("<div class='kart'><h3>" + H(k.Baslik) + "</h3>" + (string.IsNullOrEmpty(k.Alt) ? "" : "<small>" + H(k.Alt) + "</small>")); if (k.Oran >= 0) b.Append("<div class='olc'><i style='width:" + C(k.Oran * 100) + "%'></i></div><small>" + H(k.OranYazi) + "</small>"); b.Append("<dl>");
            foreach (var s in k.S) b.Append("<dt>" + H(s.Ad) + "</dt><dd class='" + (gizle && s.Gizli ? "giz" : Sinif(s.D)) + "'>" + (gizle && s.Gizli ? GIZ : H(Isaret(s.D) + s.Deger)) + "</dd>"); b.Append("</dl></div>");
        }

        // ------------------------------------------------------------ satış / servis raporu
        // Bilgisayarı satarken ya da servise verirken: yalnız parçalar, sağlıkları ve yükseltme bilgisi; tek sayfada yazdırılabilir
        public static string Servis(bool gizle, bool kullanilmaz, Action<string> adim = null) { lock (kilit) { MaskeKur(gizle); try { return ServisYaz(gizle, adim); } finally { maske = null; } } }
        static string ServisYaz(bool gizle, Action<string> adim)
        {
            var b = new StringBuilder(); b.Append("<!DOCTYPE html><html lang='tr'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'><title>Bilgisayar durum raporu</title><style>" + CSS + " .duz{display:block;max-width:1000px} .ozet{background:var(--y);border:1px solid var(--c);border-radius:8px;padding:14px 18px;margin-bottom:14px}.ozet li{margin:3px 0}</style></head><body>");
            b.Append("<header><h1>Bilgisayar durum raporu</h1>" + H(Y.Tarih(DateTime.Now)) + " · PC Röntgeni " + H(Y.Surum) + (gizle ? " · seri numaraları ve kişisel bilgiler gizlendi" : "") + "<pre>" + H(KisaOzet()) + "</pre></header><div class='duz'><main>");
            if (!Y.Yonetici) b.Append("<p class='uyari'>! Disk çalışma saati ve kalan ömür yönetici izni olmadan okunamayabilir. Programı yönetici olarak açıp raporu yeniden alırsanız daha eksiksiz olur.</p>");
            // kısa yükseltme ve aşınma özeti
            var o = new List<string>(); var r = Veri.Ram.D;
            if (r.Lehimli) o.Add("Bellek anakarta lehimli; yükseltilemez.");
            else if (r.L.Count > 0) { var m = r.L[0]; int bos = Math.Max(0, r.Yuva - r.L.Count); o.Add("Bellek: " + Y.Boyut(r.Toplam) + ", " + r.L.Count + " modül" + (bos > 0 ? ", " + bos + " boş yuva" : ", boş yuva yok") + (r.EnCok > 0 ? ", anakartın bildirdiği üst sınır " + Y.Boyut(r.EnCok) : "") + ". Eklenecek modül: " + (m.Tur + " " + m.Bicim).Trim() + (m.Hiz > 0 ? ", " + m.Hiz.ToString("0") + " MT/s" : "") + "."); }
            foreach (var d in Veri.Disk.D.Where(x => x.Veriyolu != "USB" && x.Veriyolu != "SD kart" && x.Tur != "Sanal disk")) { var p = new List<string>(); if (d.Omur.HasValue) p.Add("kalan ömür %" + d.Omur); if (d.Saat.HasValue) p.Add(d.Saat.Value.ToString("N0", Y.TR) + " saat çalışmış"); if (d.Yazilan.HasValue) p.Add(Y.SatisBoyut(d.Yazilan.Value) + " yazılmış"); if (d.AniKapanma.HasValue) p.Add(d.AniKapanma.Value.ToString("N0", Y.TR) + " ani güç kaybı"); o.Add("Disk: " + Y.SatisBoyut(d.Boyut) + " " + d.Tur + " " + d.Model + " — " + (d.D == Durum.Kotu ? "sorunlu" : d.D == Durum.Uyari ? "dikkat" : d.D == Durum.Iyi ? "sağlam" : "sağlık okunamadı") + (p.Count > 0 ? ", " + string.Join(", ", p.ToArray()) : "") + "."); }
            foreach (var p in Veri.Bat.D.L) o.Add("Batarya: " + (p.Saglik >= 0 ? "sağlık %" + (p.Saglik * 100).ToString("0") : "sağlık bildirilmiyor") + (p.Dongu > 0 ? ", " + p.Dongu.ToString("N0", Y.TR) + " şarj döngüsü" : "") + (p.Uretim.HasValue ? ", üretim " + p.Uretim.Value.ToString("MM.yyyy") : "") + ".");
            var gu = Veri.Guc.Hazir; if (gu != null) o.Add("Son 90 günde mavi ekran: " + gu.MaviEkran90 + ", son 30 günde beklenmedik kapanma: " + gu.Beklenmedik30 + ".");
            int sorunlu = Veri.Aygit.D.Count(x => x.Var && x.Sorun != 0 && x.Sorun != 22 && x.Sorun != 45); o.Add(sorunlu == 0 ? "Aygıt yöneticisinde sorunlu parça yok." : "Aygıt yöneticisinde " + sorunlu + " sorunlu parça var.");
            b.Append("<section><h2>Özet</h2><ul class='ozet'>"); foreach (string x in o) b.Append("<li>" + H(x) + "</li>"); b.Append("</ul></section>");
            // bölümlerden seçilmiş içerik: kod, kart dışını da alsın mı
            foreach (var x in new[] { Tuple.Create("saglik", false), Tuple.Create("cpu", false), Tuple.Create("ram", true), Tuple.Create("disk", true), Tuple.Create("batarya", false), Tuple.Create("ekran", false), Tuple.Create("anakart", false), Tuple.Create("windows", false) })
            {
                var bo = Bolumler.Bul(x.Item1); if (adim != null) adim(bo.Ad); List<object> ic; try { ic = x.Item1 == "saglik" ? Saglik.Kartlar(Saglik.Bulgular.D.Where(Saglik.Donanimsal)) : bo.Getir(); } catch { continue; }
                b.Append("<section><h2>" + H(bo.Ad) + "</h2><div class='kartlar'>"); foreach (var k in ic.OfType<Kart>().Where(k => !(x.Item1 == "cpu" && k.Baslik == "Isı bölgeleri"))) KartYaz(b, k, gizle); b.Append("</div>");
                if (x.Item2) { foreach (var n in ic.OfType<Not>().Where(n => string.IsNullOrEmpty(n.Eylem))) b.Append("<p class='" + Sinif(n.D) + "'>" + H(Isaret(n.D) + n.Metin) + "</p>"); foreach (var t in ic.OfType<Tablo>()) TabloYaz(b, t, gizle, 60); }
                if (x.Item1 == "batarya") foreach (var g in ic.OfType<Grafik>()) GrafikYaz(b, g);
                b.Append("</section>");
            }
            b.Append("<p class='ac'>Bu rapor bilgisayarın kendi bildirdiği değerlerden hazırlandı. Disk ve batarya değerleri üreticiye göre farklı ölçülebilir; ekran, klavye ve hoparlör gibi parçaları Testler sayfasından ayrıca deneyin.</p></main></div></body></html>"); return b.ToString();
        }
    }
}
