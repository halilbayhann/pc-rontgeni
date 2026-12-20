// Ana pencere, tema, bölüm sayfaları
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace PCRontgeni
{
    static class Ayar
    {
        static string F { get { return Path.Combine(Y.VeriKlasoru, "ayar.txt"); } }
        static Dictionary<string, string> d; static readonly object kilit = new object();
        static void Yukle() { if (d != null) return; d = new Dictionary<string, string>(); try { foreach (string s in File.ReadAllLines(F)) { int i = s.IndexOf('='); if (i > 0) d[s.Substring(0, i)] = s.Substring(i + 1); } } catch { } }
        public static string Al(string k, string yoksa = "") { lock (kilit) { Yukle(); string v; return d.TryGetValue(k, out v) ? v : yoksa; } }
        public static void Koy(string k, string v) { lock (kilit) { Yukle(); d[k] = v; try { File.WriteAllLines(F, d.Select(x => x.Key + "=" + x.Value).ToArray()); } catch (Exception e) { Y.Gunluk("ayar", e); } } }
    }

    static class Arayuz
    {
        public static event Action TemaDegisti; public static bool Koyu;
        static void R(string ad, string renk) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(renk)); b.Freeze(); Application.Current.Resources[ad] = b; }
        public static void Tema(bool koyu)
        {
            Koyu = koyu; if (koyu) { R("Zemin", "#0C1116"); R("Yuzey", "#141B22"); R("Yan", "#10161C"); R("Yazi", "#E6EDF3"); R("Ikincil", "#9AA8B5"); R("Cizgi", "#232D37"); R("Kenar", "#2C3843"); R("Vurgu", "#338CED"); R("VurguYazi", "#06121F"); R("Uzerine", "#1C252E"); R("Secili", "#1F3348"); R("Seri1", "#338CED"); R("Seri2", "#E76624"); R("Iyi", "#53C556"); R("Uyari", "#F0B440"); R("Kotu", "#F57F7D"); R("KotuDolgu", "#DC3C3D"); }
            else { R("Zemin", "#EDF0F3"); R("Yuzey", "#FFFFFF"); R("Yan", "#E4E9EE"); R("Yazi", "#17202A"); R("Ikincil", "#566472"); R("Cizgi", "#E3E8ED"); R("Kenar", "#CDD6DE"); R("Vurgu", "#1F66B8"); R("VurguYazi", "#FFFFFF"); R("Uzerine", "#F1F5F8"); R("Secili", "#D5E5F6"); R("Seri1", "#257DE0"); R("Seri2", "#F47230"); R("Iyi", "#0B7A24"); R("Uyari", "#8A5A00"); R("Kotu", "#B4262A"); R("KotuDolgu", "#DC3C3D"); }
            if (TemaDegisti != null) TemaDegisti();
        }
        public static bool SistemKoyu() { return Y.RegL(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1, true) == 0; }
        public static void StilYukle() { using (var s = typeof(Arayuz).Assembly.GetManifestResourceStream("Stil.xaml")) Application.Current.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(s)); }

        public static readonly FontFamily Baslik = new FontFamily("Bahnschrift, Segoe UI Semibold, Segoe UI");
        public static T Rk<T>(T e, DependencyProperty p, string kaynak) where T : FrameworkElement { e.SetResourceReference(p, kaynak); return e; }
        public static string DurumRenk(Durum d) { return d == Durum.Iyi ? "Iyi" : d == Durum.Uyari ? "Uyari" : d == Durum.Kotu ? "Kotu" : "Yazi"; }
        public static string Isaret(Durum d) { return d == Durum.Iyi ? "✓" : d == Durum.Uyari ? "!" : d == Durum.Kotu ? "✕" : ""; }
        public static TextBlock Yazi(string s, double boy = 14, string renk = "Yazi", bool kalin = false, Thickness? bosluk = null)
        { var t = new TextBlock { Text = s, FontSize = boy, TextWrapping = TextWrapping.Wrap, Margin = bosluk ?? new Thickness(0) }; if (kalin) t.FontWeight = FontWeights.SemiBold; return Rk(t, TextBlock.ForegroundProperty, renk); }
        public static Border Kutu(UIElement ic, Thickness? dolgu = null) { var b = new Border { Child = ic, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = dolgu ?? new Thickness(18, 14, 18, 16) }; Rk(b, Border.BackgroundProperty, "Yuzey"); return Rk(b, Border.BorderBrushProperty, "Kenar"); }
        public static Button Dugme(string s, Action a, string stil = null) { var b = new Button { Content = s }; if (stil != null) b.SetResourceReference(FrameworkElement.StyleProperty, stil); b.Click += (o, e) => { try { a(); } catch (Win32Exception x) { if (x.NativeErrorCode != 1223) Bildir("Açılamadı: " + x.Message); } catch (Exception x) { Bildir(x.Message); } }; return b; }
        public static void Bildir(string s) { MessageBox.Show(s, "PC Röntgeni", MessageBoxButton.OK, MessageBoxImage.Information); }
        public static void Panoya(string s) { for (int i = 0; i < 5; i++) try { Clipboard.SetText(s); return; } catch { Thread.Sleep(60); } Bildir("Panoya kopyalanamadı, başka bir program panoyu kullanıyor."); }

        // ------------------------------------------------------------ kart
        public static UIElement KartYap(Kart k, Action<string> eylem = null)
        {
            var sp = new StackPanel(); var ust = new DockPanel(); if (k.D >= Durum.Uyari && k.Oran < 0) { var i = Yazi(Isaret(k.D) + " ", 16, DurumRenk(k.D), true); DockPanel.SetDock(i, Dock.Left); ust.Children.Add(i); } ust.Children.Add(Yazi(k.Baslik, 16, "Yazi", true)); sp.Children.Add(ust); if (!string.IsNullOrEmpty(k.Alt)) sp.Children.Add(Yazi(k.Alt, 13, "Ikincil"));
            if (k.Oran >= 0) { var pb = new ProgressBar { Minimum = 0, Maximum = 1, Value = k.Oran, Margin = new Thickness(0, 12, 0, 5) }; pb.SetResourceReference(Control.ForegroundProperty, k.D == Durum.Kotu ? "KotuDolgu" : k.D == Durum.Uyari ? "Seri2" : "Seri1"); System.Windows.Automation.AutomationProperties.SetName(pb, k.OranYazi ?? k.Baslik); sp.Children.Add(pb); sp.Children.Add(Yazi(k.OranYazi, 13.5, "Yazi")); }
            if (k.S.Count > 0)
            {
                var g = new Grid { Margin = new Thickness(0, 10, 0, 0) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42, GridUnitType.Star), MaxWidth = 230 }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(58, GridUnitType.Star) }); int n = 0;
                foreach (var s in k.S)
                {
                    g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); var a = Yazi(s.Ad, 13.5, "Ikincil", false, new Thickness(0, 4, 12, 4)); Grid.SetRow(a, n); g.Children.Add(a);
                    var dp = new DockPanel { Margin = new Thickness(0, 4, 0, 4) }; if (Isaret(s.D) != "") { var i = Yazi(Isaret(s.D), 13.5, DurumRenk(s.D), true, new Thickness(0, 0, 7, 0)); DockPanel.SetDock(i, Dock.Left); dp.Children.Add(i); }
                    var v = new TextBox { Text = s.Deger, FontSize = 13.5 }; v.SetResourceReference(FrameworkElement.StyleProperty, "Deger"); System.Windows.Automation.AutomationProperties.SetName(v, s.Ad); dp.Children.Add(v); Grid.SetRow(dp, n); Grid.SetColumn(dp, 1); g.Children.Add(dp); n++;
                }
                sp.Children.Add(g);
            }
            if (eylem != null && k.Dugmeler.Count > 0) { var w = new WrapPanel { Margin = new Thickness(0, 12, 0, -4) }; foreach (var x in k.Dugmeler) { var e = x[1]; Button b = null; b = Dugme(x[0], () => { eylem(e); if (e.StartsWith("kopyala:")) b.Content = "Kopyalandı"; }); b.Margin = new Thickness(0, 0, 8, 4); w.Children.Add(b); } sp.Children.Add(w); }
            return Kutu(sp);
        }

        // ------------------------------------------------------------ tablo
        class HucreSutun : DataGridColumn
        {
            public int No;
            protected override FrameworkElement GenerateElement(DataGridCell cell, object o)
            {
                var r = o as Hucre[]; if (r == null) return new TextBlock(); var h = r[No]; var t = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.Wrap, MaxHeight = 38 }; string i = Isaret(h.D); t.Text = h.M == "" || i == "" ? h.M : i + " " + h.M; if (h.D >= Durum.Iyi && h.D != Durum.Bilgi) { t.SetResourceReference(TextBlock.ForegroundProperty, DurumRenk(h.D)); } if ((h.M ?? "").Length > 18) t.ToolTip = h.M; return t;
            }
            protected override FrameworkElement GenerateEditingElement(DataGridCell cell, object o) { return GenerateElement(cell, o); }
            public override object OnCopyingCellClipboardContent(object item) { var r = item as Hucre[]; return r == null ? "" : r[No].M; }
        }
        class Siralayici : IComparer
        {
            public int No; public int Yon;
            public int Compare(object x, object y) { var a = ((Hucre[])x)[No]; var b = ((Hucre[])y)[No]; int s; if (a.S != null && b.S != null && a.S.GetType() == b.S.GetType()) s = a.S.CompareTo(b.S); else if (a.S != null && b.S == null) s = 1; else if (b.S != null && a.S == null) s = -1; else s = string.Compare(a.M, b.M, true, Y.TR); return s * Yon; }
        }
        public static void TekerlekAktar(DataGrid g)
        {
            g.PreviewMouseWheel += (s, e) =>
            {
                var sv = Bul<ScrollViewer>(g); bool ust = sv == null || sv.VerticalOffset <= 0, alt = sv == null || sv.VerticalOffset >= sv.ScrollableHeight - .5; if ((e.Delta > 0 && ust) || (e.Delta < 0 && alt)) { e.Handled = true; var u = VisualTreeHelper.GetParent(g) as UIElement; if (u != null) u.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = UIElement.MouseWheelEvent }); }
            };
        }
        public static T Bul<T>(DependencyObject o) where T : DependencyObject { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); if (c is T) return (T)c; var r = Bul<T>(c); if (r != null) return r; } return null; }

        public static DataGrid Izgara(Tablo t, double enCok = 480)
        {
            var g = new DataGrid { MaxHeight = enCok, FontSize = 13 }; for (int i = 0; i < t.Kolon.Length; i++) g.Columns.Add(new HucreSutun { No = i, Header = t.Kolon[i], Width = new DataGridLength(t.En != null && i < t.En.Length ? t.En[i] : 1, DataGridLengthUnitType.Star), MinWidth = t.En != null && i < t.En.Length && t.En[i] < 1 ? 62 : 84, CanUserSort = true, SortMemberPath = "x" });
            g.ItemsSource = new ListCollectionView(t.Satirlar);
            g.Sorting += (s, e) => { e.Handled = true; var k = (HucreSutun)e.Column; var yon = k.SortDirection == ListSortDirection.Descending ? ListSortDirection.Ascending : k.SortDirection == ListSortDirection.Ascending ? ListSortDirection.Descending : t.Satirlar.Any(r => r[k.No].S != null) ? ListSortDirection.Descending : ListSortDirection.Ascending; foreach (var c in g.Columns) c.SortDirection = null; k.SortDirection = yon; ((ListCollectionView)g.ItemsSource).CustomSort = new Siralayici { No = k.No, Yon = yon == ListSortDirection.Ascending ? 1 : -1 }; };
            TekerlekAktar(g); System.Windows.Automation.AutomationProperties.SetName(g, t.Baslik); return g;
        }
        public static UIElement TabloYap(Tablo t)
        {
            var sp = new StackPanel(); var ust = new DockPanel { Margin = new Thickness(18, 12, 12, 6) }; var sag = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top }; DockPanel.SetDock(sag, Dock.Right); DataGrid g = null;
            var sol = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; var bas = Yazi(t.Baslik, 16, "Yazi", true); sol.Children.Add(bas); if (!string.IsNullOrEmpty(t.Aciklama)) sol.Children.Add(Yazi(t.Aciklama, 13, "Ikincil"));
            if (t.Satirlar.Count > 0)
            {
                g = Izgara(t); if (t.Satirlar.Count > 12)
                {
                    var sz = new TextBox { Width = 170, Tag = "Süz", Margin = new Thickness(12, 0, 8, 0) }; sz.SetResourceReference(FrameworkElement.StyleProperty, "Girdi"); System.Windows.Automation.AutomationProperties.SetName(sz, t.Baslik + " tablosunu süz"); var say = Yazi(t.Satirlar.Count.ToString("N0", Y.TR) + " kayıt", 13, "Ikincil"); say.VerticalAlignment = VerticalAlignment.Center; say.TextWrapping = TextWrapping.NoWrap;
                    sz.TextChanged += (s, e) => { string q = sz.Text.Trim(); var v = (ListCollectionView)g.ItemsSource; if (q == "") v.Filter = null; else v.Filter = o => ((Hucre[])o).Any(h => h.M != null && Y.TR.CompareInfo.IndexOf(h.M, q, CompareOptions.IgnoreCase) >= 0); say.Text = v.Count.ToString("N0", Y.TR) + " kayıt"; }; sag.Children.Add(say); sag.Children.Add(sz);
                }
                var bt = Dugme("Excel'e aktar", () => { var d = new Microsoft.Win32.SaveFileDialog { FileName = DosyaAdi(t.Baslik) + ".csv", Filter = "Excel ile açılan tablo (CSV)|*.csv", InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) }; if (d.ShowDialog() == true) { File.WriteAllText(d.FileName, Rapor.Csv(t), new UTF8Encoding(true)); Y.Ac(d.FileName); } }); if (t.Satirlar.Count <= 12) bt.Margin = new Thickness(12, 0, 0, 0); sag.Children.Add(bt);
            }
            ust.Children.Add(sag); ust.Children.Add(sol); sp.Children.Add(ust); if (g != null) sp.Children.Add(g); else sp.Children.Add(Yazi(t.Bos, 14, "Ikincil", false, new Thickness(18, 2, 18, 8))); return Kutu(sp, new Thickness(0, 0, 0, 8));
        }
        public static string DosyaAdi(string s) { foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, ' '); return System.Text.RegularExpressions.Regex.Replace(s, @"\s+", " ").Trim(); }
        public static UIElement GrafikYap(Grafik g) { var sp = new StackPanel(); sp.Children.Add(Yazi(g.Baslik, 16, "Yazi", true)); if (!string.IsNullOrEmpty(g.Aciklama)) sp.Children.Add(Yazi(g.Aciklama, 13, "Ikincil")); sp.Children.Add(new GrafikCizim(g) { Margin = new Thickness(0, 14, 0, 0) }); return Kutu(sp); }
        public static UIElement NotYap(Not n, Action<string> eylem)
        {
            var d = new DockPanel(); if (!string.IsNullOrEmpty(n.Dugme)) { var b = Dugme(n.Dugme, () => eylem(n.Eylem)); b.Margin = new Thickness(16, 0, 0, 0); b.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(b, Dock.Right); d.Children.Add(b); }
            if (n.D >= Durum.Uyari) { var i = Yazi(Isaret(n.D), 15, DurumRenk(n.D), true, new Thickness(0, 0, 9, 0)); DockPanel.SetDock(i, Dock.Left); d.Children.Add(i); } var y = Yazi(n.Metin, 14); y.VerticalAlignment = VerticalAlignment.Center; d.Children.Add(y); return Kutu(d, new Thickness(18, 12, 12, 12));
        }
    }

    // Kartları sütunlara, en kısa sütuna ekleyerek dizer
    class SutunPanel : Panel
    {
        public double EnAz = 370, Ara = 14;
        int Say(double w) { return Math.Max(1, (int)((w + Ara) / (EnAz + Ara))); }
        protected override Size MeasureOverride(Size a) { double w = double.IsInfinity(a.Width) ? 900 : a.Width; return new Size(w, Diz(w, false)); }
        protected override Size ArrangeOverride(Size a) { Diz(a.Width, true); return a; }
        double Diz(double w, bool yerlestir)
        {
            int n = Math.Min(Say(w), Math.Max(1, InternalChildren.Count)); double en = (w - Ara * (n - 1)) / n; var y = new double[n];
            foreach (UIElement c in InternalChildren) { if (!yerlestir) c.Measure(new Size(en, double.PositiveInfinity)); int k = 0; for (int i = 1; i < n; i++) if (y[i] < y[k] - 1) k = i; if (yerlestir) c.Arrange(new Rect(k * (en + Ara), y[k], en, c.DesiredSize.Height)); y[k] += c.DesiredSize.Height + Ara; } return Math.Max(0, y.Max() - Ara);
        }
    }

    class AnaPencere : Window
    {
        readonly StackPanel gez = new StackPanel(); readonly Dictionary<string, RadioButton> dugmeler = new Dictionary<string, RadioButton>(); readonly ContentControl icerik = new ContentControl { Focusable = false }; readonly TextBlock baslik, aciklama; readonly TextBox ara; readonly Button yenile; ScrollViewer kaydir;
        public string Simdiki = ""; public bool GercektenKapat; CanliOlcer olcer = new CanliOlcer(); Thread olcThread; volatile bool dur; public Film Film; public bool VeriHazir; readonly Dictionary<string, double> konum = new Dictionary<string, double>();
        CanliSayfa canli;

        public AnaPencere()
        {
            Title = "PC Röntgeni"; Width = 1240; Height = 800; MinWidth = 860; MinHeight = 560; FontFamily = new FontFamily("Segoe UI"); FontSize = 14; WindowStartupLocation = WindowStartupLocation.CenterScreen; UseLayoutRounding = true; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display); Arayuz.Rk(this, BackgroundProperty, "Zemin"); Arayuz.Rk(this, ForegroundProperty, "Yazi");
            var wa = SystemParameters.WorkArea; if (Width > wa.Width) Width = wa.Width; if (Height > wa.Height) Height = wa.Height; try { using (var s = typeof(AnaPencere).Assembly.GetManifestResourceStream("simge.ico")) if (s != null) Icon = System.Windows.Media.Imaging.BitmapFrame.Create(s, System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad); } catch { }
            var kok = new Grid(); kok.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(236) }); kok.ColumnDefinitions.Add(new ColumnDefinition());
            // sol
            var sol = new DockPanel(); Arayuz.Rk(sol, Panel.BackgroundProperty, "Yan"); var ust = new StackPanel { Margin = new Thickness(20, 18, 16, 10) }; ust.Children.Add(new TextBlock { Text = "PC Röntgeni", FontFamily = Arayuz.Baslik, FontSize = 21, FontWeight = FontWeights.SemiBold }); ara = new TextBox { Tag = "Her yerde ara (Ctrl+F)", Margin = new Thickness(-4, 12, 0, 0) }; ara.SetResourceReference(StyleProperty, "Girdi"); System.Windows.Automation.AutomationProperties.SetName(ara, "Bütün bölümlerde ara"); ust.Children.Add(ara); DockPanel.SetDock(ust, Dock.Top); sol.Children.Add(ust);
            var alt = new StackPanel { Margin = new Thickness(8, 6, 8, 10) }; var tema = Arayuz.Dugme("", null, "SadeDugme"); tema.Content = Arayuz.Koyu ? "Açık renge geç" : "Koyu renge geç"; tema.Click += (s, e) => { Arayuz.Tema(!Arayuz.Koyu); Ayar.Koy("tema", Arayuz.Koyu ? "koyu" : "acik"); tema.Content = Arayuz.Koyu ? "Açık renge geç" : "Koyu renge geç"; }; alt.Children.Add(tema);
            if (!Y.Yonetici) alt.Children.Add(Arayuz.Dugme("Yönetici olarak aç", () => Eylem("yonetici"), "SadeDugme")); else alt.Children.Add(Arayuz.Yazi("Yönetici izniyle çalışıyor", 13, "Ikincil", false, new Thickness(14, 4, 0, 4))); DockPanel.SetDock(alt, Dock.Bottom); sol.Children.Add(alt);
            string gr = null; foreach (var b in Bolumler.L)
            {
                if (b.Grup != gr) { gez.Children.Add(Arayuz.Yazi(b.Grup, 12.5, "Ikincil", true, new Thickness(20, gr == null ? 2 : 14, 0, 4))); gr = b.Grup; }
                var r = new RadioButton { Content = b.Ad, Tag = b.Kod }; r.SetResourceReference(StyleProperty, "Gezinti"); r.Checked += (s, e) => Git((string)((RadioButton)s).Tag); dugmeler[b.Kod] = r; gez.Children.Add(r);
            }
            sol.Children.Add(new ScrollViewer { Content = gez, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); kok.Children.Add(sol);
            // sağ
            var sag = new DockPanel(); Grid.SetColumn(sag, 1); var bd = new DockPanel { Margin = new Thickness(28, 18, 24, 12) }; yenile = Arayuz.Dugme("Yenile", () => Yenile()); yenile.ToolTip = "Bu bölümü yeniden oku (F5)"; yenile.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(yenile, Dock.Right); bd.Children.Add(yenile);
            var bs = new StackPanel(); baslik = new TextBlock { FontFamily = Arayuz.Baslik, FontSize = 25, FontWeight = FontWeights.SemiBold }; aciklama = Arayuz.Yazi("", 14, "Ikincil"); bs.Children.Add(baslik); bs.Children.Add(aciklama); bd.Children.Add(bs); DockPanel.SetDock(bd, Dock.Top); sag.Children.Add(bd);
            kaydir = new ScrollViewer { Content = icerik, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false, Padding = new Thickness(28, 0, 16, 24) }; sag.Children.Add(kaydir); kok.Children.Add(sag); Content = kok;

            var gec = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) }; gec.Tick += (s, e) => { gec.Stop(); Ara(ara.Text.Trim()); }; ara.TextChanged += (s, e) => { gec.Stop(); gec.Start(); };
            PreviewKeyDown += (s, e) => { if (e.Key == Key.F5) { Yenile(); e.Handled = true; } else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { ara.Focus(); ara.SelectAll(); e.Handled = true; } else if (e.Key == Key.Escape && ara.Text != "") { ara.Text = ""; e.Handled = true; } };
            Closing += (s, e) => { if (!GercektenKapat && ArkaPlan.Gerek) { e.Cancel = true; Hide(); Program.PencereGorunur = false; icerik.Content = null; canli = null; Film = null; Nobetci.GizlendiBildir(); } };
            Closed += (s, e) => { dur = true; Application.Current.Shutdown(); };
            Loaded += (s, e) => Basla();
        }

        void Basla()
        {
            if (olcThread != null) return; olcThread = new Thread(OlcDongu) { IsBackground = true }; olcThread.Start(); dugmeler["ozet"].IsChecked = true;
            var t = new Thread(() =>
            {
                // önce filmin ihtiyacı olanlar, sonra sağlık ve diğer hafif bölümler
                var ilk = new Action[] { () => { var x = Veri.Cpu.D; }, () => { var x = Veri.Ram.D; }, () => { var x = Veri.Gpu.D; var y = Veri.Sis.D; }, () => { var x = Veri.Aygit.D; var y = Veri.Usb.D; var z = Veri.Ekran.D; }, () => { var x = Veri.Disk.D; }, () => { var x = Veri.Bat.D; }, () => { var w = Donanim.Wifi(); wifiAd = w == null ? null : w.Ad; } };
                System.Threading.Tasks.Parallel.ForEach(ilk, a => { try { a(); } catch (Exception e) { Y.Gunluk("ilk okuma", e); } }); VeriHazir = true; Ui(() => { if (Film != null) { Film.agAd = wifiAd; Film.Guncelle(true, null); } }); Karne.OtomatikKaydet();
                try { var b = Saglik.Bulgular.D; } catch (Exception e) { Y.Gunluk("sağlık", e); } Ui(() => { RozetYaz(); if (Simdiki == "ozet") Goster("ozet", false); });
                foreach (var b in Bolumler.L.Where(x => x.Oku != null && !x.Agir)) { if (dur) return; b.Getir(); } HepsiHazir = true;
            }) { IsBackground = true }; t.Start();
        }
        public volatile bool HepsiHazir; string wifiAd; public string WifiAd { get { return wifiAd; } }
        public void Ui(Action a) { Dispatcher.BeginInvoke(a, DispatcherPriority.Background); }
        void RozetYaz() { var b = Saglik.Bulgular.Hazir; if (b == null) return; int n = b.Count(x => x.D >= Durum.Uyari); var s = new DockPanel(); if (n > 0) { var r = Arayuz.Yazi(n.ToString(), 12.5, b.Any(x => x.D == Durum.Kotu) ? "Kotu" : "Uyari", true); r.ToolTip = n + " konu dikkat istiyor"; DockPanel.SetDock(r, Dock.Right); s.Children.Add(r); } s.Children.Add(new TextBlock { Text = "Sağlık kontrolü" }); s.MinWidth = 180; dugmeler["saglik"].Content = s; }

        void OlcDongu()
        {
            while (!dur)
            {
                string s = null; bool gor = false; try { Dispatcher.Invoke(new Action(() => { s = Simdiki; gor = IsVisible && WindowState != WindowState.Minimized; })); } catch { return; }
                if (gor && (s == "ozet" || s == "canli")) { var o = olcer.Olc(s == "canli", s == "canli"); Ui(() => { if (Simdiki == "ozet" && Film != null) Film.Guncelle(VeriHazir, o); else if (Simdiki == "canli" && canli != null) canli.Guncelle(o); }); }
                for (int i = 0; i < 10 && !dur; i++) Thread.Sleep(gor ? 100 : 250);
            }
        }

        public void YenidenGoster() { if (icerik.Content == null && Simdiki != "") { if (Simdiki == "ara") Ara(ara.Text.Trim()); else Goster(Simdiki, true); } }
        public void Ac(string kod) { if (ara.Text != "") { Simdiki = ""; ara.Text = ""; } if (dugmeler[kod].IsChecked == true) Git(kod); else dugmeler[kod].IsChecked = true; dugmeler[kod].BringIntoView(); }
        void Git(string kod) { if (Simdiki != "" && Simdiki != "ara") konum[Simdiki] = kaydir.VerticalOffset; Simdiki = kod; Goster(kod, true); }
        void Yenile()
        {
            if (Simdiki == "" || Simdiki == "ara") return; var b = Bolumler.Bul(Simdiki); Veri.Sifirla(); Saglik.Bulgular.Sifirla(); foreach (var x in Bolumler.L) if (x != b) x.Icerik = null;
            if (Simdiki == "ozet" || Simdiki == "canli") { VeriHazir = false; if (Film != null) Film.Guncelle(false, null); olcThreadBasla(); } else Oku(b, true);
        }
        // USB takıldı ya da çıkarıldı: açık sayfa ilgiliyse yerinde tazele
        public void AygitDegisti()
        {
            string k = Simdiki; if (k == "ozet") { if (VeriHazir) Goster(k, false); return; } if (k != "usb" && k != "aygit" && k != "cevre" && k != "disk") return; var b = Bolumler.Bul(k);
            new Thread(() => { b.Getir(true); Ui(() => { if (Simdiki == k) Goster(k, false); }); }) { IsBackground = true }.Start();
        }
        void olcThreadBasla() { new Thread(() => { foreach (var a in new Action[] { () => { var x = Veri.Cpu.D; }, () => { var x = Veri.Ram.D; }, () => { var x = Veri.Gpu.D; }, () => { var x = Veri.Sis.D; }, () => { var x = Veri.Usb.D; }, () => { var x = Veri.Ekran.D; }, () => { var x = Veri.Disk.D; }, () => { var x = Veri.Bat.D; }, () => { var x = Saglik.Bulgular.D; } }) try { a(); } catch { } VeriHazir = true; Ui(() => { RozetYaz(); if (Simdiki == "ozet") Goster("ozet", false); }); }) { IsBackground = true }.Start(); }

        void Oku(Bolum b, bool yenidenOku)
        {
            icerik.Content = Arayuz.Yazi(b.Agir ? "Okunuyor… Bu bölüm birkaç saniye sürebilir." : "Okunuyor…", 15, "Ikincil", false, new Thickness(2, 10, 0, 0)); yenile.IsEnabled = false;
            new Thread(() => { b.Getir(yenidenOku); Ui(() => { yenile.IsEnabled = true; if (Simdiki == b.Kod) Goster(b.Kod, false); }); }) { IsBackground = true }.Start();
        }
        void Goster(string kod, bool gecis)
        {
            var b = Bolumler.Bul(kod); baslik.Text = b.Ad; aciklama.Text = b.Aciklama; aciklama.Visibility = b.Aciklama == "" ? Visibility.Collapsed : Visibility.Visible; yenile.Visibility = kod == "canli" || kod == "araclar" || kod == "rapor" || kod == "hizlandir" || kod == "agtara" ? Visibility.Collapsed : Visibility.Visible; yenile.IsEnabled = true;
            canli = null; if (kod != "ozet") Film = null; if (gecis && (kod == "karakutu" || kod == "sure")) b.Icerik = null;      // kayıt sürdüğü için her açılışta yeniden oku
            if (kod == "ozet") { if (VeriHazir) { var s = Veri.Sis.D; baslik.Text = (s.Uretici + " " + s.Model).Trim() == "" ? "Özet" : (s.Uretici + " " + s.Model).Trim(); } icerik.Content = Sayfalar.Ozet(this); }
            else if (kod == "canli") { canli = new CanliSayfa(); icerik.Content = canli; } else if (kod == "araclar") icerik.Content = Sayfalar.Araclar(this); else if (kod == "rapor") icerik.Content = Sayfalar.RaporSayfa(this); else if (kod == "hizlandir") icerik.Content = HizlandirSayfa.Yap(this); else if (kod == "agtara") icerik.Content = AgSayfa.Yap(this); else if (b.Icerik == null) { Oku(b, false); return; } else icerik.Content = Sayfa(b);
            double k; kaydir.ScrollToVerticalOffset(gecis && konum.TryGetValue(kod, out k) ? k : gecis ? 0 : kaydir.VerticalOffset);
        }
        UIElement Sayfa(Bolum b)
        {
            var sp = new StackPanel { MaxWidth = 1500, HorizontalAlignment = HorizontalAlignment.Stretch }; SutunPanel sut = null; bool nobet = b.Kod == "usb";
            Action<UIElement> ek = e => { ((FrameworkElement)e).Margin = new Thickness(0, 0, 0, 14); sp.Children.Add(e); };
            if (b.Kod == "karakutu") sp.Children.Add(ArkaPlan.Kutu("karakutu", "Kara kutu kaydı", "Otuz saniyede bir işlemci, bellek, disk ve sıcaklık durumu ile açık programların adı bu bilgisayara yazılır. Otuz günden eskisi silinir.", "Kaydı tut"));
            if (b.Kod == "sure") sp.Children.Add(ArkaPlan.Kutu("sure", "Süre sayacı", "Önde duran programın adı ve süresi bu bilgisayara yazılır. Pencere başlığı, açılan site ve yazdıklarınız kaydedilmez.", "Süreyi say"));
            foreach (var o in b.Icerik)
            {
                var k = o as Kart; if (k != null) { if (b.Kod == "saglik") { ek(Sayfalar.SaglikKart(k, this)); continue; } if (sut == null) { sut = new SutunPanel(); ek(sut); } sut.Children.Add(Arayuz.KartYap(k, Eylem)); continue; } sut = null;
                if (o is Tablo) { ek(Arayuz.TabloYap((Tablo)o)); if (nobet) { nobet = false; sp.Children.Add(Nobetci.Ayarlar()); } } else if (o is Grafik) ek(Arayuz.GrafikYap((Grafik)o)); else if (o is Not) ek(Arayuz.NotYap((Not)o, Eylem));
            }
            return sp;
        }

        void Ara(string q)
        {
            if (q.Length < 2) { if (Simdiki == "ara") { var s = dugmeler.Values.FirstOrDefault(x => x.IsChecked == true); Git(s == null ? "ozet" : (string)s.Tag); } return; }
            if (Simdiki != "ara") { if (Simdiki != "") konum[Simdiki] = kaydir.VerticalOffset; Simdiki = "ara"; } canli = null; Film = null; var t = new Tablo("Sonuçlar", "Bölüm", "Konu", "Bilgi", "Değer") { Bos = "\"" + q + "\" bulunamadı.", Aciklama = "Bölüme gitmek için satıra çift tıklayın." }.Genislik(1.6, 2.2, 2.2, 5); var kodlar = new Dictionary<Hucre[], string>(); Func<string, bool> uy = s => s != null && Y.TR.CompareInfo.IndexOf(s, q, CompareOptions.IgnoreCase) >= 0;
            foreach (var b in Bolumler.L) { if (b.Icerik == null) continue; foreach (var o in b.Icerik) { var k = o as Kart; var tb = o as Tablo; if (k != null) foreach (var s in k.S.Where(x => uy(x.Ad) || uy(x.Deger) || uy(k.Baslik))) { t.Ekle(b.Ad, k.Baslik, s.Ad, s.Deger); kodlar[t.Satirlar.Last()] = b.Kod; } if (tb != null) foreach (var r in tb.Satirlar.Where(x => x.Any(h => uy(h.M))).Take(80)) { var e = r.First(h => uy(h.M)); t.Ekle(b.Ad, tb.Baslik, r[0].M, string.Join("  |  ", r.Skip(1).Where(h => !string.IsNullOrEmpty(h.M)).Select(h => h.M).ToArray())); kodlar[t.Satirlar.Last()] = b.Kod; } } }
            baslik.Text = "Arama"; aciklama.Text = "\"" + q + "\" için " + t.Satirlar.Count + " sonuç"; aciklama.Visibility = Visibility.Visible; yenile.Visibility = Visibility.Collapsed; var el = Arayuz.TabloYap(t); var gr = t.Satirlar.Count > 0 ? (DataGrid)((StackPanel)((Border)el).Child).Children[1] : null; if (gr != null) { gr.MaxHeight = 640; gr.MouseDoubleClick += (s, e) => { var r = gr.SelectedItem as Hucre[]; if (r != null && kodlar.ContainsKey(r)) Ac(kodlar[r]); }; }
            var sp = new StackPanel(); sp.Children.Add(el); var ok = Bolumler.L.Where(x => x.Oku != null && x.Icerik == null).ToList(); if (ok.Count > 0) { var n = Arayuz.NotYap(new Not { Metin = "Henüz açılmamış bölümlerde aranmadı: " + string.Join(", ", ok.Select(x => x.Ad).ToArray()) + ".", Dugme = "Hepsini oku ve ara", Eylem = "x" }, x => { aciklama.Text = "Bölümler okunuyor…"; new Thread(() => { foreach (var b in ok) b.Getir(); Ui(() => { if (Simdiki == "ara") Ara(ara.Text.Trim()); }); }) { IsBackground = true }.Start(); }); ((FrameworkElement)n).Margin = new Thickness(0, 14, 0, 0); sp.Children.Add(n); } icerik.Content = sp; kaydir.ScrollToTop();
        }

        public void Eylem(string e)
        {
            if (e == "yonetici")
            {
                try { Process.Start(new ProcessStartInfo(Program.Exe, "--yukseltildi" + (Simdiki != "" && Simdiki != "ara" ? " --bolum " + Simdiki : "")) { UseShellExecute = true, Verb = "runas" }); } catch (Win32Exception) { return; } GercektenKapat = true; Program.KilidiBirak(); Close();
            }
            else if (e.StartsWith("bolum:")) Ac(e.Substring(6));
            else if (e.StartsWith("kopyala:")) Arayuz.Panoya(e.Substring(8));
            else if (e.StartsWith("ac:")) { var p = e.Substring(3).Split('|'); Y.Ac(p[0], p.Length > 1 ? p[1] : ""); }
            else if (e == "karne-kaydet") { var d = new Microsoft.Win32.SaveFileDialog { FileName = Environment.MachineName + " " + DateTime.Now.ToString("yyyy-MM-dd") + ".karne", Filter = "Parça karnesi|*.karne", InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) }; if (d.ShowDialog(this) == true) { Karne.Yaz(d.FileName, Karne.Simdi()); Arayuz.Bildir("Karne kaydedildi:\n" + d.FileName); } }
            else if (e == "karne-sec") { var d = new Microsoft.Win32.OpenFileDialog { Filter = "Parça karnesi|*.karne|Bütün dosyalar|*.*" }; if (d.ShowDialog(this) == true) { var t = Karne.Fark("Seçilen karneye göre farklar", Karne.Oku(d.FileName), Karne.Simdi(), "Karşılaştırılan: " + Path.GetFileName(d.FileName)); var sp = new StackPanel(); sp.Children.Add(Arayuz.TabloYap(t)); sp.Children.Add(new Border { Height = 14 }); sp.Children.Add(Sayfa(Bolumler.Bul("karne"))); icerik.Content = sp; kaydir.ScrollToTop(); } }
        }
    }
}
