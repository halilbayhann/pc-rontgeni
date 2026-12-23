// Donanım ve hız testleri
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace PCRontgeni
{
    class TestPencere : Window
    {
        protected readonly StackPanel Ic = new StackPanel { Margin = new Thickness(24, 18, 24, 22) }; protected volatile bool Kapandi;
        protected TestPencere(string ad, string aciklama, double en)
        {
            Title = ad; Width = en; SizeToContent = SizeToContent.Height; FontFamily = new FontFamily("Segoe UI"); FontSize = 14; UseLayoutRounding = true; ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner; ResizeMode = ResizeMode.CanMinimize; MaxHeight = SystemParameters.WorkArea.Height; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            Arayuz.Rk(this, BackgroundProperty, "Zemin"); Arayuz.Rk(this, ForegroundProperty, "Yazi"); Ic.Children.Add(new TextBlock { Text = ad, FontFamily = Arayuz.Baslik, FontSize = 21, FontWeight = FontWeights.SemiBold }); if (aciklama != "") Ic.Children.Add(Arayuz.Yazi(aciklama, 14, "Ikincil", false, new Thickness(0, 2, 0, 14))); Content = new ScrollViewer { Content = Ic, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }; Closed += (s, e) => Kapandi = true; SourceInitialized += (s, e) => Arayuz.BaslikRengi(this);
            // ana penceredeki yazı boyutu burada da geçerli
            if (!(this is KlavyeTesti)) { PreviewKeyDown += (s, e) => Arayuz.OlcekTus(e); PreviewMouseWheel += (s, e) => Arayuz.OlcekTeker(e); }      // klavye testinde her tuş teste aittir
            Ic.LayoutTransform = Arayuz.Olcek; Action ol = () => { Width = Math.Min(en * Arayuz.Olcek.ScaleX, SystemParameters.WorkArea.Width); Arayuz.OlcekYazi(this); }; ol(); Arayuz.OlcekDegisti += ol; Action tb = () => Arayuz.BaslikRengi(this); Arayuz.TemaDegisti += tb; Closed += (s, e) => { Arayuz.OlcekDegisti -= ol; Arayuz.TemaDegisti -= tb; };
        }
        public void Goster(Window sahip) { Owner = sahip; Icon = sahip.Icon; Show(); }
        // Aynı testten ikinci pencere açılmasın (klavye testinde ikisi birbirinin tuşlarını keser); açıksa öne gelir
        static readonly Dictionary<Type, TestPencere> acik = new Dictionary<Type, TestPencere>();
        public static void Tek<T>(Window sahip) where T : TestPencere, new() { TestPencere w; if (acik.TryGetValue(typeof(T), out w) && !w.Kapandi) { if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal; w.Activate(); return; } w = new T(); acik[typeof(T)] = w; w.Goster(sahip); }
        protected void Ui(Action a) { Dispatcher.BeginInvoke(a, DispatcherPriority.Background); }
        protected void Arka(Action a, Action<string> bitti) { new Thread(() => { string h = null; try { a(); } catch (Exception e) { h = e.Message; } Ui(() => { if (!Kapandi) bitti(h); }); }) { IsBackground = true }.Start(); }
        protected static StackPanel Sonuc(string ad, out TextBlock deger, string alt = null) { var s = new StackPanel { Margin = new Thickness(0, 0, 26, 10), MinWidth = 120 }; s.Children.Add(Arayuz.Yazi(ad, 13, "Ikincil")); deger = new TextBlock { Text = "–", FontFamily = Arayuz.Baslik, FontSize = 22, FontWeight = FontWeights.SemiBold }; s.Children.Add(deger); if (alt != null) s.Children.Add(Arayuz.Yazi(alt, 12.5, "Ikincil")); return s; }
        // ölçüm geçmişi
        protected static string OlcumDosya { get { return Path.Combine(Y.VeriKlasoru, "olcumler.tsv"); } }
        // en yeniden eskiye; her satır: tarih, tür, değerler…
        protected static List<string[]> OlcumOku(string tur) { var l = new List<string[]>(); try { if (File.Exists(OlcumDosya)) foreach (string s in File.ReadAllLines(OlcumDosya).Reverse()) { var p = s.Split('\t'); if (p.Length >= 3 && p[1] == tur) l.Add(p); } } catch { } return l; }
        protected static void OlcumYaz(string tur, params string[] d) { try { File.AppendAllText(OlcumDosya, DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\t" + tur + "\t" + string.Join("\t", d) + "\r\n", Encoding.UTF8); } catch (Exception e) { Y.Gunluk("ölçüm", e); } }
        protected static Tablo OlcumTablo(string tur, double[] en, params string[] kolon)
        {
            var t = new Tablo("Önceki ölçümler", new[] { "Tarih" }.Concat(kolon).ToArray()) { Bos = "Henüz ölçüm yok." }.Genislik(new[] { 1.6 }.Concat(en).ToArray()); try { foreach (string s in File.ReadAllLines(OlcumDosya).Reverse()) { var p = s.Split('\t'); if (p.Length < kolon.Length + 2 || p[1] != tur) continue; DateTime d; DateTime.TryParse(p[0], out d); t.Ekle(new object[] { Hucre.Tarih(d) }.Concat(p.Skip(2).Take(kolon.Length).Cast<object>()).ToArray()); } } catch { } return t;
        }
    }

    // ---------------------------------------------------------------- klavye
    class KlavyeTesti : TestPencere
    {
        [StructLayout(LayoutKind.Sequential)] struct RAWINPUTDEVICE { public ushort sayfa, kullanim; public uint bayrak; public IntPtr hedef; }
        [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] d, uint n, uint boy);
        [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr h, uint komut, byte[] veri, ref uint boy, uint baslik);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint GetRawInputDeviceInfo(IntPtr h, uint komut, StringBuilder veri, ref uint boy);
        [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(uint is_); [DllImport("user32.dll", EntryPoint = "MapVirtualKeyExW")] static extern uint MapVirtualKeyEx(uint kod, uint tur, IntPtr duzen);
        class Tus { public int Kod; public string Ad; public Border B; public int Basim; public bool Asagi; }
        readonly Dictionary<int, Tus> tuslar = new Dictionary<int, Tus>(); readonly Dictionary<IntPtr, string> adlar = new Dictionary<IntPtr, string>(); readonly Dictionary<string, int> klavyeler = new Dictionary<string, int>(); readonly Canvas c = new Canvas { Width = 22.5 * B, Height = 6.35 * B }; readonly TextBlock son, sayi, kaynak; const double B = 44; const int E = 0x100; bool e1;
        public KlavyeTesti() : base("Klavye testi", "Bütün tuşlara sırayla basın. Basılan tuş yeşile döner, boyanmayan tuş bilgisayara ulaşmıyor demektir.", 1080)
        {
            var d = GetKeyboardLayout(0); Func<int, string> harf = k => { uint vk = MapVirtualKeyEx((uint)k, 1, d); uint h = MapVirtualKeyEx(vk, 2, d) & 0x7FFF; return h > 32 ? ((char)h).ToString().ToUpper((d.ToInt64() & 0xFFFF) == 0x41F ? Y.TR : System.Globalization.CultureInfo.InvariantCulture) : "?"; };
            double x = 0, y = 0; Action<int, string, double, double> t = (kod, ad, en, boy) => { Koy(kod, ad, x, y, en, boy); x += en; }; Action<int, int> dizi = (p, q) => { for (int k = p; k <= q; k++) t(k, harf(k), 1, 1); };
            t(1, "Esc", 1, 1); x = 2; for (int i = 0; i < 12; i++) { if (i == 4 || i == 8) x += .5; t(i < 10 ? 0x3B + i : 0x57 + i - 10, "F" + (i + 1), 1, 1); } x = 15.25; t(E + 0x37, "PrtSc", 1, 1); t(0x46, "Scroll", 1, 1); t(0x200, "Pause", 1, 1);
            y = 1.35; x = 0; t(0x29, harf(0x29), 1, 1); dizi(2, 13); t(14, "Geri sil", 2, 1); x = 15.25; t(E + 0x52, "Insert", 1, 1); t(E + 0x47, "Home", 1, 1); t(E + 0x49, "PgUp", 1, 1); x = 18.5; t(0x45, "Num", 1, 1); t(E + 0x35, "/", 1, 1); t(0x37, "*", 1, 1); t(0x4A, "−", 1, 1);
            y = 2.35; x = 0; t(15, "Tab", 1.5, 1); dizi(0x10, 0x1B); x = 13.75; t(0x1C, "Enter", 1.25, 2); x = 15.25; t(E + 0x53, "Delete", 1, 1); t(E + 0x4F, "End", 1, 1); t(E + 0x51, "PgDn", 1, 1); x = 18.5; t(0x47, "7", 1, 1); t(0x48, "8", 1, 1); t(0x49, "9", 1, 1); t(0x4E, "+", 1, 2);
            y = 3.35; x = 0; t(0x3A, "Caps", 1.75, 1); dizi(0x1E, 0x28); t(0x2B, harf(0x2B), 1, 1); x = 18.5; t(0x4B, "4", 1, 1); t(0x4C, "5", 1, 1); t(0x4D, "6", 1, 1);
            y = 4.35; x = 0; t(0x2A, "Shift", 1.25, 1); t(0x56, harf(0x56), 1, 1); dizi(0x2C, 0x35); t(0x36, "Shift", 2.75, 1); x = 16.25; t(E + 0x48, "↑", 1, 1); x = 18.5; t(0x4F, "1", 1, 1); t(0x50, "2", 1, 1); t(0x51, "3", 1, 1); t(E + 0x1C, "Enter", 1, 2);
            y = 5.35; x = 0; t(0x1D, "Ctrl", 1.25, 1); t(E + 0x5B, "Win", 1.25, 1); t(0x38, "Alt", 1.25, 1); t(0x39, "Boşluk", 6.25, 1); t(E + 0x38, "Alt Gr", 1.25, 1); t(E + 0x5C, "Win", 1.25, 1); t(E + 0x5D, "Menü", 1.25, 1); t(E + 0x1D, "Ctrl", 1.25, 1); x = 15.25; t(E + 0x4B, "←", 1, 1); t(E + 0x50, "↓", 1, 1); t(E + 0x4D, "→", 1, 1); x = 18.5; t(0x52, "0", 2, 1); t(0x53, ",", 1, 1);
            Ic.Children.Add(new Viewbox { Child = c, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left }); var alt = new DockPanel { Margin = new Thickness(0, 16, 0, 0) }; var b = Arayuz.Dugme("Baştan başla", Sifirla); b.Focusable = false; b.VerticalAlignment = VerticalAlignment.Top; DockPanel.SetDock(b, Dock.Right); alt.Children.Add(b); var y2 = new StackPanel(); son = Arayuz.Yazi("Bir tuşa basın.", 16, "Yazi", true); sayi = Arayuz.Yazi("", 14, "Ikincil"); kaynak = Arayuz.Yazi("", 14, "Ikincil"); y2.Children.Add(son); y2.Children.Add(sayi); y2.Children.Add(kaynak); alt.Children.Add(y2); Ic.Children.Add(alt);
            Ic.Children.Add(Arayuz.Yazi("Fn tuşu bilgisayara ayrı bir tuş olarak bildirilmez, burada görünmez. Dizüstünüzde sayı bölümü yoksa o tuşlar boş kalır. PowerToys gibi tuş değiştiren bir program açıksa tuşlar değiştirilmiş hâliyle ve \"program gönderdi\" olarak görünür.", 13, "Ikincil", false, new Thickness(0, 12, 0, 0)));
            PreviewKeyDown += (s, e) => { if (!(e.Key == Key.System && e.SystemKey == Key.F4)) e.Handled = true; }; PreviewKeyUp += (s, e) => { if (!(e.Key == Key.System && e.SystemKey == Key.F4)) e.Handled = true; };
            SourceInitialized += (s, e) => { var h = (HwndSource)PresentationSource.FromVisual(this); h.AddHook(Kanca); RegisterRawInputDevices(new[] { new RAWINPUTDEVICE { sayfa = 1, kullanim = 6, hedef = h.Handle } }, 1, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE))); };
            Closed += (s, e) => RegisterRawInputDevices(new[] { new RAWINPUTDEVICE { sayfa = 1, kullanim = 6, bayrak = 1 } }, 1, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE))); Deactivated += (s, e) => { foreach (var q in tuslar.Values.Where(q => q.Asagi)) { q.Asagi = false; Boya(q); } }; Say();
        }
        void Koy(int kod, string ad, double x, double y, double en, double boy) { var t = Arayuz.Yazi(ad, ad.Length > 3 ? 11.5 : 14); t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; var b = new Border { Width = en * B - 4, Height = boy * B - 4, CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(1), Child = t }; Canvas.SetLeft(b, x * B); Canvas.SetTop(b, y * B); c.Children.Add(b); var q = new Tus { Kod = kod, Ad = ad, B = b }; tuslar[kod] = q; Boya(q); }
        void Boya(Tus t) { string z = t.Asagi ? "Vurgu" : t.Basim > 0 ? "Iyi" : "Yuzey"; Arayuz.Rk(t.B, Border.BackgroundProperty, z); Arayuz.Rk(t.B, Border.BorderBrushProperty, z == "Yuzey" ? "Kenar" : z); Arayuz.Rk((TextBlock)t.B.Child, TextBlock.ForegroundProperty, z == "Yuzey" ? "Yazi" : z == "Iyi" ? "Yuzey" : "VurguYazi"); t.B.ToolTip = t.Basim > 0 ? t.Ad + ": " + t.Basim + " kez basıldı" : null; }
        void Sifirla() { foreach (var t in tuslar.Values) { t.Basim = 0; t.Asagi = false; Boya(t); } klavyeler.Clear(); son.Text = "Bir tuşa basın."; kaynak.Text = ""; Say(); }
        void Say() { sayi.Text = tuslar.Values.Count(t => t.Basim > 0) + " / " + tuslar.Count + " tuş çalıştı"; }
        string KlavyeAdi(IntPtr h)
        {
            string s; if (adlar.TryGetValue(h, out s)) return s; if (h == IntPtr.Zero) return adlar[h] = "bir program gönderdi"; uint n = 512; var sb = new StringBuilder(512); GetRawInputDeviceInfo(h, 0x20000007, sb, ref n); string y = sb.ToString(); s = "bilinmeyen klavye"; if (y.Length > 4) { string id = y.Substring(4); int i = id.LastIndexOf("#{"); if (i > 0) id = id.Substring(0, i); id = id.Replace('#', '\\'); if (id.StartsWith("ACPI", StringComparison.OrdinalIgnoreCase)) s = "dahili klavye"; else { var l = Veri.Aygit.Hazir; var a = l == null ? null : l.FirstOrDefault(q => q.Id.Equals(id, StringComparison.OrdinalIgnoreCase)); var m = System.Text.RegularExpressions.Regex.Match(id, "VID_([0-9A-F]{4}).*?PID_([0-9A-F]{4})", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant); s = (a != null ? a.Ad : "USB/Bluetooth klavye") + (m.Success ? " (" + m.Groups[1].Value + ":" + m.Groups[2].Value + ")" : ""); } } return adlar[h] = s;
        }
        IntPtr Kanca(IntPtr w, int m, IntPtr wp, IntPtr lp, ref bool ok)
        {
            if (m == 0x112 && (wp.ToInt64() & 0xFFF0) == 0xF100) { ok = true; return IntPtr.Zero; } // Alt menüyü açmasın
            if (m != 0xFF) return IntPtr.Zero; uint bh = (uint)(8 + 2 * IntPtr.Size), n = 0; GetRawInputData(lp, 0x10000003, null, ref n, bh); if (n < bh + 16) return IntPtr.Zero; var b = new byte[n]; if (GetRawInputData(lp, 0x10000003, b, ref n, bh) != n || BitConverter.ToUInt32(b, 0) != 1) return IntPtr.Zero;
            var h = IntPtr.Size == 8 ? new IntPtr(BitConverter.ToInt64(b, 8)) : new IntPtr(BitConverter.ToInt32(b, 8)); int o = (int)bh, kod = BitConverter.ToUInt16(b, o), by = BitConverter.ToUInt16(b, o + 2), vk = BitConverter.ToUInt16(b, o + 6); bool yuk = (by & 1) != 0; Basim(h, kod, by, vk, yuk); return IntPtr.Zero;
        }
        public void Basim(IntPtr h, int kod, int by, int vk, bool yuk)
        {
            if ((by & 4) != 0) { kod = 0x200; e1 = true; } else if (e1 && kod == 0x45) { e1 = false; return; } else if ((by & 2) != 0) { if (kod == 0x2A || kod == 0x36) return; kod |= E; } if (vk == 0xFF && kod == 0) return; if (kod == 0x54) kod = E + 0x37; if (kod == E + 0x46) kod = 0x200; Tus t; string k = KlavyeAdi(h);
            if (!tuslar.TryGetValue(kod, out t)) { if (!yuk) { son.Text = "Çizimde olmayan bir tuş (kod " + kod.ToString("X2") + ", sanal tuş " + vk.ToString("X2") + ")"; } return; }
            if (!yuk) { if (!t.Asagi) { t.Basim++; int s; klavyeler.TryGetValue(k, out s); klavyeler[k] = s + 1; } t.Asagi = true; son.Text = t.Ad + "  ·  " + k; } else { t.Asagi = false; if (t.Basim == 0) t.Basim = 1; } Boya(t); Say(); if (klavyeler.Count > 0) kaynak.Text = "Basımların geldiği yer: " + string.Join(", ", klavyeler.Select(x => x.Key + " " + x.Value).ToArray());
        }
    }

    // ---------------------------------------------------------------- fare
    class FareTesti : TestPencere
    {
        readonly Dictionary<string, int> n = new Dictionary<string, int>(); readonly Dictionary<MouseButton, int> son = new Dictionary<MouseButton, int>(); readonly Dictionary<string, TextBlock> y = new Dictionary<string, TextBlock>(); int suphe; readonly TextBlock durum;
        public FareTesti() : base("Fare testi", "Aşağıdaki alanda her tuşa teker teker, yavaşça basın. Tek basışta iki tıklama sayılıyorsa farenin tuşu yıpranmıştır.", 640)
        {
            var w = new WrapPanel(); foreach (string s in new[] { "Sol", "Orta", "Sağ", "Geri", "İleri", "Tekerlek yukarı", "Tekerlek aşağı" }) { TextBlock t; var k = Sonuc(s, out t); t.Text = "0"; k.MinWidth = 100; w.Children.Add(k); y[s] = t; n[s] = 0; }
            var al = new Border { Height = 220, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1) }; Arayuz.Rk(al, Border.BackgroundProperty, "Yuzey"); Arayuz.Rk(al, Border.BorderBrushProperty, "Kenar"); durum = Arayuz.Yazi("Buraya tıklayın", 16, "Ikincil"); durum.HorizontalAlignment = HorizontalAlignment.Center; durum.VerticalAlignment = VerticalAlignment.Center; durum.TextAlignment = TextAlignment.Center; al.Child = durum; Ic.Children.Add(al); w.Margin = new Thickness(0, 16, 0, 0); Ic.Children.Add(w); var b = Arayuz.Dugme("Baştan başla", () => { foreach (var k in y.Keys.ToList()) { n[k] = 0; y[k].Text = "0"; } suphe = 0; son.Clear(); durum.Text = "Buraya tıklayın"; Arayuz.Rk(durum, TextBlock.ForegroundProperty, "Ikincil"); }); b.HorizontalAlignment = HorizontalAlignment.Left; Ic.Children.Add(b);
            al.MouseDown += (s, e) => Bas(e.ChangedButton, e.Timestamp); al.MouseWheel += (s, e) => { Art(e.Delta > 0 ? "Tekerlek yukarı" : "Tekerlek aşağı"); e.Handled = true; };
        }
        void Art(string k) { n[k]++; y[k].Text = n[k].ToString(); }
        void Bas(MouseButton b, int zaman)
        {
            string ad = b == MouseButton.Left ? "Sol" : b == MouseButton.Right ? "Sağ" : b == MouseButton.Middle ? "Orta" : b == MouseButton.XButton1 ? "Geri" : "İleri"; Art(ad); int o; int ara = son.TryGetValue(b, out o) ? zaman - o : 99999; son[b] = zaman; if (ara < 80) suphe++;
            durum.Text = suphe > 0 ? "! " + suphe + " kez istemsiz çift tıklama görüldü\nSon iki tıklama arası " + (ara < 99999 ? ara + " ms" : "–") + ". İnsan eli 80 ms'den hızlı çift tıklayamaz." : ad + " tuş" + (ara < 5000 ? "\nönceki tıklamadan " + ara + " ms sonra" : ""); Arayuz.Rk(durum, TextBlock.ForegroundProperty, suphe > 0 ? "Uyari" : "Yazi");
        }
    }

    // ---------------------------------------------------------------- ekran
    class EkranTesti : Window
    {
        int i; readonly TextBlock ip; readonly Grid g = new Grid(); readonly DispatcherTimer z = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        static readonly string[] Ad = { "Beyaz", "Siyah", "Kırmızı", "Yeşil", "Mavi", "Gri", "Renk geçişi", "Izgara" };
        public EkranTesti()
        {
            var m = Application.Current.MainWindow; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; Title = "Ekran testi"; if (m != null) { WindowStartupLocation = WindowStartupLocation.Manual; Left = m.Left + 50; Top = m.Top + 50; } SourceInitialized += (s, e) => WindowState = WindowState.Maximized; Cursor = Cursors.None; Content = g;
            ip = new TextBlock { FontSize = 18, FontFamily = new FontFamily("Segoe UI"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Padding = new Thickness(18, 10, 18, 10), Margin = new Thickness(0, 0, 0, 60), Background = new SolidColorBrush(Color.FromArgb(215, 20, 27, 34)), Foreground = Brushes.White }; g.Children.Add(ip); z.Tick += (s, e) => { z.Stop(); ip.Visibility = Visibility.Collapsed; };
            MouseDown += (s, e) => Git(e.ChangedButton == MouseButton.Right ? -1 : 1); KeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); else if (e.Key == Key.Left) Git(-1); else if (e.Key != Key.System) Git(1); }; Git(0);
        }
        public void Git(int y)
        {
            i = (i + y + Ad.Length) % Ad.Length; var r = new[] { Colors.White, Colors.Black, Color.FromRgb(255, 0, 0), Color.FromRgb(0, 255, 0), Color.FromRgb(0, 0, 255), Color.FromRgb(128, 128, 128) };
            if (i < 6) g.Background = new SolidColorBrush(r[i]); else if (i == 6) { var l = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) }; l.GradientStops.Add(new GradientStop(Colors.Black, 0)); l.GradientStops.Add(new GradientStop(Colors.White, 1)); g.Background = l; }
            else { var gr = new DrawingGroup(); gr.Children.Add(new GeometryDrawing(Brushes.Black, null, new RectangleGeometry(new Rect(0, 0, 40, 40)))); gr.Children.Add(new GeometryDrawing(null, new Pen(Brushes.White, 1), new LineGeometry(new Point(0, .5), new Point(40, .5)))); gr.Children.Add(new GeometryDrawing(null, new Pen(Brushes.White, 1), new LineGeometry(new Point(.5, 0), new Point(.5, 40)))); g.Background = new DrawingBrush(gr) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 40, 40), ViewportUnits = BrushMappingMode.Absolute, Stretch = Stretch.None, Viewbox = new Rect(0, 0, 40, 40), ViewboxUnits = BrushMappingMode.Absolute }; }
            ip.Text = Ad[i] + " (" + (i + 1) + "/" + Ad.Length + ").  Farklı renkte kalan nokta arayın.  Tıklayın: sonraki  ·  Esc: çık"; ip.Visibility = Visibility.Visible; z.Stop(); z.Start();
        }
    }

    // ---------------------------------------------------------------- ses
    class SesTesti : TestPencere
    {
        System.Media.SoundPlayer cal;
        public SesTesti() : base("Hoparlör testi", "Ses düzeyini önce kısın. Her düğme yalnız yazan taraftan ses vermeli.", 560)
        {
            var w = new WrapPanel(); Action<string, double, double, bool> b = (ad, sol, sag, tara) => { var d = Arayuz.Dugme(ad, () => { if (cal != null) cal.Stop(); cal = new System.Media.SoundPlayer(new MemoryStream(Wav(sol, sag, tara))); cal.Play(); }); d.Margin = new Thickness(0, 0, 8, 8); w.Children.Add(d); }; b("Sol", .3, 0, false); b("Sağ", 0, .3, false); b("İkisi birden", .3, .3, false); b("Pesten tize", .25, .25, true); var du = Arayuz.Dugme("Durdur", () => { if (cal != null) cal.Stop(); }); du.Margin = new Thickness(0, 0, 8, 8); w.Children.Add(du); Ic.Children.Add(w); Ic.Children.Add(Arayuz.Yazi("\"Pesten tize\" 80 Hz ile 12.000 Hz arasını tarar. Arada cızırtı ya da kesinti duyarsanız hoparlör yıpranmış olabilir.", 13, "Ikincil", false, new Thickness(0, 8, 0, 0))); Closed += (s, e) => { if (cal != null) cal.Stop(); };
        }
        public static byte[] Wav(double sol, double sag, bool tara)
        {
            const int hz = 44100; int n = (int)(hz * (tara ? 6 : 1.6)); var m = new MemoryStream(); var w = new BinaryWriter(m); w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 4); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(hz); w.Write(hz * 4); w.Write((short)4); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 4); double f = 0;
            for (int i = 0; i < n; i++) { double t = i / (double)n, fr = tara ? 80 * Math.Pow(150, t) : t < .5 ? 523 : 659; f += 2 * Math.PI * fr / hz; double z = Math.Min(1, Math.Min(i, n - i) / 900.0); if (!tara) z *= .35 + .65 * Math.Min(1, Math.Abs(t - .5) * n / 900); double v = Math.Sin(f) * z * 32767; w.Write((short)(v * sol)); w.Write((short)(v * sag)); } w.Flush(); return m.ToArray();
        }
    }

    class MikrofonTesti : TestPencere
    {
        [StructLayout(LayoutKind.Sequential, Pack = 2)] struct WAVEFORMATEX { public ushort tur, kanal; public uint hz, bsn; public ushort blok, bit, ek; }
        [StructLayout(LayoutKind.Sequential)] struct WAVEHDR { public IntPtr veri; public uint boy, dolu; public IntPtr kul; public uint bayrak, dongu; public IntPtr sonraki, ayrik; }
        [DllImport("winmm.dll")] static extern int waveInOpen(out IntPtr h, IntPtr no, ref WAVEFORMATEX f, IntPtr geri, IntPtr kul, uint bayrak); [DllImport("winmm.dll")] static extern int waveInPrepareHeader(IntPtr h, IntPtr b, int n); [DllImport("winmm.dll")] static extern int waveInUnprepareHeader(IntPtr h, IntPtr b, int n); [DllImport("winmm.dll")] static extern int waveInAddBuffer(IntPtr h, IntPtr b, int n); [DllImport("winmm.dll")] static extern int waveInStart(IntPtr h); [DllImport("winmm.dll")] static extern int waveInReset(IntPtr h); [DllImport("winmm.dll")] static extern int waveInClose(IntPtr h);
        readonly ProgressBar pb = new ProgressBar { Maximum = 100, Height = 14 }; readonly TextBlock d; readonly CanliCizgi cz = new CanliCizgi { Tavan = 100, Bicim = v => "%" + v.ToString("0"), Margin = new Thickness(0, 14, 0, 0) }; double enCok;
        public MikrofonTesti() : base("Mikrofon testi", "Konuşun; çizgi sesinizle birlikte oynamalı. Ses kaydedilmez, hiçbir yere gönderilmez.", 560) { d = Arayuz.Yazi("Mikrofon açılıyor…", 14, "Yazi", false, new Thickness(0, 8, 0, 0)); Ic.Children.Add(pb); Ic.Children.Add(d); Ic.Children.Add(cz); Loaded += (s, e) => Arka(Dinle, h => { if (h != null) d.Text = h; }); }
        void Dinle()
        {
            var f = new WAVEFORMATEX { tur = 1, kanal = 1, hz = 16000, bsn = 32000, blok = 2, bit = 16 }; IntPtr h; int r = waveInOpen(out h, new IntPtr(-1), ref f, IntPtr.Zero, IntPtr.Zero, 0); if (r != 0) throw new Exception(r == 2 || r == 6 ? "Mikrofon bulunamadı." : "Mikrofon açılamadı (kod " + r + "). Ayarlar > Gizlilik > Mikrofon bölümünden masaüstü uygulamalarına izin verildiğine bakın.");
            int hb = Marshal.SizeOf(typeof(WAVEHDR)), n = 1600; var l = new List<IntPtr>(); var ver = new byte[n]; int son = Environment.TickCount; try
            {
                for (int i = 0; i < 4; i++) { var p = Marshal.AllocHGlobal(hb + n); Marshal.StructureToPtr(new WAVEHDR { veri = new IntPtr(p.ToInt64() + hb), boy = (uint)n }, p, false); waveInPrepareHeader(h, p, hb); waveInAddBuffer(h, p, hb); l.Add(p); }
                waveInStart(h); int k = 0; double tepe = 0; while (!Kapandi)
                {
                    var w = (WAVEHDR)Marshal.PtrToStructure(l[k], typeof(WAVEHDR)); if ((w.bayrak & 1) == 0) { Thread.Sleep(10); continue; } Marshal.Copy(w.veri, ver, 0, n); int top = 0; for (int i = 0; i + 1 < w.dolu; i += 2) top = Math.Max(top, Math.Abs((int)BitConverter.ToInt16(ver, i))); double db = top < 1 ? 0 : Math.Max(0, 100 + 100 * Math.Log10(top / 32767.0) / 3); tepe = Math.Max(tepe, db); waveInAddBuffer(h, l[k], hb); k = (k + 1) % l.Count; double t = tepe; bool ciz = Environment.TickCount - son > 250; if (ciz) { son = Environment.TickCount; tepe = 0; }
                    Ui(() => { pb.Value = db; if (ciz) { cz.Ekle(t, 0); enCok = Math.Max(enCok, t); d.Text = enCok < 1 ? "Hiç ses gelmiyor. Mikrofon kapalı ya da izin verilmemiş olabilir." : enCok < 35 ? "Yalnız hafif gürültü var. Mikrofona doğru konuşun." : "Mikrofon çalışıyor."; } });
                }
            }
            finally { waveInReset(h); foreach (var p in l) { waveInUnprepareHeader(h, p, hb); Marshal.FreeHGlobal(p); } waveInClose(h); }
        }
    }

    // ---------------------------------------------------------------- disk hızı
    class DiskTesti : TestPencere
    {
        readonly ComboBox sec = new ComboBox { MinWidth = 260, Padding = new Thickness(8, 6, 8, 6) }; readonly TextBlock[] v = new TextBlock[4]; readonly TextBlock d; readonly ContentControl gec = new ContentControl { Focusable = false }; readonly Button b; readonly ProgressBar pb = new ProgressBar { Maximum = 1, Margin = new Thickness(0, 4, 0, 8) };
        static readonly string[] Ad = { "Sıralı okuma", "Sıralı yazma", "4K okuma", "4K yazma" };
        public DiskTesti() : base("Disk hız testi", "Seçilen sürücüye geçici bir dosya yazar, okur ve siler. Ölçerken başka program çalıştırmayın.", 680)
        {
            foreach (var x in DriveInfo.GetDrives()) try { if ((x.DriveType == DriveType.Fixed || x.DriveType == DriveType.Removable) && x.IsReady) sec.Items.Add(x.Name.Substring(0, 2) + "  " + x.VolumeLabel + "  (" + Y.Boyut(x.AvailableFreeSpace) + " boş)"); } catch { } sec.SelectedIndex = 0; System.Windows.Automation.AutomationProperties.SetName(sec, "Sürücü");
            var u = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) }; b = Arayuz.Dugme("Ölç", Basla, "AnaDugme"); b.Margin = new Thickness(10, 0, 0, 0); u.Children.Add(sec); u.Children.Add(b); Ic.Children.Add(u); var w = new WrapPanel(); for (int i = 0; i < 4; i++) w.Children.Add(Sonuc(Ad[i], out v[i], i < 2 ? "büyük dosyalar" : "küçük parçalar")); Ic.Children.Add(w); Ic.Children.Add(pb); d = Arayuz.Yazi("Karşılaştırma için sıralı okuma: sabit disk 80–160, SATA SSD 450–560, NVMe SSD 1.500–7.000 MB/sn.", 13, "Ikincil", false, new Thickness(0, 0, 0, 14)); Ic.Children.Add(d); Ic.Children.Add(gec); Gecmis();
        }
        void Gecmis() { gec.Content = Arayuz.TabloYap(OlcumTablo("disk", new[] { 1.0, 1.3, 1.3, 1.1, 1.1 }, "Sürücü", "Okuma", "Yazma", "4K okuma", "4K yazma")); }
        void Basla()
        {
            if (sec.SelectedItem == null) return; string s = ((string)sec.SelectedItem).Substring(0, 2); b.IsEnabled = sec.IsEnabled = false; foreach (var x in v) x.Text = "–"; var r = new double[4];
            Arka(() => Olc(s, (i, m, o) => Ui(() => { r[i] = m; v[i].Text = m.ToString(m < 10 ? "0.0" : "N0", Y.TR) + " MB/sn"; pb.Value = o; }), () => Kapandi), h => { b.IsEnabled = sec.IsEnabled = true; pb.Value = 0; if (h != null) { d.Text = "Ölçülemedi: " + h; return; } OlcumYaz("disk", new[] { s }.Concat(r.Select(x => x.ToString(x < 10 ? "0.0" : "N0", Y.TR) + " MB/sn")).ToArray()); d.Text = "Tamamlandı, geçici dosya silindi."; Gecmis(); });
        }
        // ilerleme(sıra, MB/sn, 0-1)
        public static void Olc(string surucu, Action<int, double, double> bildir, Func<bool> iptal, int mb = 512)
        {
            // TEMP o sürücüde değilse kökte kendi klasörümüzü açarız: Windows sürücü köküne dosya yazmaya izin vermez, klasör açmaya verir
            string kl = Path.GetTempPath(); bool yeniKl = false; if (!kl.StartsWith(surucu, StringComparison.OrdinalIgnoreCase)) { kl = Path.Combine(surucu + "\\", "PC Rontgeni hiz testi"); yeniKl = !Directory.Exists(kl); } string yol = Path.Combine(kl, "pc_rontgeni_hiz_" + Process.GetCurrentProcess().Id + ".tmp"); long bos = new DriveInfo(surucu).AvailableFreeSpace; while (mb > 64 && bos < (mb + 512L) << 20) mb /= 2; if (bos < (mb + 128L) << 20) throw new Exception("sürücüde yeterli boş yer yok.");
            const int PAR = 1 << 20; IntPtr t = Win32.VirtualAlloc(IntPtr.Zero, new IntPtr(PAR), 0x3000, 4), h = Win32.GECERSIZ; var rnd = new Random(7); try
            {
                if (yeniKl) Directory.CreateDirectory(kl);
                var dolu = new byte[PAR]; rnd.NextBytes(dolu); Marshal.Copy(dolu, 0, t, PAR); h = Win32.CreateFile(yol, 0xC0000000, 0, IntPtr.Zero, 2, 0x20000000 | 0x80000000 | 0x04000000, IntPtr.Zero); if (h == Win32.GECERSIZ) throw new System.ComponentModel.Win32Exception(); int n; var sw = Stopwatch.StartNew(); long top = 0;
                for (int i = 0; i < mb; i++) { if (iptal()) return; if (!Win32.WriteFile(h, t, PAR, out n, IntPtr.Zero) || n != PAR) throw new System.ComponentModel.Win32Exception(); top += n; if (i % 8 == 7) bildir(1, top / 1e6 / sw.Elapsed.TotalSeconds, .25 * (i + 1) / mb); if (sw.Elapsed.TotalSeconds > 25 && i > 31) { mb = i + 1; break; } }
                bildir(1, top / 1e6 / sw.Elapsed.TotalSeconds, .25); Win32.SetFilePointerEx(h, 0, IntPtr.Zero, 0); top = 0; sw = Stopwatch.StartNew(); for (int i = 0; i < mb; i++) { if (iptal()) return; if (!Win32.ReadFile(h, t, PAR, out n, IntPtr.Zero)) throw new System.ComponentModel.Win32Exception(); top += n; if (i % 8 == 7) bildir(0, top / 1e6 / sw.Elapsed.TotalSeconds, .25 + .25 * (i + 1) / mb); } bildir(0, top / 1e6 / sw.Elapsed.TotalSeconds, .5);
                for (int tur = 0; tur < 2; tur++) { top = 0; sw = Stopwatch.StartNew(); int k = 0; while (sw.Elapsed.TotalSeconds < 4) { if (iptal()) return; Win32.SetFilePointerEx(h, (long)rnd.Next(mb * 256) * 4096, IntPtr.Zero, 0); bool ok = tur == 0 ? Win32.ReadFile(h, t, 4096, out n, IntPtr.Zero) : Win32.WriteFile(h, t, 4096, out n, IntPtr.Zero); if (!ok) throw new System.ComponentModel.Win32Exception(); top += n; if (++k % 400 == 0) bildir(2 + tur, top / 1e6 / sw.Elapsed.TotalSeconds, .5 + .25 * tur + sw.Elapsed.TotalSeconds / 16); } bildir(2 + tur, top / 1e6 / sw.Elapsed.TotalSeconds, .75 + .25 * tur); }
            }
            finally { if (h != Win32.GECERSIZ) Win32.CloseHandle(h); Win32.VirtualFree(t, IntPtr.Zero, 0x8000); try { if (File.Exists(yol)) File.Delete(yol); } catch { } if (yeniKl) try { Directory.Delete(kl, false); } catch { } }
        }
    }

    // ---------------------------------------------------------------- işlemci ve bellek
    class HizTesti : TestPencere
    {
        readonly TextBlock tek, cok, bel, d; readonly Button b; readonly ContentControl gec = new ContentControl { Focusable = false };
        public HizTesti() : base("İşlemci ve bellek hızı", "Yaklaşık 8 saniye sürer. Puan yalnız bu programın kendi ölçüsüdür; aynı bilgisayarı zamanla ya da iki bilgisayarı birbiriyle karşılaştırmak içindir.", 660)
        {
            b = Arayuz.Dugme("Ölç", Basla, "AnaDugme"); b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 0, 0, 14); Ic.Children.Add(b); var w = new WrapPanel(); w.Children.Add(Sonuc("Tek çekirdek", out tek, "puan")); w.Children.Add(Sonuc("Bütün çekirdekler", out cok, "puan")); w.Children.Add(Sonuc("Bellek kopyalama", out bel)); Ic.Children.Add(w); d = Arayuz.Yazi("", 13, "Ikincil", false, new Thickness(0, 0, 0, 14)); Ic.Children.Add(d); Ic.Children.Add(gec); Gecmis();
        }
        void Gecmis() { gec.Content = Arayuz.TabloYap(OlcumTablo("hiz", new[] { 1.0, 1.2, 1.2 }, "Tek çekirdek", "Bütün çekirdekler", "Bellek")); }
        static double sink;
        static long Cekirdek(double sn) { var sw = Stopwatch.StartNew(); long n = 0; ulong x = 88172645463325252UL; double t = 0; var bl = new int[1024]; while (sw.Elapsed.TotalSeconds < sn) { for (int i = 0; i < 20000; i++) { x ^= x << 13; x ^= x >> 7; x ^= x << 17; int j = (int)(x & 1023); bl[j] += (int)x; t += Math.Sqrt(bl[j] & 65535) * 1.0000001; if ((x & 64) != 0) t -= j; } n++; } sink += t; return n; }
        public static double[] Olc(Action<int, double> bildir)
        {
            double a = 0; var t1 = new Thread(() => { Cekirdek(.3); a = Cekirdek(2) / 2.0 / 10; }) { IsBackground = true, Priority = ThreadPriority.Highest }; t1.Start(); t1.Join(); bildir(0, a); int k = Environment.ProcessorCount; long top = 0; var l = new List<Thread>(); for (int i = 0; i < k; i++) { var t = new Thread(() => { long c = Cekirdek(2.5); Interlocked.Add(ref top, c); }) { IsBackground = true, Priority = ThreadPriority.AboveNormal }; l.Add(t); t.Start(); } foreach (var t in l) t.Join(); double b = top / 2.5 / 10; bildir(1, b);
            const int N = 48 << 20; var s = new byte[N]; var h = new byte[N]; for (int i = 0; i < N; i += 4096) s[i] = h[i] = 1; var sw = Stopwatch.StartNew(); long kop = 0; while (sw.Elapsed.TotalSeconds < 1.5) { Buffer.BlockCopy(s, 0, h, 0, N); kop += N; } double g = kop / 1e9 / sw.Elapsed.TotalSeconds; bildir(2, g); return new[] { a, b, g };
        }
        void Basla()
        {
            b.IsEnabled = false; d.Text = "Ölçülüyor…"; tek.Text = cok.Text = bel.Text = "–"; double[] r = null; Arka(() => r = Olc((i, v) => Ui(() => { if (i == 0) tek.Text = v.ToString("N0", Y.TR); else if (i == 1) cok.Text = v.ToString("N0", Y.TR); else bel.Text = v.ToString("0.0", Y.TR) + " GB/sn"; })), h => { b.IsEnabled = true; d.Text = h == null ? "Tamamlandı. Dizüstünde prize takılıyken sonuç daha yüksek çıkabilir." : "Ölçülemedi: " + h; if (h == null) { OlcumYaz("hiz", r[0].ToString("N0", Y.TR), r[1].ToString("N0", Y.TR), r[2].ToString("0.0", Y.TR) + " GB/sn"); Gecmis(); } });
        }
    }

    // ---------------------------------------------------------------- internet
    class AgTesti : TestPencere
    {
        readonly TextBlock mod, net, dns, ind, yuk, d; readonly Button b1, b2; readonly ContentControl gec = new ContentControl { Focusable = false }; readonly TextBox paket = new TextBox { Width = 90, Margin = new Thickness(10, 0, 8, 0), Tag = "örn. 100" };
        public AgTesti() : base("İnternet testi", "Gecikme testi birkaç küçük istek gönderir. Hız testi speed.cloudflare.com ile en çok 270 MB veri alışverişi yapar.", 780)
        {
            var u = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) }; b1 = Arayuz.Dugme("Gecikmeyi ölç", () => Basla(false)); b2 = Arayuz.Dugme("Gecikme ve hızı ölç", () => Basla(true), "AnaDugme"); b2.Margin = new Thickness(0, 0, 8, 0); u.Children.Add(b2); u.Children.Add(b1); var rb = Arayuz.Dugme("Ölçümleri rapor olarak kaydet", RaporKaydet); rb.Margin = new Thickness(8, 0, 0, 0); u.Children.Add(rb); Ic.Children.Add(u);
            // taahhüt edilen (paket) hız: yazılırsa her ölçüm paketin yüzdesi olarak da gösterilir
            var pk = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) }; var pa = Arayuz.Yazi("İnternet paketinizin hızı", 13.5); pa.VerticalAlignment = VerticalAlignment.Center; paket.SetResourceReference(FrameworkElement.StyleProperty, "Girdi"); double pv = Paket(); paket.Text = pv > 0 ? pv.ToString("0.##", Y.TR) : ""; System.Windows.Automation.AutomationProperties.SetName(paket, "İnternet paketinizin hızı, megabit"); paket.LostFocus += (s, e) => PaketKaydet(); paket.KeyDown += (s, e) => { if (e.Key == Key.Enter) PaketKaydet(); }; var pb = Arayuz.Yazi("Mbit/sn", 13.5, "Ikincil"); pb.VerticalAlignment = VerticalAlignment.Center; pk.Children.Add(pa); pk.Children.Add(paket); pk.Children.Add(pb); Ic.Children.Add(pk);
            Ic.Children.Add(Arayuz.Yazi("İsteğe bağlı. Sözleşmede ya da faturada yazar (\"100 Mbps'e kadar\" gibi). Şikâyet etmeden önce kabloyla ölçün: Wi-Fi hızı modemin değil kablosuzun sınırına takılabilir.", 13, "Ikincil", false, new Thickness(0, 0, 0, 14)));
            var w = new WrapPanel(); w.Children.Add(Sonuc("Modeme gecikme", out mod)); w.Children.Add(Sonuc("İnternete gecikme", out net)); w.Children.Add(Sonuc("Adres çözme (DNS)", out dns)); w.Children.Add(Sonuc("İndirme", out ind)); w.Children.Add(Sonuc("Yükleme", out yuk)); Ic.Children.Add(w); d = Arayuz.Yazi("", 13.5, "Ikincil", false, new Thickness(0, 0, 0, 14)); Ic.Children.Add(d); Ic.Children.Add(gec); Gecmis();
        }
        public static double Paket() { double v; return double.TryParse(Ayar.Al("paket_mbps"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) && v > 0 ? v : -1; }
        void PaketKaydet()
        {
            string s = (paket.Text ?? "").Trim().Replace(" ", ""); double v; double eski = Paket();
            if (s == "") v = -1; else if (!double.TryParse(s.Replace('.', ','), System.Globalization.NumberStyles.Float, Y.TR, out v) || v <= 0 || v > 100000) { d.Text = "Paket hızını yalnız sayı olarak yazın, örneğin 100."; return; }
            if (v == eski) return; Ayar.Koy("paket_mbps", v > 0 ? v.ToString(System.Globalization.CultureInfo.InvariantCulture) : ""); Gecmis();
        }
        // "85 Mbit/sn" → 85; boş ya da okunamazsa -1
        static double Mbit(string s) { if (string.IsNullOrEmpty(s)) return -1; var p = s.Split(' '); double v; return double.TryParse(p[0], System.Globalization.NumberStyles.Float, Y.TR, out v) ? v : -1; }
        // satır: tarih, "ag", modem, internet, indirme, yükleme, [paket o gün], [bağlantı türü]
        static double SatirPaket(string[] p) { double v; return p.Length > 6 && double.TryParse(p[6], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) && v > 0 ? v : Paket(); }
        static Durum YuzdeDurum(double y) { return y >= 80 ? Durum.Iyi : y >= 50 ? Durum.Uyari : Durum.Kotu; }
        void Gecmis()
        {
            bool pk = Paket() > 0 || OlcumOku("ag").Any(p => p.Length > 6 && p[6] != ""); var sp = new StackPanel();
            var t = new Tablo("Önceki ölçümler", pk ? new[] { "Tarih", "Bağlantı", "Modem", "İnternet", "İndirme", "Yükleme", "Paketin" } : new[] { "Tarih", "Bağlantı", "Modem", "İnternet", "İndirme", "Yükleme" }) { Bos = "Henüz ölçüm yok." }.Genislik(pk ? new[] { 1.5, .8, .9, .9, 1.1, 1.1, .8 } : new[] { 1.5, .8, .9, .9, 1.1, 1.1 });
            var g = new Grafik { Baslik = "İndirme hızı, paketin yüzdesi", Aciklama = "Son 30 hız ölçümü. 100 = paketin tamamı.", Birim = "%", EnAzUst = 100 };
            foreach (var p in OlcumOku("ag"))
            {
                if (p.Length < 6) continue; DateTime dt; DateTime.TryParse(p[0], out dt); double i = Mbit(p[4]), pp = SatirPaket(p), yz = i >= 0 && pp > 0 ? i * 100 / pp : -1;
                var r = new List<object> { Hucre.Tarih(dt), p.Length > 7 ? p[7] : "", p[2], p[3], p[4], p[5] }; if (pk) r.Add(yz >= 0 ? Hucre.Dr("%" + yz.ToString("0"), YuzdeDurum(yz)) : new Hucre { M = "" }); t.Ekle(r.ToArray());
                if (yz >= 0 && g.Deger.Count < 30) { g.Etiket.Insert(0, dt.ToString("dd.MM")); g.Deger.Insert(0, yz); g.Ipucu.Insert(0, Y.Tarih(dt) + "  ·  " + p[4] + "  ·  paketin %" + yz.ToString("0")); }
            }
            if (g.Deger.Count >= 2) { var ge = Arayuz.GrafikYap(g) as FrameworkElement; if (ge != null) ge.Margin = new Thickness(0, 0, 0, 14); sp.Children.Add(ge); }
            sp.Children.Add(Arayuz.TabloYap(t)); gec.Content = sp;
        }
        // İnternet sağlayıcıya şikâyet ya da kendi takibiniz için yazdırılabilir özet
        void RaporKaydet()
        {
            var l = OlcumOku("ag").Where(p => p.Length >= 6 && Mbit(p[4]) >= 0).ToList(); if (l.Count == 0) { d.Text = "Raporda gösterilecek hız ölçümü yok. Önce \"Gecikme ve hızı ölç\" ile ölçün."; return; }
            var f = new Microsoft.Win32.SaveFileDialog { FileName = "İnternet hız ölçümleri " + DateTime.Now.ToString("yyyy-MM-dd") + ".html", Filter = "Web sayfası (HTML)|*.html", InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) }; if (f.ShowDialog(this) != true) return;
            Func<string, string> H = System.Net.WebUtility.HtmlEncode; var s = new StringBuilder(); double pk = Paket(); var ind = l.Select(p => Mbit(p[4])).ToList(); var yz = l.Select(p => { double pp = SatirPaket(p); return pp > 0 ? Mbit(p[4]) * 100 / pp : -1; }).Where(x => x >= 0).ToList();
            s.Append("<!DOCTYPE html><html lang=\"tr\"><head><meta charset=\"utf-8\"><title>İnternet hız ölçümleri</title><style>body{font-family:Segoe UI,Arial,sans-serif;color:#111;background:#fff;max-width:900px;margin:24px auto;padding:0 16px;font-size:14px}h1{font-size:22px;margin:0 0 4px}p{margin:6px 0}table{border-collapse:collapse;width:100%;margin-top:14px}th,td{border:1px solid #bbb;padding:5px 8px;text-align:left}th{background:#eee}.k{color:#a00;font-weight:600}.u{color:#8a5a00}.i{color:#060}</style></head><body>");
            s.Append("<h1>İnternet hız ölçümleri</h1><p>Hazırlanma: " + H(DateTime.Now.ToString("dd.MM.yyyy HH:mm")) + " · PC Röntgeni " + H(Y.Surum) + " · Ölçüm sunucusu: speed.cloudflare.com</p>");
            if (pk > 0) s.Append("<p>Paket (taahhüt edilen) hız: <b>" + H(pk.ToString("0.##", Y.TR)) + " Mbit/sn</b></p>");
            s.Append("<p>Hız ölçümü sayısı: <b>" + l.Count + "</b> · İndirme ortalama <b>" + H(ind.Average().ToString("0.#", Y.TR)) + "</b>, en düşük " + H(ind.Min().ToString("0.#", Y.TR)) + ", en yüksek " + H(ind.Max().ToString("0.#", Y.TR)) + " Mbit/sn</p>");
            if (yz.Count > 0) s.Append("<p>Ortalama: paketin <b>%" + yz.Average().ToString("0") + "</b>'i · Paketin yarısının altında kalan ölçüm: <b>" + yz.Count(x => x < 50) + "</b></p>");
            s.Append("<table><tr><th>Tarih</th><th>Bağlantı</th><th>Modem</th><th>İnternet</th><th>İndirme</th><th>Yükleme</th>" + (yz.Count > 0 ? "<th>Paketin</th>" : "") + "</tr>");
            foreach (var p in l) { DateTime dt; DateTime.TryParse(p[0], out dt); double pp = SatirPaket(p), y = pp > 0 ? Mbit(p[4]) * 100 / pp : -1; string c = y < 0 ? "" : y >= 80 ? "i" : y >= 50 ? "u" : "k"; s.Append("<tr><td>" + H(dt.ToString("dd.MM.yyyy HH:mm")) + "</td><td>" + H(p.Length > 7 ? p[7] : "") + "</td><td>" + H(p[2]) + "</td><td>" + H(p[3]) + "</td><td>" + H(p[4]) + "</td><td>" + H(p[5]) + "</td>" + (yz.Count > 0 ? "<td class=\"" + c + "\">" + (y >= 0 ? "%" + y.ToString("0") : "") + "</td>" : "") + "</tr>"); }
            s.Append("</table><p style=\"margin-top:14px;color:#555\">Ölçümler bu bilgisayardan yapıldı. Wi-Fi ile alınan sonuçlar kablosuzun sınırına takılabilir; kabloyla alınanlar sağlayıcının hızını daha doğru gösterir. Aynı anda başka indirme yapılıyorsa sonuç düşük çıkar.</p></body></html>");
            File.WriteAllText(f.FileName, s.ToString(), new UTF8Encoding(true)); Y.Ac(f.FileName);
        }
        static string Ms(double v) { return v < 0 ? "yanıt yok" : v < 1 ? "<1 ms" : v.ToString("0") + " ms"; }
        // ortalama ms, kayıp oranı
        public static double[] PingOlc(string adres, int adet = 10) { var l = new List<double>(); using (var p = new Ping()) for (int i = 0; i < adet; i++) { try { var r = p.Send(adres, 1200); if (r.Status == IPStatus.Success) l.Add(r.RoundtripTime); } catch { } if (l.Count == 0 && i == 2) break; Thread.Sleep(60); } return new[] { l.Count == 0 ? -1 : l.Average(), l.Count == 0 ? 1 : 1 - l.Count / (double)adet, l.Count == 0 ? 0 : l.Max() - l.Min() }; }
        // Son bulunan ağ geçidinin bağlantı türü ("Kablo", "Wi-Fi")
        public static string GecitTuru;
        // VPN ve sanal kartların ağ geçidi değil, asıl kartınki (yoksa herhangi biri)
        public static string Gecit()
        {
            string yedek = null, yedekTur = null; foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) { if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue; bool sanal = AgTara.SanalKart(n);
                foreach (var g in n.GetIPProperties().GatewayAddresses) if (g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && g.Address.ToString() != "0.0.0.0") { string tur = n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? "Wi-Fi" : sanal ? "Sanal" : "Kablo"; if (!sanal) { GecitTuru = tur; return g.Address.ToString(); } if (yedek == null) { yedek = g.Address.ToString(); yedekTur = tur; } } }
            GecitTuru = yedekTur; return yedek;
        }
        // Ping'e kapalı ağlarda internet gerçekten var mı?
        public static bool HttpsDene() { try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)(3072 | 768); var q = (HttpWebRequest)WebRequest.Create("https://speed.cloudflare.com/__down?bytes=0"); q.Timeout = 6000; q.ReadWriteTimeout = 6000; using (q.GetResponse()) return true; } catch (WebException e) { return e.Response != null; } catch { return false; } }
        public static double Indir(Action<double> bildir, Func<bool> iptal)
        {
            // Hızlı (gigabit) bağlantılar 8 saniyeyi doldurabilsin diye sınır 250 MB; her istek 25 MB
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)(3072 | 768); ServicePointManager.DefaultConnectionLimit = 12; long top = 0; var sw = Stopwatch.StartNew(); string hata = null; var l = new List<Thread>(); bool bit = false;
            for (int k = 0; k < 4; k++) { var t = new Thread(() => { try { while (!bit) { var q = (HttpWebRequest)WebRequest.Create("https://speed.cloudflare.com/__down?bytes=25000000"); q.Timeout = 8000; q.ReadWriteTimeout = 8000; using (var c = q.GetResponse()) using (var s = c.GetResponseStream()) { var b = new byte[65536]; int n; while (!bit && (n = s.Read(b, 0, b.Length)) > 0) Interlocked.Add(ref top, n); if (bit) q.Abort(); } if (Interlocked.Read(ref top) > 230000000) break; } } catch (Exception e) { hata = e.Message; } }) { IsBackground = true }; l.Add(t); t.Start(); }
            double son = 0; long t0 = 0; double s0 = 0; while (sw.Elapsed.TotalSeconds < 8 && l.Any(t => t.IsAlive) && !iptal()) { Thread.Sleep(250); long n = Interlocked.Read(ref top); if (s0 == 0 && sw.Elapsed.TotalSeconds > 1 && n > 0) { s0 = sw.Elapsed.TotalSeconds; t0 = n; } son = s0 > 0 && sw.Elapsed.TotalSeconds - s0 > .7 ? (n - t0) * 8 / 1e6 / (sw.Elapsed.TotalSeconds - s0) : n * 8 / 1e6 / sw.Elapsed.TotalSeconds; bildir(son); if (n > 250000000) break; } bit = true; if (Interlocked.Read(ref top) == 0) throw new Exception(hata ?? "sunucudan veri gelmedi."); return son;
        }
        public static double Yukle(Action<double> bildir, Func<bool> iptal)
        {
            var b = new byte[16384]; new Random(3).NextBytes(b); const int BOY = 20000000; var q = (HttpWebRequest)WebRequest.Create("https://speed.cloudflare.com/__up"); q.Method = "POST"; q.ContentType = "application/octet-stream"; q.ContentLength = BOY; q.AllowWriteStreamBuffering = false; q.Timeout = 40000; q.ReadWriteTimeout = 15000; double son = 0; var s = q.GetRequestStream(); var sw = Stopwatch.StartNew(); int n = 0, k = 0;
            while (n < BOY) { if (iptal()) { q.Abort(); return son; } int a = Math.Min(b.Length, BOY - n); s.Write(b, 0, a); n += a; if (++k % 16 == 0) { son = n * 8 / 1e6 / sw.Elapsed.TotalSeconds; if (k % 32 == 0) bildir(son); if (sw.Elapsed.TotalSeconds > 8) { q.Abort(); return son; } } } s.Close(); using (q.GetResponse()) son = n * 8 / 1e6 / sw.Elapsed.TotalSeconds; return son;
        }
        void Basla(bool hiz)
        {
            PaketKaydet(); b1.IsEnabled = b2.IsEnabled = false; foreach (var t in new[] { mod, net, dns, ind, yuk }) t.Text = "–"; d.Text = "Gecikme ölçülüyor…"; string a = "", b = "", c = "", e = "", not = "", tur = ""; double pk = Paket(), ih = -1;
            Arka(() =>
            {
                string g = Gecit(); if (g == null) throw new Exception("ağ bağlantısı yok."); tur = GecitTuru ?? ""; var p = PingOlc(g); a = Ms(p[0]); Ui(() => mod.Text = a); var q = PingOlc("1.1.1.1"); if (q[0] < 0) q = PingOlc("8.8.8.8"); b = Ms(q[0]); Ui(() => net.Text = b); double dm = -1; try { var sw = Stopwatch.StartNew(); Dns.GetHostEntry("speed.cloudflare.com"); dm = sw.Elapsed.TotalMilliseconds; } catch { } string ds = Ms(dm); Ui(() => dns.Text = ds);
                // Modem ping'e yanıt vermeyebilir; bu tek başına sorun değildir. İnternet ping'i kapalıysa (bazı kurum ağları) sayfa açılıyor mu diye bakılır.
                bool https = q[0] < 0 && HttpsDene();
                not = p[0] >= 0 && (p[0] > 30 || p[1] > .15) ? "Sorun evin içinde görünüyor: modeme ulaşmak bile yavaş. Modeme yaklaşın ya da kablo deneyin."
                    : q[0] < 0 ? (https ? "İnternet çalışıyor; yalnız bu ağ ping isteklerini engelliyor, bu yüzden gecikme ölçülemedi." : p[0] >= 0 ? "Modeme ulaşılıyor ama internete ulaşılamıyor." : "İnternete ulaşılamıyor.")
                    : q[1] > .05 ? "İnternette paket kaybı var (%" + (q[1] * 100).ToString("0") + ")."
                    : "Bağlantı düzgün. Gecikme oynaması " + q[2].ToString("0") + " ms." + (p[0] < 0 ? " Modem ping'e yanıt vermiyor; birçok modemde bu normaldir." : "");
                if (!hiz || Kapandi) return; Ui(() => d.Text = "İndirme hızı ölçülüyor…"); Func<double, string> m = v => v.ToString(v < 10 ? "0.0" : "0", Y.TR) + " Mbit/sn"; double i = Indir(v => Ui(() => ind.Text = m(v)), () => Kapandi); ih = i; c = m(i); Ui(() => { ind.Text = c; d.Text = "Yükleme hızı ölçülüyor…"; }); if (Kapandi) return; double y = Yukle(v => Ui(() => yuk.Text = m(v)), () => Kapandi); e = m(y); Ui(() => yuk.Text = e);
                if (pk > 0 && ih >= 0) { double yz = ih * 100 / pk; not += " İndirme paketinizin %" + yz.ToString("0") + "'i" + (yz < 50 ? (tur == "Wi-Fi" ? "; Wi-Fi ile ölçüldü, kabloyla tekrar deneyin." : "; düşük. Birkaç farklı saatte ölçüp rapor alabilirsiniz.") : "."); }
            }, h => { b1.IsEnabled = b2.IsEnabled = true; d.Text = h == null ? not : "Ölçülemedi: " + h; if (h == null) { OlcumYaz("ag", a, b, c, e, pk > 0 && c != "" ? pk.ToString(System.Globalization.CultureInfo.InvariantCulture) : "", tur); Gecmis(); } });
        }
    }

    // ---------------------------------------------------------------- büyük dosyalar
    class BuyukDosya : TestPencere
    {
        public class Oge { public string Yol; public long Boy; public DateTime Tarih; }
        readonly ComboBox sec = new ComboBox { MinWidth = 260, Padding = new Thickness(8, 6, 8, 6) }; readonly Button b; readonly TextBlock d; readonly ContentControl so = new ContentControl { Focusable = false }; volatile bool dur; bool calisiyor;
        public BuyukDosya() : base("Büyük dosya bulucu", "Hangi dosya ve klasörlerin yer kapladığını gösterir. Silmez; yerini açmak için satıra çift tıklayın.", 920)
        {
            foreach (var x in DriveInfo.GetDrives()) try { if ((x.DriveType == DriveType.Fixed || x.DriveType == DriveType.Removable) && x.IsReady) sec.Items.Add(x.Name); } catch { } sec.Items.Add("Klasör seç…"); sec.SelectedIndex = 0; System.Windows.Automation.AutomationProperties.SetName(sec, "Taranacak yer"); sec.SelectionChanged += (s, e) => { if (sec.SelectedIndex == sec.Items.Count - 1 && (string)sec.SelectedItem == "Klasör seç…") Dispatcher.BeginInvoke(new Action(KlasorSec)); };
            var u = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) }; b = Arayuz.Dugme("Tara", Basla, "AnaDugme"); b.Margin = new Thickness(10, 0, 0, 0); u.Children.Add(sec); u.Children.Add(b); Ic.Children.Add(u); d = Arayuz.Yazi("", 13.5, "Ikincil", false, new Thickness(0, 0, 0, 12)); Ic.Children.Add(d); Ic.Children.Add(so); Closed += (s, e) => dur = true;
        }
        void KlasorSec() { using (var f = new System.Windows.Forms.FolderBrowserDialog { Description = "Taranacak klasör" }) { if (f.ShowDialog() == System.Windows.Forms.DialogResult.OK) { sec.Items.Insert(0, f.SelectedPath); } sec.SelectedIndex = 0; } }
        // Son taramada atlanan, yalnız bulutta duran (OneDrive "isteğe bağlı") dosyaların toplamı
        public static long SonBulut;
        const FileAttributes BULUT = (FileAttributes)0x400000 | (FileAttributes)0x40000 | FileAttributes.Offline;   // RecallOnDataAccess, RecallOnOpen, Offline
        public static void Tara(string kok, Func<bool> dur, Action<long, long, string> bildir, out List<Oge> dosya, out List<Oge> klasor, out long toplam, out int kapali)
        {
            var ds = new List<Oge>(); var kl = new List<Oge>(); long esik = 1 << 20, adet = 0, top = 0, bulut = 0; int kap = 0, son = Environment.TickCount; Func<string, int, long> gez = null;
            gez = (yol, der) =>
            {
                if (dur() || der > 120) return 0; long t = 0, enb = 0; try { foreach (var f in new DirectoryInfo(yol).EnumerateFileSystemInfos()) { try { if ((f.Attributes & FileAttributes.ReparsePoint) != 0 && (f.Attributes & FileAttributes.Directory) != 0) continue; var dd = f as DirectoryInfo; if (dd != null) { long a = gez(dd.FullName, der + 1); t += a; enb = Math.Max(enb, a); continue; } if ((f.Attributes & BULUT) != 0) { bulut += ((FileInfo)f).Length; continue; } long n = ((FileInfo)f).Length; adet++; t += n; top += n; if (n >= esik) { ds.Add(new Oge { Yol = f.FullName, Boy = n, Tarih = f.LastWriteTime }); if (ds.Count > 4000) { ds = ds.OrderByDescending(x => x.Boy).Take(1000).ToList(); esik = ds.Last().Boy; } } } catch { } } } catch { kap++; }
                if (t >= 50L << 20 && enb < t * .9 && der > 0) kl.Add(new Oge { Yol = yol, Boy = t }); if (Environment.TickCount - son > 250) { son = Environment.TickCount; bildir(adet, top, yol); } return t;
            }; gez(kok, 0); SonBulut = bulut; dosya = ds.OrderByDescending(x => x.Boy).Take(500).ToList(); klasor = kl.OrderByDescending(x => x.Boy).Take(300).ToList(); toplam = top; kapali = kap;
        }
        void Basla()
        {
            if (calisiyor) { dur = true; return; } string k = (string)sec.SelectedItem; if (k == null || k == "Klasör seç…") { KlasorSec(); return; } calisiyor = true; dur = false; b.Content = "Durdur"; so.Content = null; List<Oge> ds = null, kl = null; long top = 0; int kap = 0;
            Arka(() => Tara(k, () => dur, (n, t, y) => Ui(() => { if (calisiyor) d.Text = n.ToString("N0", Y.TR) + " dosya, " + Y.Boyut(t) + "  ·  " + (y.Length > 80 ? y.Substring(0, 78) + "…" : y); }), out ds, out kl, out top, out kap), h =>
            {
                calisiyor = false; b.Content = "Tara"; if (h != null) { d.Text = "Taranamadı: " + h; return; } d.Text = (dur ? "Yarıda kesildi. " : "") + "Toplam " + Y.Boyut(top) + " tarandı." + (kap > 0 ? " " + kap.ToString("N0", Y.TR) + " klasöre izin yok, boyutları sayılmadı." : "") + (SonBulut > 0 ? " Yalnız bulutta duran " + Y.Boyut(SonBulut) + " OneDrive dosyası diskte yer kaplamadığı için sayılmadı." : "") + " Windows klasöründeki dosyaları elle silmeyin.";
                var t1 = new Tablo("En büyük dosyalar", "Dosya", "Boyut", "Değiştirme", "Klasör") { Bos = "1 MB'tan büyük dosya yok." }.Genislik(3, 1, 1.2, 4); foreach (var x in ds) t1.Ekle(Path.GetFileName(x.Yol), Hucre.Boyut(x.Boy), Hucre.Gun(x.Tarih), Path.GetDirectoryName(x.Yol)); var t2 = new Tablo("En büyük klasörler", "Klasör", "Boyut") { Bos = "50 MB'tan büyük klasör yok.", Aciklama = "Alt klasörleriyle birlikte" }.Genislik(6, 1); foreach (var x in kl) t2.Ekle(x.Yol, Hucre.Boyut(x.Boy));
                var sp = new StackPanel(); foreach (var t in new[] { t1, t2 }) { var e = (Border)Arayuz.TabloYap(t); e.Margin = new Thickness(0, 0, 0, 14); sp.Children.Add(e); var g = t.Satirlar.Count > 0 ? (DataGrid)((StackPanel)e.Child).Children[1] : null; bool dosyaMi = t == t1; if (g != null) { g.MaxHeight = 300; g.MouseDoubleClick += (s, a) => { var r = g.SelectedItem as Hucre[]; if (r == null) return; string y = dosyaMi ? Path.Combine(r[3].M, r[0].M) : r[0].M; Process.Start("explorer.exe", dosyaMi ? "/select,\"" + y + "\"" : "\"" + y + "\""); }; } } so.Content = sp;
            });
        }
    }
}
