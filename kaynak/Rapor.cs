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
        static void MaskeKur(bool ac)
        {
            maske = null; if (!ac) return; var l = new List<string> { Environment.UserName, Environment.MachineName, Y.RegS(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "RegisteredOwner"), Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)) };
            foreach (string s in l.ToList()) l.AddRange(s.Split(' ', '.', '_', '-', '@').Where(x => x.Length >= 3 && !new[] { "DESKTOP", "LAPTOP", "WINDOWS", "USER", "USERS", "ADMIN", "ADMINISTRATOR", "KULLANICI", "HOME", "OFFICE", "TEST", "INTEL", "LENOVO", "ASUS", "ACER", "DELL", "CASPER", "MONSTER", "MICROSOFT", "SAMSUNG", "PC1", "PC2" }.Contains(x.ToUpperInvariant())));
            try { var w = Donanim.Wifi(); if (w != null) l.Add(w.Ad); } catch { } try { l.AddRange(Olay.Oku("Microsoft-Windows-NetworkProfile/Operational", "*[System[EventID=10000]]", 4000).Select(x => x.V("Name")).Distinct()); } catch { }
            var r = l.Where(x => x != null && x.Trim().Length >= 3 && !new[] { "Windows User", "Kullanıcı", "Network", "Ethernet", "Admin", "User" }.Contains(x, StringComparer.OrdinalIgnoreCase)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(x => x.Length).Select(x => new System.Text.RegularExpressions.Regex(@"(?<![\p{L}\p{N}])" + System.Text.RegularExpressions.Regex.Escape(x) + @"(?![\p{L}\p{N}])", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant)).ToList();
            r.Insert(0, new System.Text.RegularExpressions.Regex(@"[^<>|\[\]:\r\n]{1,40}? adlı kişi(ye ait|nin)(?= )")); r.Insert(1, new System.Text.RegularExpressions.Regex(@"\p{L}+( \p{L}+)?['’]s(?= (iPhone|iPad|Galaxy|AirPods|Watch|Tab|S\d|A\d|Redmi|Phone|Buds))")); maske = r;
        }
        static string Maskele(string s) { var m = maske; if (m == null || string.IsNullOrEmpty(s)) return s; foreach (var r in m) s = r.Replace(s, "(" + GIZ + ")"); return s; }
        static string C(double d) { return d.ToString("0.##", CultureInfo.InvariantCulture); }
        static string Sinif(Durum d) { return d == Durum.Iyi ? "iyi" : d == Durum.Uyari ? "uyari" : d == Durum.Kotu ? "kotu" : d == Durum.Bilgi ? "bilgi" : ""; }
        static string Isaret(Durum d) { return d == Durum.Iyi ? "✓ " : d == Durum.Uyari ? "! " : d == Durum.Kotu ? "✕ " : ""; }

        public static IEnumerable<Bolum> Secilen(bool gecmis, bool gizle) { return Bolumler.L.Where(b => b.Oku != null && (gecmis || b.Grup != "Geçmiş") && !(gizle && b.Kod == "dosya") && !(b.Kod == "karakutu" && !Kayitci.Var("karakutu")) && !(b.Kod == "sure" && !Kayitci.Var("sure"))); }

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
                    else if (t != null) { b.AppendLine("[" + t.Baslik + "]"); if (t.Satirlar.Count == 0) b.AppendLine("  " + t.Bos); foreach (var r in t.Satirlar.Take(500)) b.AppendLine("  " + string.Join(" | ", r.Select(x => gizle && x.G && x.M != "" ? GIZ : x.M).ToArray())); if (t.Satirlar.Count > 500) b.AppendLine("  ... " + (t.Satirlar.Count - 500) + " satır daha"); }
                }
            }
            return b.ToString();
        }

        public static string Csv(Tablo t, bool gizle = false)
        {
            Func<string, string> q = s => { s = s ?? ""; if (s.Length > 0 && "=+-@".IndexOf(s[0]) >= 0) s = "'" + s; return "\"" + s.Replace("\"", "\"\"") + "\""; };
            var b = new StringBuilder(); b.AppendLine(string.Join(";", t.Kolon.Select(q).ToArray())); foreach (var r in t.Satirlar) b.AppendLine(string.Join(";", r.Select(x => q(gizle && x.G && x.M != "" ? GIZ : x.M)).ToArray())); return b.ToString();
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
@media(max-width:820px){.duz{grid-template-columns:1fr;padding:16px}nav{position:static;flex-flow:row wrap}.kartlar{grid-template-columns:1fr}}@media print{nav{display:none}.duz{display:block}.tablo{max-height:none;overflow:visible}section{break-inside:auto}}";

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
                        if (!acik) { b.Append("<div class='kartlar'>"); acik = true; } b.Append("<div class='kart'><h3>" + H(k.Baslik) + "</h3>" + (string.IsNullOrEmpty(k.Alt) ? "" : "<small>" + H(k.Alt) + "</small>")); if (k.Oran >= 0) b.Append("<div class='olc'><i style='width:" + C(k.Oran * 100) + "%'></i></div><small>" + H(k.OranYazi) + "</small>"); b.Append("<dl>");
                        foreach (var s in k.S) b.Append("<dt>" + H(s.Ad) + "</dt><dd class='" + (gizle && s.Gizli ? "giz" : Sinif(s.D)) + "'>" + (gizle && s.Gizli ? GIZ : H(Isaret(s.D) + s.Deger)) + "</dd>"); b.Append("</dl></div>");
                    }
                    else { kapat(); }
                    if (n != null && string.IsNullOrEmpty(n.Eylem)) b.Append("<p class='" + Sinif(n.D) + "'>" + H(n.Metin) + "</p>"); if (g != null) GrafikYaz(b, g);
                    if (t != null)
                    {
                        b.Append("<div class='tablo'><h3>" + H(t.Baslik) + "</h3><p>" + H(t.Satirlar.Count == 0 ? t.Bos : t.Aciklama) + "</p>"); if (t.Satirlar.Count > 0) { b.Append("<table><thead><tr>"); foreach (string x in t.Kolon) b.Append("<th>" + H(x) + "</th>"); b.Append("</tr></thead><tbody>"); foreach (var r in t.Satirlar.Take(1500)) { b.Append("<tr>"); foreach (var x in r) b.Append("<td class='" + (gizle && x.G && x.M != "" ? "giz" : Sinif(x.D)) + "'>" + (gizle && x.G && x.M != "" ? GIZ : H(x.M)) + "</td>"); b.Append("</tr>"); } b.Append("</tbody></table>"); if (t.Satirlar.Count > 1500) b.Append("<p>İlk 1.500 satır gösteriliyor, toplam " + t.Satirlar.Count.ToString("N0", Y.TR) + ".</p>"); } b.Append("</div>");
                    }
                }
                kapat(); b.Append("</section>");
            }
            b.Append("</main></div></body></html>"); return b.ToString();
        }
    }
}
