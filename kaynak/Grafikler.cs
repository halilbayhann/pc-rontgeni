// Çizimler: çubuk / çizgi / saat şeridi grafikleri, canlı çizgi ve röntgen filmi
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PCRontgeni
{
    static class Grafikler
    {
        public static double GuzelUst(double e, string birim = "") { if (e <= 0) return 1; if (birim == " sa" && e > 12 && e <= 24) return 24; if (birim == " dk" && e > 40 && e <= 60) return 60; double p = Math.Pow(10, Math.Floor(Math.Log10(e))); foreach (double k in new[] { 1, 2, 2.5, 4, 5, 8, 10 }) if (k * p >= e * 0.9999) return k * p; return 10 * p; }
        public static readonly Typeface Normal = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        public static readonly Typeface Kalin = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        public static readonly Typeface Teknik = new Typeface(new FontFamily("Bahnschrift, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        public static FormattedText Yazi(string s, double boy, Brush b, Typeface t = null, double en = 0)
        {
            var f = new FormattedText(s ?? "", Y.TR, FlowDirection.LeftToRight, t ?? Normal, boy, b); if (en > 0) { f.MaxTextWidth = en; f.MaxLineCount = 1; f.Trimming = TextTrimming.CharacterEllipsis; } return f;
        }
        public static Brush Firca(FrameworkElement e, string ad) { return e.TryFindResource(ad) as Brush ?? Brushes.Gray; }
        public static Pen Kalem(Brush b, double k) { var p = new Pen(b, k); p.Freeze(); return p; }
    }

    abstract class CizimTaban : FrameworkElement
    {
        protected Point? Fare;
        protected CizimTaban() { SnapsToDevicePixels = true; Arayuz.TemaDegisti += TemaYenile; Unloaded += (s, e) => Arayuz.TemaDegisti -= TemaYenile; Loaded += (s, e) => { Arayuz.TemaDegisti -= TemaYenile; Arayuz.TemaDegisti += TemaYenile; }; }
        void TemaYenile() { InvalidateVisual(); }
        protected override void OnMouseMove(MouseEventArgs e) { Fare = e.GetPosition(this); InvalidateVisual(); }
        protected override void OnMouseLeave(MouseEventArgs e) { Fare = null; InvalidateVisual(); }
        protected Brush F(string ad) { return Grafikler.Firca(this, ad); }
        protected void Ipucu(DrawingContext d, string s, double x, double y)
        {
            var t = Grafikler.Yazi(s, 12.5, F("Yazi")); double w = t.Width + 18, h = t.Height + 10; x = Math.Max(0, Math.Min(ActualWidth - w, x - w / 2)); y = Math.Max(0, y - h - 8);
            d.DrawRoundedRectangle(F("Yuzey"), Grafikler.Kalem(F("Ikincil"), 1), new Rect(x, y, w, h), 5, 5); d.DrawText(t, new Point(x + 9, y + 5));
        }
    }

    class GrafikCizim : CizimTaban
    {
        readonly Grafik g;
        public GrafikCizim(Grafik g) { this.g = g; Height = g.Tur == "serit" ? g.Gun * 13 + 24 : 210; System.Windows.Automation.AutomationProperties.SetName(this, g.Baslik); }
        protected override void OnRender(DrawingContext d)
        {
            double W = ActualWidth, H = ActualHeight; if (W < 60) return; d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, W, H)); var iz = Grafikler.Kalem(F("Cizgi"), 1); var ik = F("Ikincil"); var seri = F("Seri1"); string ip = null; double ix = 0, iy = 0;
            if (g.Tur == "serit")
            {
                double sol = 52, gen = W - sol - 16, sh = 13;
                for (int s = 0; s <= 24; s += 3) { double x = Math.Round(sol + gen * s / 24) + .5; d.DrawLine(iz, new Point(x, 0), new Point(x, g.Gun * sh)); var t = Grafikler.Yazi(s.ToString("00"), 11, ik); d.DrawText(t, new Point(x - t.Width / 2, g.Gun * sh + 4)); }
                for (int i = 0; i < g.Gun; i++)
                {
                    var gun = DateTime.Today.AddDays(-i); double y = i * sh; if (i % 2 == 0) { var t = Grafikler.Yazi(gun.ToString("dd.MM"), 11, ik); d.DrawText(t, new Point(sol - 8 - t.Width, y - 2)); }
                    foreach (var a in g.Araliklar)
                    {
                        var x1 = a.Bas > gun ? a.Bas : gun; var son = gun.AddDays(1); var x2 = a.Son < son ? a.Son : son; if (x2 <= x1) continue; var r = new Rect(sol + gen * (x1 - gun).TotalDays, y + 2, Math.Max(2, gen * (x2 - x1).TotalDays), 9); d.DrawRoundedRectangle(seri, null, r, 2, 2);
                        if ((a.D == Durum.Uyari || a.D == Durum.Kotu) && a.Son <= son) d.DrawRectangle(F(a.D == Durum.Kotu ? "KotuDolgu" : "Seri2"), null, new Rect(Math.Max(r.Left, r.Right - 4), y, 4, 13));
                        if (Fare.HasValue && new Rect(r.Left - 2, y, r.Width + 4, sh).Contains(Fare.Value)) { ip = a.Ipucu; ix = Fare.Value.X; iy = y; }
                    }
                }
            }
            else
            {
                int n = g.Deger.Count; if (n == 0) return; double sol = 40, alt = H - 22, ust = 8, en = Grafikler.GuzelUst(Math.Max(g.EnAzUst, g.Deger.Max()), g.Birim), ad = (W - sol) / n;
                for (int i = 0; i <= 2; i++) { double y = Math.Round(alt - (alt - ust) * i / 2) + .5; d.DrawLine(iz, new Point(sol, y), new Point(W, y)); var t = Grafikler.Yazi((en * i / 2).ToString("0.#", Y.TR), 11, ik); d.DrawText(t, new Point(sol - 8 - t.Width, y - t.Height / 2)); }
                int sec = -1; if (Fare.HasValue && Fare.Value.X >= sol) sec = Math.Min(n - 1, (int)((Fare.Value.X - sol) / ad)); int adim = Math.Max(1, (int)Math.Ceiling(58 / ad)); Func<int, double> X = i => sol + ad * (i + .5), YY = i => alt - (alt - ust) * g.Deger[i] / en;
                for (int i = n - 1; i >= 0; i -= adim) { var t = Grafikler.Yazi(g.Etiket[i], 11, ik); double x = X(i) - t.Width / 2; if (x + t.Width <= W + 2 && x > sol - 10) d.DrawText(t, new Point(x, alt + 5)); }
                if (g.Tur == "cizgi")
                {
                    var sg = new StreamGeometry(); using (var c = sg.Open()) { c.BeginFigure(new Point(X(0), YY(0)), false, false); for (int i = 1; i < n; i++) c.LineTo(new Point(X(i), YY(i)), true, true); } d.DrawGeometry(null, Grafikler.Kalem(seri, 2), sg);
                    foreach (int i in new[] { 0, n - 1 }) { d.DrawEllipse(seri, Grafikler.Kalem(F("Yuzey"), 2), new Point(X(i), YY(i)), 5, 5); var t = Grafikler.Yazi((g.Birim == "%" ? "%" + g.Deger[i].ToString("0", Y.TR) : g.Deger[i].ToString("0", Y.TR) + g.Birim), 12, F("Yazi"), Grafikler.Kalin); d.DrawText(t, new Point(Math.Min(W - t.Width, Math.Max(sol + 3, X(i) - t.Width / 2)), YY(i) < ust + 26 ? YY(i) + 9 : YY(i) - 24)); }
                    if (sec >= 0) { d.DrawLine(Grafikler.Kalem(ik, 1), new Point(X(sec), ust), new Point(X(sec), alt)); d.DrawEllipse(seri, Grafikler.Kalem(F("Yuzey"), 2), new Point(X(sec), YY(sec)), 5, 5); }
                }
                else for (int i = 0; i < n; i++)
                    {
                        double h = alt - YY(i); if (h < .5) continue; double bw = Math.Min(24, Math.Max(2, ad - 2)), r = Math.Min(Math.Min(4, bw / 2), h); var k = new Rect(X(i) - bw / 2, YY(i), bw, h); var sg = new StreamGeometry();
                        using (var c = sg.Open()) { c.BeginFigure(new Point(k.Left, k.Bottom), true, true); c.LineTo(new Point(k.Left, k.Top + r), false, false); c.ArcTo(new Point(k.Left + r, k.Top), new Size(r, r), 0, false, SweepDirection.Clockwise, false, false); c.LineTo(new Point(k.Right - r, k.Top), false, false); c.ArcTo(new Point(k.Right, k.Top + r), new Size(r, r), 0, false, SweepDirection.Clockwise, false, false); c.LineTo(new Point(k.Right, k.Bottom), false, false); }
                        if (sec >= 0 && sec != i) d.PushOpacity(.55); d.DrawGeometry(seri, null, sg); if (sec >= 0 && sec != i) d.Pop();
                    }
                if (sec >= 0) { ip = sec < g.Ipucu.Count ? g.Ipucu[sec] : g.Etiket[sec] + ": " + g.Deger[sec].ToString("0.#", Y.TR) + g.Birim; ix = X(sec); iy = YY(sec); }
            }
            if (ip != null) Ipucu(d, ip, ix, iy);
        }
    }

    // Son 60 saniyenin canlı çizgisi
    class CanliCizgi : CizimTaban
    {
        const int N = 60; readonly List<double> a = new List<double>(), b = new List<double>(); public double Tavan; public Func<double, string> Bicim = v => v.ToString("0", Y.TR); public bool Iki; public string AdA = "", AdB = "";
        public CanliCizgi() { Height = 76; }
        public void Ekle(double x, double y = 0) { a.Add(x); b.Add(y); if (a.Count > N) { a.RemoveAt(0); b.RemoveAt(0); } InvalidateVisual(); }
        protected override void OnRender(DrawingContext d)
        {
            double W = ActualWidth, H = ActualHeight; if (W < 20) return; d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, W, H)); var iz = Grafikler.Kalem(F("Cizgi"), 1); d.DrawLine(iz, new Point(0, H - .5), new Point(W, H - .5)); d.DrawLine(iz, new Point(0, Math.Round(H / 2) + .5), new Point(W, Math.Round(H / 2) + .5)); if (a.Count == 0) return;
            double en = Tavan > 0 ? Tavan : Grafikler.GuzelUst(Math.Max(1024 * 50, Math.Max(a.Max(), Iki ? b.Max() : 0))); Func<int, double> X = i => W - (a.Count - 1 - i) * W / (N - 1);
            Action<List<double>, string, bool> ciz = (l, fr, alan) =>
            {
                if (l.Count < 2) return; Func<int, Point> P = i => new Point(X(i), H - 2 - (H - 6) * Math.Min(1, l[i] / en));
                if (alan) { var sa = new StreamGeometry(); using (var c = sa.Open()) { c.BeginFigure(new Point(X(0), H), true, true); for (int i = 0; i < l.Count; i++) c.LineTo(P(i), false, false); c.LineTo(new Point(X(l.Count - 1), H), false, false); } d.PushOpacity(.12); d.DrawGeometry(F(fr), null, sa); d.Pop(); }
                var s = new StreamGeometry(); using (var c = s.Open()) { c.BeginFigure(P(0), false, false); for (int i = 1; i < l.Count; i++) c.LineTo(P(i), true, true); } d.DrawGeometry(null, Grafikler.Kalem(F(fr), 2), s);
            };
            if (Iki) ciz(b, "Seri2", false); ciz(a, "Seri1", !Iki);
            if (Fare.HasValue) { int i = a.Count - 1 - (int)Math.Round((W - Fare.Value.X) * (N - 1) / W); if (i >= 0 && i < a.Count) { d.DrawLine(Grafikler.Kalem(F("Ikincil"), 1), new Point(X(i), 0), new Point(X(i), H)); Ipucu(d, (a.Count - 1 - i) + " sn önce: " + (Iki ? AdA + " " + Bicim(a[i]) + ", " + AdB + " " + Bicim(b[i]) : Bicim(a[i])), X(i), 34); } }
        }
    }

    // ---------------------------------------------------------------- röntgen filmi
    class Film : FrameworkElement
    {
        class Parca { public string Kod, Baslik, Deger, Alt; public Rect Yer; public Point Uc; public bool Sol; public Rect Etiket; public Durum D; }
        public event Action<string> Tiklandi; readonly List<Parca> p = new List<Parca>(); string uzerinde; Olcum olcum; bool hazir;
        static SolidColorBrush B(byte a, byte r, byte g, byte b) { var x = new SolidColorBrush(Color.FromArgb(a, r, g, b)); x.Freeze(); return x; }
        static readonly Brush Isik = B(255, 214, 238, 247), Orta = B(255, 143, 180, 196), Los = B(255, 96, 130, 146), Sicak = B(255, 251, 179, 21), Kirmizi = B(255, 255, 122, 118);
        static readonly Brush Zemin = Yap(); static Brush Yap() { var g = new RadialGradientBrush { Center = new Point(.5, .52), GradientOrigin = new Point(.5, .52), RadiusX = .62, RadiusY = .9 }; g.GradientStops.Add(new GradientStop(Color.FromRgb(24, 50, 63), 0)); g.GradientStops.Add(new GradientStop(Color.FromRgb(13, 27, 36), .6)); g.GradientStops.Add(new GradientStop(Color.FromRgb(7, 14, 20), 1)); g.Freeze(); return g; }
        public Film() { Height = 430; ClipToBounds = true; System.Windows.Automation.AutomationProperties.SetName(this, "Bilgisayarın parçalarını gösteren röntgen çizimi"); }
        public void Guncelle(bool veriHazir, Olcum o) { hazir = veriHazir; if (o != null) olcum = o; InvalidateVisual(); }
        protected override void OnMouseMove(MouseEventArgs e) { var m = e.GetPosition(this); var x = p.FirstOrDefault(q => q.Etiket.Contains(m) || q.Yer.Contains(m)); string k = x == null ? null : x.Kod; Cursor = k == null ? Cursors.Arrow : Cursors.Hand; if (k != uzerinde) { uzerinde = k; InvalidateVisual(); } }
        protected override void OnMouseLeave(MouseEventArgs e) { uzerinde = null; InvalidateVisual(); }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (uzerinde != null && Tiklandi != null) Tiklandi(uzerinde); }

        static Pen K(Brush b, double k) { return Grafikler.Kalem(b, k); }
        static void Isilti(DrawingContext d, Brush dolgu, Rect r, double yc, bool parlak) { d.PushOpacity(parlak ? .30 : .13); d.DrawRoundedRectangle(null, K(Isik, parlak ? 7 : 5), r, yc, yc); d.Pop(); d.DrawRoundedRectangle(dolgu, K(parlak ? Isik : Orta, 1.4), r, yc, yc); }
        static Brush Seffaf(double o) { var x = new SolidColorBrush(Color.FromArgb((byte)(255 * Math.Max(0, Math.Min(1, o))), 190, 226, 240)); x.Freeze(); return x; }

        protected override void OnRender(DrawingContext d)
        {
            double W = ActualWidth, H = ActualHeight; if (W < 300) return; d.DrawRoundedRectangle(Zemin, null, new Rect(0, 0, W, H), 8, 8); p.Clear();
            d.DrawText(Grafikler.Yazi(Environment.MachineName, 12, Los, Grafikler.Teknik), new Point(20, 14)); var tr = Grafikler.Yazi(DateTime.Now.ToString("dd.MM.yyyy  HH:mm"), 12, Los, Grafikler.Teknik); d.DrawText(tr, new Point(W - 20 - tr.Width, 14));
            if (!hazir) { var t = Grafikler.Yazi("Parçalar okunuyor…", 18, Orta, Grafikler.Teknik); d.DrawText(t, new Point((W - t.Width) / 2, H / 2 - 12)); return; }
            var sis = Veri.Sis.D;
            double bw = Math.Min(560, Math.Max(320, W * .46)), bh = H - 96, bx = (W - bw) / 2, by = 54; var kart = new Rect(bx, by, bw, bh);
            d.PushOpacity(.10); d.DrawRoundedRectangle(null, K(Isik, 8), kart, 14, 14); d.Pop(); d.DrawRoundedRectangle(Seffaf(.035), K(Los, 1.2), kart, 14, 14); foreach (var q in new[] { new Point(bx + 14, by + 14), new Point(bx + bw - 14, by + 14), new Point(bx + 14, by + bh - 14), new Point(bx + bw - 14, by + bh - 14) }) d.DrawEllipse(null, K(Los, 1), q, 4, 4);

            var cpu = Veri.Cpu.D; var ram = Veri.Ram.D; var dis = Veri.Disk.D.Where(x => x.Veriyolu != "USB" && x.Veriyolu != "SD kart").Take(3).ToList(); var gp = Veri.Gpu.D; var bat = Veri.Bat.D; var usb = Veri.Usb.D.Where(x => x.Var && !x.Dahili && x.Tur != "USB çoklayıcı").ToList();
            double cs = 104, cx = bx + bw * .27, cy = by + bh * .40; var rc = new Rect(cx - cs / 2, cy - cs / 2, cs, cs);
            int yuva = Math.Max(1, Math.Min(8, Math.Max(ram.Yuva, ram.L.Count))); double ry = cy - 62, rh = 124, rw = yuva > 4 ? 9 : 15, rg = yuva > 4 ? 3 : yuva > 2 ? 5 : 11, rx = bx + bw * .52; var rr = new Rect(rx, ry, yuva * rw + (yuva - 1) * rg, rh);
            // yollar
            d.PushOpacity(.35); for (int i = 0; i < 7; i++) { double y = cy - 36 + i * 12; d.DrawLine(K(Los, 1), new Point(rc.Right + 6, y), new Point(rx - 6, y)); }
            double dy0 = by + bh * .40 - 62; for (int i = 0; i < 5; i++) { double x = cx - 24 + i * 12; d.DrawLine(K(Los, 1), new Point(x, rc.Bottom + 6), new Point(x, by + bh - 72)); } d.Pop();
            // işlemci: her iş parçacığı bir hücre, parlaklığı anlık yük
            bool h = uzerinde == "cpu"; for (int i = 0; i < 9; i++) { double o = rc.Left + 10 + i * 10.5; d.DrawLine(K(Los, 2), new Point(o, rc.Top - 7), new Point(o, rc.Top)); d.DrawLine(K(Los, 2), new Point(o, rc.Bottom), new Point(o, rc.Bottom + 7)); double oy = rc.Top + 10 + i * 10.5; d.DrawLine(K(Los, 2), new Point(rc.Left - 7, oy), new Point(rc.Left, oy)); d.DrawLine(K(Los, 2), new Point(rc.Right, oy), new Point(rc.Right + 7, oy)); }
            Isilti(d, Seffaf(.10), rc, 5, h); int n = Math.Max(1, cpu.Is), kol = (int)Math.Ceiling(Math.Sqrt(n)), sat = (int)Math.Ceiling(n / (double)kol); bool tum = gp.Any(x => x.Dahili); double ih = tum ? cs - 46 : cs - 24, hg = (cs - 24.0) / kol, hh = ih / sat;
            for (int i = 0; i < n; i++) { double y = olcum != null && i < olcum.Cekirdek.Length ? olcum.Cekirdek[i] / 100 : 0; d.DrawRectangle(Seffaf(.10 + .80 * y), K(Orta, .8), new Rect(rc.Left + 12 + (i % kol) * hg + 1.5, rc.Top + 12 + (i / kol) * hh + 1.5, Math.Max(1, hg - 3), Math.Max(1, hh - 3))); }
            var igpu = new Rect(rc.Left + 13.5, rc.Bottom - 30, cs - 27, 18); if (tum) d.DrawRoundedRectangle(Seffaf(uzerinde == "ekran" ? .45 : .16), K(uzerinde == "ekran" ? Isik : Orta, 1), igpu, 2, 2);
            // bellek
            h = uzerinde == "ram"; double ramO = olcum != null ? olcum.RamYuzde / 100 : 0; for (int i = 0; i < yuva; i++) { var r = new Rect(rx + i * (rw + rg), ry, rw, rh); if (i < ram.L.Count) { Isilti(d, Seffaf(.14), r, 2, h); double yk = (rh - 4) * ramO; d.DrawRectangle(Seffaf(.50), null, new Rect(r.Left + 2, r.Bottom - 2 - yk, rw - 4, yk)); for (int j = 0; j < 4; j++) d.DrawRectangle(null, K(Orta, .8), new Rect(r.Left + 3.5, r.Top + 8 + j * 28, rw - 7, 20)); } else { var pn = new Pen(h ? Isik : Los, 1) { DashStyle = new DashStyle(new double[] { 4, 4 }, 0) }; d.DrawRoundedRectangle(null, pn, r, 2, 2); } }
            // diskler
            h = uzerinde == "disk"; double dw = Math.Max(60, Math.Min(Math.Min(118, bw * .24), bx + bw - 26 - rr.Right - 16)), dh = dis.Count > 2 ? 44 : 58, dx = bx + bw - dw - 26, dy = cy - 62; var rd = new Rect(dx, dy, dw, Math.Max(1, dis.Count) * (dh + 10) - 10);
            for (int i = 0; i < dis.Count; i++)
            {
                var r = new Rect(dx, dy + i * (dh + 10), dw, dh); Isilti(d, Seffaf(.08), r, 4, h); double top = dis[i].Birimler.Sum(x => x.Boyut), dolu = dis[i].Birimler.Sum(x => x.Boyut - x.Bos), o = top > 0 ? dolu / top : 0; d.DrawRectangle(Seffaf(.36), null, new Rect(r.Left + 3, r.Top + 3, (dw - 6) * o, dh - 6));
                if (dis[i].Tur == "HDD") { d.DrawEllipse(null, K(Orta, 1), new Point(r.Left + dw * .42, r.Top + dh / 2), dh * .38, dh * .38); d.DrawEllipse(null, K(Orta, 1), new Point(r.Left + dw * .42, r.Top + dh / 2), 4, 4); } else for (int j = 0; j < 3; j++) d.DrawRectangle(null, K(Orta, .8), new Rect(r.Left + 10 + j * (dw - 20) / 3 + 2, r.Top + 12, (dw - 20) / 3 - 5, dh - 24));
            }
            // harici ekran kartı
            var hg2 = gp.FirstOrDefault(x => !x.Dahili && !x.Ad.Contains("Basic")); Rect rg2 = igpu; if (hg2 != null) { rg2 = new Rect(bx + 30, by + bh - 132, bw * .46, 48); h = uzerinde == "ekran"; Isilti(d, Seffaf(.10), rg2, 4, h); for (int i = 0; i < 2; i++) { d.DrawEllipse(null, K(Orta, 1), new Point(rg2.Left + rg2.Width * (.28 + .44 * i), rg2.Top + 24), 17, 17); d.DrawEllipse(null, K(Orta, 1), new Point(rg2.Left + rg2.Width * (.28 + .44 * i), rg2.Top + 24), 4, 4); } }
            // batarya
            h = uzerinde == "batarya"; var rb = new Rect(bx + 30, by + bh - 64, bw - 60 - 8, 42); bool pil = bat.L.Count > 0; if (pil || sis.Dizustu) { int hc = 10; double cg = (rb.Width - 6) / hc; if (pil) { Isilti(d, Seffaf(.06), rb, 5, h); d.DrawRectangle(Orta, null, new Rect(rb.Right + 1, rb.Top + 13, 6, 16)); int yz = bat.Yuzde < 0 ? 0 : bat.Yuzde; for (int i = 0; i < hc; i++) { double o = Math.Max(0, Math.Min(1, yz / 10.0 - i)); d.DrawRectangle(Seffaf(.06 + .48 * o), null, new Rect(rb.Left + 4 + i * cg, rb.Top + 5, cg - 3, rb.Height - 10)); } } else { var pn = new Pen(h ? Sicak : Los, 1.2) { DashStyle = new DashStyle(new double[] { 5, 4 }, 0) }; d.DrawRoundedRectangle(null, pn, rb, 5, 5); } }
            // USB girişleri
            h = uzerinde == "usb"; var ru = new Rect(bx - 10, by + bh * .62, 22, 70); for (int i = 0; i < 4; i++) { var r = new Rect(bx - 8, ru.Top + i * 18, 18, 12); bool d1 = i < usb.Count; if (d1) Isilti(d, Seffaf(.55), r, 2, h); else d.DrawRoundedRectangle(B(255, 13, 27, 36), K(h ? Isik : Los, 1), r, 2, 2); }
            // kablosuz
            h = uzerinde == "ag"; var rn = new Rect(bx + bw * .46, by + bh * .72 - 8, 74, 34); if (hg2 == null || rn.Left > rg2.Right) { } else rn.X = rg2.Right + 14; if (dis.Count > 2) rn.Width = 60; Isilti(d, Seffaf(.10), rn, 3, h); for (int i = 1; i <= 3; i++) { var sg = new StreamGeometry(); using (var c = sg.Open()) { double r = 5.0 * i; c.BeginFigure(new Point(rn.Left + rn.Width / 2 - r * .75, rn.Top + 25 - r * .75), false, false); c.ArcTo(new Point(rn.Left + rn.Width / 2 + r * .75, rn.Top + 25 - r * .75), new Size(r, r), 0, false, SweepDirection.Clockwise, true, false); } d.DrawGeometry(null, K(h ? Isik : Orta, 1.3), sg); }

            // etiketler
            Func<double, string> bo = v => Y.Boyut(v); var sd = dis.FirstOrDefault(); Func<string, Durum> en = k => { var b = Saglik.Bulgular.Hazir; if (b == null) return Durum.Yok; var l = b.Where(x => x.Bolum == k && x.D >= Durum.Uyari).ToList(); return l.Count == 0 ? Durum.Yok : l.Max(x => x.D); };
            Action<string, string, string, string, Rect, Point, bool> ek = (k, ba, de, al, yer, uc, sol) => p.Add(new Parca { Kod = k, Baslik = ba, Deger = de, Alt = al, Yer = yer, Uc = uc, Sol = sol, D = en(k) });
            ek("cpu", "İşlemci", Donanim.CpuKisa(cpu.Ad), cpu.Cekirdek + " çekirdek, " + (olcum != null ? "%" + olcum.Cpu.ToString("0") + " yük" : cpu.Is + " iş parçacığı"), rc, new Point(rc.Left, rc.Top + 22), true);
            var ag = hg2 ?? gp.FirstOrDefault(); if (ag != null) ek("ekran", "Ekran kartı", System.Text.RegularExpressions.Regex.Replace(ag.Ad, @"\((R|TM)\)", "").Replace("  ", " "), ag.Dahili ? "işlemcinin içinde" : ag.Vram > 0 ? bo(ag.Vram) + " VRAM" : "", rg2, new Point(rg2.Left, rg2.Top + rg2.Height / 2), true);
            ek("usb", "USB ile takılı", usb.Count == 0 ? "Takılı aygıt yok" : usb.Count == 1 ? usb[0].Ad : usb.Count + " aygıt", usb.Count > 1 ? string.Join(", ", usb.Take(2).Select(x => x.Ad).ToArray()) : usb.Count == 1 ? usb[0].Tur : "geçmişi görmek için tıklayın", ru, new Point(bx - 8, ru.Top + 6), true);
            var ek1 = Veri.Ekran.D.FirstOrDefault(x => x.Var); string ramAlt = (ram.Yuva > ram.L.Count ? (ram.Yuva - ram.L.Count) + " boş yuva" : "yuvalar dolu") + (olcum != null ? ", %" + olcum.RamYuzde.ToString("0") + " kullanımda" : ""); ek("ram", "Bellek", bo(ram.Toplam) + (ram.L.Count > 0 ? " " + ram.L[0].Tur : ""), ramAlt, rr, new Point(rr.Right, rr.Top + 10), false);
            if (sd != null) { double top = dis.Sum(x => x.Birimler.Sum(b => b.Boyut)), bos = dis.Sum(x => x.Birimler.Sum(b => b.Bos)); ek("disk", dis.Count > 1 ? dis.Count + " disk" : "Disk", string.Join(" + ", dis.Select(x => Y.SatisBoyut(x.Boyut) + " " + x.Tur.Replace("NVMe ", "")).ToArray()), top > 0 ? bo(bos) + " boş" : sd.Model, rd, new Point(rd.Right, rd.Top + Math.Min(40, rd.Height / 2)), false); }
            var wf = agAd; ek("ag", "Ağ", wf ?? "Ağ kartı", olcum != null ? "↓ " + bo(olcum.AgIndir) + "/sn" : "", rn, new Point(rn.Right, rn.Top + rn.Height / 2), false);
            if (pil || sis.Dizustu) { double sg = pil ? bat.L[0].Saglik : -1; ek("batarya", "Batarya", pil ? (bat.Yuzde >= 0 ? "%" + bat.Yuzde + " dolu" : "Takılı") : "Algılanmıyor", pil ? (sg >= 0 ? "sağlık %" + (sg * 100).ToString("0") : "") + (bat.Sarjda ? ", şarj oluyor" : "") : bat.SonKayit != null ? "son görülme " + bat.SonKayit.T.ToString("dd.MM.yyyy") : "", rb, new Point(rb.Right + (pil ? 7 : 0), rb.Top + 21), false); }
            double ke = bx - 40 - 20; foreach (bool sol in new[] { true, false })
            {
                var l = p.Where(x => x.Sol == sol).ToList(); double ara = (H - 70.0) / Math.Max(1, l.Count); for (int i = 0; i < l.Count; i++)
                {
                    var q = l[i]; double ty = 52 + ara * i + Math.Max(0, (ara - 62) / 2), lx = sol ? 20 : bx + bw + 40, le = Math.Max(60, sol ? ke : W - 20 - lx); bool u = uzerinde == q.Kod; q.Etiket = new Rect(lx - 6, ty - 6, le + 12, 70);
                    if (u) d.DrawRoundedRectangle(Seffaf(.08), null, q.Etiket, 5, 5); var b1 = Grafikler.Yazi(q.Baslik, 12, u ? Isik : Orta); d.DrawText(b1, new Point(lx, ty)); if (q.D >= Durum.Uyari) d.DrawText(Grafikler.Yazi(q.D == Durum.Kotu ? "✕ sorun" : "! dikkat", 12, q.D == Durum.Kotu ? Kirmizi : Sicak, Grafikler.Kalin), new Point(lx + b1.Width + 10, ty));
                    d.DrawText(Grafikler.Yazi(q.Deger, 17, Isik, Grafikler.Teknik, le), new Point(lx, ty + 16)); d.DrawText(Grafikler.Yazi(q.Alt, 12.5, Orta, null, le), new Point(lx, ty + 39));
                    double ly = ty + 27, bas = sol ? lx + le + 4 : lx - 8, kir = sol ? bx - 20 : bx + bw + 20; var kl = K(u ? Isik : Los, u ? 1.4 : 1); d.DrawLine(kl, new Point(bas, ly), new Point(kir, ly)); d.DrawLine(kl, new Point(kir, ly), q.Uc); d.DrawEllipse(Zemin, K(u ? Isik : Orta, 1.4), q.Uc, 3.5, 3.5);
                }
            }
        }
        public string agAd;
    }
}
