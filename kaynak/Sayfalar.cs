// Özel sayfalar: özet, canlı izleme, araçlar, rapor; arka plan nöbetçisi
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace PCRontgeni
{
    static class Sayfalar
    {
        static T Alt<T>(T e, double a = 14) where T : FrameworkElement { e.Margin = new Thickness(0, 0, 0, a); return e; }

        public static UIElement Ozet(AnaPencere p)
        {
            var sp = new StackPanel { MaxWidth = 1500 }; var f = new Film { agAd = p.WifiAd }; f.Tiklandi += p.Ac; p.Film = f; f.Guncelle(p.VeriHazir, null); sp.Children.Add(Alt(f));
            var sut = new SutunPanel { EnAz = 400 }; sp.Children.Add(Alt(sut)); var b = Saglik.Bulgular.Hazir;
            // dikkat isteyenler
            var k = new StackPanel(); if (b == null) { k.Children.Add(Arayuz.Yazi("Sağlık kontrolü yapılıyor…", 16, "Yazi", true)); k.Children.Add(Arayuz.Yazi("Diskler, günlükler ve sürücüler denetleniyor.", 14, "Ikincil")); }
            else
            {
                var s = b.Where(x => x.D >= Durum.Uyari).ToList(); k.Children.Add(Arayuz.Yazi(s.Count == 0 ? "Her şey yolunda görünüyor" : s.Count + " konu dikkat istiyor", 16, "Yazi", true, new Thickness(0, 0, 0, 6)));
                foreach (var x in (s.Count == 0 ? b.Where(y => y.D == Durum.Iyi) : s).Take(6)) { var bl = x.Bolum; k.Children.Add(BulguSatiri(x, () => p.Ac(bl), false)); } var t = Arayuz.Dugme("Bütün sonuçlar", () => p.Ac("saglik")); t.HorizontalAlignment = HorizontalAlignment.Left; t.Margin = new Thickness(0, 12, 0, 0); k.Children.Add(t);
            }
            sut.Children.Add(Arayuz.Kutu(k));
            if (p.VeriHazir)
            {
                var u = new StackPanel(); u.Children.Add(Arayuz.Yazi("Son takılıp çıkarılanlar", 16, "Yazi", true, new Thickness(0, 0, 0, 6))); var l = new List<Tuple<DateTime, string, string>>();
                foreach (var x in Veri.Usb.D.Where(x => !x.Dahili)) { if (x.Var && x.SonTakma.HasValue) l.Add(Tuple.Create(x.SonTakma.Value, x.Ad, "takıldı, " + x.Tur)); else if (x.SonCikarma.HasValue || x.SonTakma.HasValue) l.Add(Tuple.Create(x.SonCikarma ?? x.SonTakma.Value, x.Ad, (x.SonCikarma.HasValue ? "çıkarıldı, " : "son kez takıldı, ") + x.Tur)); }
                foreach (var x in l.OrderByDescending(x => x.Item1).Take(5)) { var d = new DockPanel { Margin = new Thickness(0, 5, 0, 5) }; var z = Arayuz.Yazi(Y.Once(x.Item1), 13, "Ikincil"); z.ToolTip = Y.Tarih(x.Item1); z.Margin = new Thickness(12, 1, 0, 0); DockPanel.SetDock(z, Dock.Right); d.Children.Add(z); var y = new StackPanel(); y.Children.Add(Arayuz.Yazi(x.Item2, 14)); y.Children.Add(Arayuz.Yazi(x.Item3, 13, "Ikincil")); d.Children.Add(y); u.Children.Add(d); }
                if (l.Count == 0) u.Children.Add(Arayuz.Yazi("Kayıtlı USB aygıtı yok.", 14, "Ikincil")); var t = Arayuz.Dugme("USB geçmişi", () => p.Ac("usb")); t.HorizontalAlignment = HorizontalAlignment.Left; t.Margin = new Thickness(0, 12, 0, 0); u.Children.Add(t); sut.Children.Add(Arayuz.Kutu(u));
            }
            var guc = Veri.Guc.Hazir; if (guc != null && guc.L.Count > 0)
            {
                var g = new Grafik { Baslik = "Son 14 günde günlük açık kalma süresi", Birim = " sa" }; for (int i = 13; i >= 0; i--) { var d = DateTime.Today.AddDays(-i); double v; guc.Gunluk.TryGetValue(d, out v); g.Etiket.Add(d.ToString("dd.MM")); g.Deger.Add(Math.Round(v, 2)); g.Ipucu.Add(d.ToString("d MMMM dddd", Y.TR) + ": " + (v > 0 ? Y.Sure(TimeSpan.FromHours(v)) : "kapalı")); }
                var c = guc.L.FirstOrDefault(x => x.Suruyor); var h = new StackPanel(); h.Children.Add(Arayuz.Yazi("Günde kaç saat açıktı", 16, "Yazi", true)); h.Children.Add(Arayuz.Yazi(c != null ? "Son 14 gün. Şu an " + Y.Sure(c.Sure) + " süredir açık." : "Son 14 gün", 13, "Ikincil")); h.Children.Add(new GrafikCizim(g) { Height = 170, Margin = new Thickness(0, 12, 0, 0) }); var t = Arayuz.Dugme("Açma ve kapama geçmişi", () => p.Ac("guc")); t.HorizontalAlignment = HorizontalAlignment.Left; t.Margin = new Thickness(0, 12, 0, 0); h.Children.Add(t); sut.Children.Add(Arayuz.Kutu(h));
            }
            return sp;
        }
        static UIElement BulguSatiri(Bulgu x, Action git, bool uzun)
        {
            var d = new DockPanel(); var i = Arayuz.Yazi(Arayuz.Isaret(x.D) == "" ? "i" : Arayuz.Isaret(x.D), 15, x.D == Durum.Bilgi ? "Ikincil" : Arayuz.DurumRenk(x.D), true); i.Width = 22; DockPanel.SetDock(i, Dock.Left); d.Children.Add(i); var s = new StackPanel(); s.Children.Add(Arayuz.Yazi(x.Baslik, 14)); if (uzun && x.Aciklama != "") s.Children.Add(Arayuz.Yazi(x.Aciklama, 13.5, "Ikincil")); d.Children.Add(s);
            var b = Arayuz.Dugme(null, git, "SadeDugme"); b.Content = d; b.Padding = new Thickness(6, 6, 8, 6); b.Margin = new Thickness(-6, 0, -8, 0); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; System.Windows.Automation.AutomationProperties.SetName(b, x.Baslik); if (!uzun && x.Aciklama != "") b.ToolTip = new TextBlock { Text = x.Aciklama, MaxWidth = 420, TextWrapping = TextWrapping.Wrap }; return b;
        }
        public static UIElement SaglikKart(Kart k, AnaPencere p)
        {
            var sp = new StackPanel(); sp.Children.Add(Arayuz.Yazi(k.Baslik, 16, "Yazi", true, new Thickness(0, 0, 0, 4))); foreach (var b in (Saglik.Bulgular.Hazir ?? new List<Bulgu>()).Where(x => x.D == k.D)) { var bl = b.Bolum; sp.Children.Add(BulguSatiri(b, () => p.Ac(bl), true)); } return Arayuz.Kutu(sp);
        }

        // ------------------------------------------------------------ araçlar
        public static UIElement Araclar(AnaPencere p)
        {
            var sp = new StackPanel { MaxWidth = 1500 }; Action<string, SutunPanel> grup = (ad, s) => { sp.Children.Add(Arayuz.Yazi(ad, 17, "Yazi", true, new Thickness(0, 4, 0, 10))); sp.Children.Add(Alt(s, 22)); };
            Func<string, string, string, Action, UIElement> kart = (ad, ac, dg, a) => { var d = new DockPanel(); var b = Arayuz.Dugme(dg, a); b.VerticalAlignment = VerticalAlignment.Center; b.Margin = new Thickness(14, 0, 0, 0); DockPanel.SetDock(b, Dock.Right); d.Children.Add(b); var y = new StackPanel(); y.Children.Add(Arayuz.Yazi(ad, 15, "Yazi", true)); y.Children.Add(Arayuz.Yazi(ac, 13.5, "Ikincil")); d.Children.Add(y); return Arayuz.Kutu(d, new Thickness(18, 12, 14, 14)); };
            var t1 = new SutunPanel { EnAz = 400 };
            // Her test penceresinden yalnız bir tane açılır; açıksa öne gelir
            t1.Children.Add(kart("Klavye testi", "Bastığınız tuş ekranda işaretlenir. Çalışmayan tuşu ve hangi klavyeden geldiğini gösterir.", "Başlat", () => TestPencere.Tek<KlavyeTesti>(p))); t1.Children.Add(kart("Fare testi", "Tuşlar, tekerlek ve istemsiz çift tıklama.", "Başlat", () => TestPencere.Tek<FareTesti>(p)));
            t1.Children.Add(kart("Ekran testi", "Tam ekran düz renklerle ölü piksel ve leke arayın.", "Başlat", () => new EkranTesti().ShowDialog())); t1.Children.Add(kart("Hoparlör testi", "Sağ ve sol kanaldan ses çalar.", "Başlat", () => TestPencere.Tek<SesTesti>(p)));
            t1.Children.Add(kart("Mikrofon testi", "Mikrofonun ses düzeyini canlı gösterir. Kayıt yapmaz.", "Başlat", () => TestPencere.Tek<MikrofonTesti>(p))); if (Y.Win10) t1.Children.Add(kart("Kamera testi", "Windows'un Kamera uygulamasını açar.", "Aç", () => Y.Ac("microsoft.windows.camera:")));
            grup("Donanım testleri", t1); var t2 = new SutunPanel { EnAz = 400 };
            t2.Children.Add(kart("Disk hız testi", "Seçtiğiniz sürücüde okuma ve yazma hızını ölçer. Geçici dosyayı sonunda siler.", "Başlat", () => TestPencere.Tek<DiskTesti>(p))); t2.Children.Add(kart("İşlemci ve bellek hızı", "Tek çekirdek, bütün çekirdekler ve bellek kopyalama. Sonuçları saklar, zamanla karşılaştırırsınız.", "Başlat", () => TestPencere.Tek<HizTesti>(p)));
            t2.Children.Add(kart("İnternet testi", "Modeme ve internete gecikme, indirme ve yükleme hızı; isterseniz paketinizle karşılaştırma ve rapor. Ölçüm için Cloudflare'in hız testi sunucusuna bağlanır.", "Başlat", () => TestPencere.Tek<AgTesti>(p))); t2.Children.Add(kart("Büyük dosya bulucu", "Diskte en çok yer kaplayan dosya ve klasörler. Hiçbir şeyi silmez.", "Başlat", () => TestPencere.Tek<BuyukDosya>(p))); grup("Hız ve yer", t2);
            // ms-settings: Windows 10'dan önce yok; orada Denetim Masası karşılığı açılır
            var w = new WrapPanel(); foreach (var s in new[] { "Aygıt Yöneticisi|devmgmt.msc", "Disk Yönetimi|diskmgmt.msc", "Disk Temizleme|cleanmgr.exe", "Görev Yöneticisi|taskmgr.exe", "Olay Görüntüleyicisi|eventvwr.msc", "Güvenilirlik geçmişi|perfmon.exe|/rel", "Bellek Tanılama|mdsched.exe", "Güç Seçenekleri|powercfg.cpl", "Ağ Bağlantıları|ncpa.cpl", "Ses ayarları|mmsys.cpl", "Yazıcılar|control.exe|printers", "Sistem bilgisi|msinfo32.exe", "DirectX tanılama|dxdiag.exe", "Hizmetler|services.msc", "Kaynak İzleyicisi|resmon.exe", "Windows Update|ms-settings:windowsupdate", "Programlar|appwiz.cpl" }) { var x = s.Split('|'); var b = Arayuz.Dugme(x[0], () => { if (x[1].StartsWith("ms-settings:")) Y.AyarAc(x[1], "control.exe|/name Microsoft.WindowsUpdate"); else Y.Ac(x[1], x.Length > 2 ? x[2] : ""); }); b.Margin = new Thickness(0, 0, 8, 8); w.Children.Add(b); }
            sp.Children.Add(Arayuz.Yazi("Windows'un kendi araçları", 17, "Yazi", true, new Thickness(0, 4, 0, 10))); sp.Children.Add(w); return sp;
        }

        // ------------------------------------------------------------ rapor
        // Rapor hazırlanırken sayfadan çıkıp dönülse de ikinci rapor başlatılmasın; bitince o an görünen sayfa güncellenir
        static volatile bool raporSuruyor; static string raporDurum = ""; static TextBlock aktifDr; static WrapPanel aktifDg;
        public static UIElement RaporSayfa(AnaPencere p)
        {
            var sp = new StackPanel { MaxWidth = 820, HorizontalAlignment = HorizontalAlignment.Left }; var ic = new StackPanel(); var giz = new CheckBox { Content = new TextBlock { Text = "Kişisel bilgileri gizle: seri numaraları, IP ve MAC adresleri, ağ, kullanıcı ve klasör adları", TextWrapping = TextWrapping.Wrap }, IsChecked = true }; var gec = new CheckBox { Content = "Geçmişi de ekle: USB, açma ve kapama, program kullanımı, son dosyalar, hatalar", IsChecked = false, Margin = new Thickness(0, 12, 0, 0) };
            ic.Children.Add(Arayuz.Yazi("Raporda ne olsun", 16, "Yazi", true, new Thickness(0, 0, 0, 12))); ic.Children.Add(giz); ic.Children.Add(gec); ic.Children.Add(Arayuz.Yazi("Raporu başkasına verecekseniz ilk kutuyu açık bırakın. O zaman son açılan dosyalar rapora hiç girmez; aygıt ve program adları görünür.", 13.5, "Ikincil", false, new Thickness(0, 12, 0, 10)));
            // kullanıcının ayrıca gizlemek istediği sözcükler (yalnız "gizle" açıkken uygulanır)
            var ekp = new DockPanel { Margin = new Thickness(0, 0, 0, 16) }; var ekl = Arayuz.Yazi("Ayrıca gizle:", 13.5); ekl.VerticalAlignment = VerticalAlignment.Center; ekl.Margin = new Thickness(0, 0, 10, 0); DockPanel.SetDock(ekl, Dock.Left); ekp.Children.Add(ekl); var ekt = new TextBox { Text = Ayar.Al("gizle_ek"), Tag = "virgülle ayırın: şirket adı, oda numarası, takma ad…" }; ekt.SetResourceReference(FrameworkElement.StyleProperty, "Girdi"); System.Windows.Automation.AutomationProperties.SetName(ekt, "Raporda ayrıca gizlenecek sözcükler, virgülle ayırın"); ekt.LostFocus += (s, e) => { string v = (ekt.Text ?? "").Replace("\r", "").Replace("\n", ",").Trim(); if (v != Ayar.Al("gizle_ek")) Ayar.Koy("gizle_ek", v); }; ekp.Children.Add(ekt); ic.Children.Add(ekp);
            var dr = Arayuz.Yazi(raporSuruyor ? raporDurum : "", 13.5, "Ikincil", false, new Thickness(0, 12, 0, 0)); var dg = new WrapPanel { IsEnabled = !raporSuruyor }; aktifDr = dr; aktifDg = dg;
            Action<string, string, string, Func<bool, bool, Action<string>, string>> kaydet = (ad, uz, sz, yap) =>
            {
                if (raporSuruyor) return; Ayar.Koy("gizle_ek", (ekt.Text ?? "").Replace("\r", "").Replace("\n", ",").Trim());
                var d = new Microsoft.Win32.SaveFileDialog { FileName = ad + " " + DateTime.Now.ToString("yyyy-MM-dd") + uz, Filter = sz, InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) }; if (d.ShowDialog(p) != true) return; bool a = giz.IsChecked == true, b = gec.IsChecked == true; raporSuruyor = true; raporDurum = "Hazırlanıyor…"; aktifDg.IsEnabled = false;
                new Thread(() => { string h = null; try { string m = yap(a, b, s => p.Ui(() => { raporDurum = "Hazırlanıyor: " + s; aktifDr.Text = raporDurum; })); File.WriteAllText(d.FileName, m, new UTF8Encoding(true)); } catch (Exception e) { h = e.Message; } p.Ui(() => { raporSuruyor = false; aktifDg.IsEnabled = true; aktifDr.Text = h == null ? "Kaydedildi: " + d.FileName : "Kaydedilemedi: " + h; if (h == null) Y.Ac(d.FileName); }); }) { IsBackground = true }.Start();
            };
            var b1 = Arayuz.Dugme("HTML raporu kaydet", () => kaydet("PC Röntgeni raporu", ".html", "Tarayıcıda açılan rapor (HTML)|*.html", Rapor.Html), "AnaDugme"); b1.Margin = new Thickness(0, 0, 8, 8); var b2 = Arayuz.Dugme("Düz metin kaydet", () => kaydet("PC Röntgeni raporu", ".txt", "Metin dosyası|*.txt", Rapor.Metin)); b2.Margin = new Thickness(0, 0, 8, 8); dg.Children.Add(b1); dg.Children.Add(b2); ic.Children.Add(dg); ic.Children.Add(dr); sp.Children.Add(Alt(Arayuz.Kutu(ic)));
            // satış / servis raporu: geçmiş ve kişisel kullanım olmadan, parçalar ve sağlıkları
            var sv = new StackPanel(); sv.Children.Add(Arayuz.Yazi("Satış ya da servis raporu", 16, "Yazi", true)); sv.Children.Add(Arayuz.Yazi("Bilgisayarı satarken ya da servise verirken: parçalar, disk ve batarya aşınması, bellek yükseltme bilgisi, Windows durumu. Kullanım geçmişi girmez; seri numaraları yukarıdaki kutu açıksa gizlenir. Yazdırmaya uygundur.", 13.5, "Ikincil", false, new Thickness(0, 0, 0, 12)));
            var b3 = Arayuz.Dugme("Satış / servis raporu kaydet", () => kaydet("Bilgisayar durum raporu", ".html", "Tarayıcıda açılan rapor (HTML)|*.html", Rapor.Servis)); b3.HorizontalAlignment = HorizontalAlignment.Left; var dg2 = new WrapPanel(); dg2.Children.Add(b3); sv.Children.Add(dg2); dg.IsEnabledChanged += (s, e) => dg2.IsEnabled = dg.IsEnabled; dg2.IsEnabled = dg.IsEnabled; sp.Children.Add(Alt(Arayuz.Kutu(sv)));
            var k = new StackPanel(); k.Children.Add(Arayuz.Yazi("Kısa özet", 16, "Yazi", true)); k.Children.Add(Arayuz.Yazi("Satış ilanına ya da servise mesaj olarak yapıştırmak için. Seri numarası içermez.", 13.5, "Ikincil", false, new Thickness(0, 0, 0, 10))); var m1 = new TextBox { FontSize = 14, AcceptsReturn = true }; m1.SetResourceReference(FrameworkElement.StyleProperty, "Deger"); m1.Text = p.VeriHazir ? Rapor.KisaOzet() : "Parçalar okunuyor, birazdan bu sayfayı yeniden açın."; k.Children.Add(m1); var kb = Arayuz.Dugme("Kopyala", null); kb = Arayuz.Dugme("Kopyala", () => { Arayuz.Panoya(m1.Text); kb.Content = "Kopyalandı"; }); kb.HorizontalAlignment = HorizontalAlignment.Left; kb.Margin = new Thickness(0, 12, 0, 0); k.Children.Add(kb); sp.Children.Add(Alt(Arayuz.Kutu(k))); return sp;
        }
    }

    // ---------------------------------------------------------------- canlı izleme
    class CanliSayfa : StackPanel
    {
        readonly Dictionary<string, Tuple<TextBlock, TextBlock, CanliCizgi>> k = new Dictionary<string, Tuple<TextBlock, TextBlock, CanliCizgi>>(); readonly SutunPanel sut = new SutunPanel { EnAz = 250 }; readonly UniformGrid cek = new UniformGrid { Rows = 1 }; readonly List<ProgressBar> cb = new List<ProgressBar>(); readonly DataGrid g; readonly Tablo t; readonly TextBox suz; List<Surec> son = new List<Surec>(); int sayac; readonly TextBlock say; FrameworkElement gpu; string siraAd = "Bellek"; bool azalan = true;
        FrameworkElement Kutu(string kod, string ad, double tavan, bool iki, Func<double, string> bicim, string a = "", string b = "")
        {
            var sp = new StackPanel(); var d = new DockPanel(); var v = new TextBlock { FontFamily = Arayuz.Baslik, FontSize = 22, FontWeight = FontWeights.SemiBold }; DockPanel.SetDock(v, Dock.Right); d.Children.Add(v); var ba = Arayuz.Yazi(ad, 15, "Yazi", true); ba.VerticalAlignment = VerticalAlignment.Center; d.Children.Add(ba); sp.Children.Add(d); var al = Arayuz.Yazi(" ", 13, "Ikincil"); if (iki) { var le = new WrapPanel(); foreach (var x in new[] { Tuple.Create("Seri1", a), Tuple.Create("Seri2", b) }) { var c = new Border { Width = 14, Height = 3, CornerRadius = new CornerRadius(1.5), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 6, 0) }; c.SetResourceReference(Border.BackgroundProperty, x.Item1); le.Children.Add(c); le.Children.Add(Arayuz.Yazi(x.Item2, 13, "Ikincil", false, new Thickness(0, 0, 14, 0))); } sp.Children.Add(le); } else sp.Children.Add(al);
            var cz = new CanliCizgi { Tavan = tavan, Iki = iki, Bicim = bicim, AdA = a, AdB = b, Margin = new Thickness(0, 10, 0, 0) }; System.Windows.Automation.AutomationProperties.SetName(cz, ad + " son 60 saniye"); sp.Children.Add(cz); k[kod] = Tuple.Create(v, al, cz); var ku = Arayuz.Kutu(sp); sut.Children.Add(ku); return ku;
        }
        public CanliSayfa()
        {
            MaxWidth = 1500; Func<double, string> yz = v => "%" + v.ToString("0"), hz = v => Y.Boyut(v) + "/sn"; Kutu("cpu", "İşlemci", 100, false, yz); Kutu("ram", "Bellek", 100, false, yz); Kutu("disk", "Disk meşguliyeti", 100, false, yz); Kutu("hiz", "Disk hızı", 0, true, hz, "okuma", "yazma"); Kutu("ag", "Ağ", 0, true, hz, "indirme", "yükleme"); gpu = Kutu("gpu", "Ekran kartı", 100, false, yz); sut.Margin = new Thickness(0, 0, 0, 14); Children.Add(sut);
            var c = new StackPanel(); c.Children.Add(Arayuz.Yazi("İş parçacıkları", 15, "Yazi", true, new Thickness(0, 0, 0, 10))); c.Children.Add(cek); var ck = Arayuz.Kutu(c); ck.Margin = new Thickness(0, 0, 0, 14); Children.Add(ck);
            t = new Tablo("Çalışan programlar", "Program", "İşlemci", "Bellek", "PID").Genislik(5, 1, 1.2, .8); g = new DataGrid { MaxHeight = 460, FontSize = 13, SelectionMode = DataGridSelectionMode.Single }; Func<string, string, double, bool, DataGridColumn> ko = (ad, yol, en, sag) => { var x = new DataGridTextColumn { Header = ad, Binding = new Binding(yol), Width = new DataGridLength(en, DataGridLengthUnitType.Star), SortMemberPath = ad }; return x; }; g.Columns.Add(ko("Program", "Ad", 5, false)); g.Columns.Add(ko("İşlemci", "CpuY", 1, true)); g.Columns.Add(ko("Bellek", "RamY", 1.2, true)); g.Columns.Add(ko("PID", "Pid", .8, true)); g.Columns[2].SortDirection = System.ComponentModel.ListSortDirection.Descending;
            g.Sorting += (s, e) => { e.Handled = true; string ad = e.Column.SortMemberPath; if (ad == siraAd) azalan = !azalan; else { siraAd = ad; azalan = ad != "Program"; } foreach (var x in g.Columns) x.SortDirection = null; e.Column.SortDirection = azalan ? System.ComponentModel.ListSortDirection.Descending : System.ComponentModel.ListSortDirection.Ascending; Ciz(); }; Arayuz.TekerlekAktar(g);
            var sp = new StackPanel(); var u = new DockPanel { Margin = new Thickness(18, 12, 12, 6) }; var sa = new StackPanel { Orientation = Orientation.Horizontal }; DockPanel.SetDock(sa, Dock.Right); say = Arayuz.Yazi("", 13, "Ikincil"); say.VerticalAlignment = VerticalAlignment.Center; suz = new TextBox { Width = 160, Tag = "Süz", Margin = new Thickness(12, 0, 8, 0) }; suz.SetResourceReference(StyleProperty, "Girdi"); System.Windows.Automation.AutomationProperties.SetName(suz, "Programları süz"); suz.TextChanged += (s, e) => Ciz(); var yer = Arayuz.Dugme("Dosya yeri", () => { var x = g.SelectedItem as SurecSatir; if (x == null) { Arayuz.Bildir("Önce listeden bir program seçin."); return; } string f = null; try { f = Process.GetProcessById(x.Pid).MainModule.FileName; } catch { } if (f == null) Arayuz.Bildir("Bu programın yeri okunamadı; yönetici izni gerekebilir."); else Process.Start("explorer.exe", "/select,\"" + f + "\""); }); yer.Margin = new Thickness(0, 0, 8, 0); var kap = Arayuz.Dugme("Sonlandır", Sonlandir); sa.Children.Add(say); sa.Children.Add(suz); sa.Children.Add(yer); sa.Children.Add(kap); u.Children.Add(sa); var bb = Arayuz.Yazi(t.Baslik, 16, "Yazi", true); bb.VerticalAlignment = VerticalAlignment.Center; u.Children.Add(bb); sp.Children.Add(u); sp.Children.Add(g); Children.Add(Arayuz.Kutu(sp, new Thickness(0, 0, 0, 8)));
        }
        public class SurecSatir { public string Ad { get; set; } public int Pid { get; set; } public string CpuY { get; set; } public string RamY { get; set; } }
        void Sonlandir()
        {
            var x = g.SelectedItem as SurecSatir; if (x == null) { Arayuz.Bildir("Önce listeden bir program seçin."); return; } if (MessageBox.Show(x.Ad + " (PID " + x.Pid + ") kapatılsın mı?\n\nBu programda kaydedilmemiş bilgiler kaybolur.", "Programı sonlandır", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            try { var p = Process.GetProcessById(x.Pid); if (!p.ProcessName.Equals(Path.GetFileNameWithoutExtension(x.Ad), StringComparison.OrdinalIgnoreCase) && !x.Ad.StartsWith(p.ProcessName, StringComparison.OrdinalIgnoreCase)) { Arayuz.Bildir("Bu program zaten kapanmış."); return; } p.Kill(); } catch (ArgumentException) { Arayuz.Bildir("Bu program zaten kapanmış."); } catch (Exception e) { Arayuz.Bildir("Kapatılamadı: " + e.Message); }
        }
        void Yaz(string ad, string v, string alt, double a, double b = 0) { var x = k[ad]; x.Item1.Text = v; if (alt != null) x.Item2.Text = alt; x.Item3.Ekle(a, b); }
        public void Guncelle(Olcum o)
        {
            Yaz("cpu", "%" + o.Cpu.ToString("0"), o.SurecSayisi + " işlem çalışıyor", o.Cpu); Yaz("ram", "%" + o.RamYuzde.ToString("0"), Y.Boyut(o.RamKul) + " / " + Y.Boyut(o.RamTop), o.RamYuzde); Yaz("disk", "%" + o.DiskYuzde.ToString("0"), "en meşgul diskin çalışma oranı", o.DiskYuzde); Yaz("hiz", Y.Boyut(o.DiskOku + o.DiskYaz) + "/sn", null, o.DiskOku, o.DiskYaz); Yaz("ag", Y.Boyut(o.AgIndir + o.AgYukle) + "/sn", null, o.AgIndir, o.AgYukle); if (o.Gpu < 0) gpu.Visibility = Visibility.Collapsed; else { gpu.Visibility = Visibility.Visible; Yaz("gpu", "%" + o.Gpu.ToString("0"), "en yoğun birimin kullanımı", o.Gpu); }
            if (cb.Count != o.Cekirdek.Length) { cek.Children.Clear(); cb.Clear(); cek.Rows = (o.Cekirdek.Length + 15) / 16; for (int i = 0; i < o.Cekirdek.Length; i++) { var s = new StackPanel { Margin = new Thickness(0, 0, 10, 4) }; s.Children.Add(Arayuz.Yazi((i + 1).ToString(), 12.5, "Ikincil", false, new Thickness(0, 0, 0, 3))); var p = new ProgressBar { Maximum = 100 }; System.Windows.Automation.AutomationProperties.SetName(p, "İş parçacığı " + (i + 1)); s.Children.Add(p); cb.Add(p); cek.Children.Add(s); } } for (int i = 0; i < cb.Count; i++) cb[i].Value = o.Cekirdek[i];
            if (o.Surecler.Count > 0) { son = o.Surecler; if (sayac++ % 2 == 0) Ciz(); }
        }
        void Ciz()
        {
            string q = suz.Text.Trim(); IEnumerable<Surec> l = q == "" ? son : son.Where(x => x.Ad.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0); Func<Surec, IComparable> a = x => siraAd == "Program" ? (IComparable)x.Ad.ToLowerInvariant() : siraAd == "İşlemci" ? x.Cpu : siraAd == "PID" ? (IComparable)x.Pid : x.Ram; var r = (azalan ? l.OrderByDescending(a) : l.OrderBy(a)).Select(x => new SurecSatir { Ad = x.Ad, Pid = x.Pid, CpuY = x.Cpu < .05 ? "" : "%" + x.Cpu.ToString("0.0", Y.TR), RamY = Y.Boyut(x.Ram) }).ToList();
            var se = g.SelectedItem as SurecSatir; var sv = Arayuz.Bul<ScrollViewer>(g); double of = sv == null ? 0 : sv.VerticalOffset; g.ItemsSource = r; if (se != null) g.SelectedItem = r.FirstOrDefault(x => x.Pid == se.Pid); if (sv != null && of > 0) sv.ScrollToVerticalOffset(of); say.Text = r.Count + " kayıt";
        }
    }

    // ---------------------------------------------------------------- USB nöbetçisi
    static class Nobetci
    {
        static HwndSource kaynak; static System.Windows.Forms.NotifyIcon simge; static DispatcherTimer gec; static Dictionary<string, string[]> onceki; static bool calisiyor, tekrar, bildirildi;
        public static string Dosya { get { return Path.Combine(Y.VeriKlasoru, "aygit_gunlugu.tsv"); } }
        public static void Baslat()
        {
            kaynak = new HwndSource(new HwndSourceParameters("PC Röntgeni nöbet") { Width = 0, Height = 0, WindowStyle = 0 }); kaynak.AddHook(Kanca); gec = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1300) }; gec.Tick += (s, e) => { gec.Stop(); Denetle(); }; gec.Start();
            if (ArkaPlan.Gerek) SimgeGoster();
        }
        static IntPtr Kanca(IntPtr h, int m, IntPtr w, IntPtr l, ref bool ok) { if (m == 0x219 && (int)w.ToInt64() == 7) { gec.Stop(); gec.Start(); } return IntPtr.Zero; }
        public static Dictionary<string, string[]> Takililar(List<Aygit> a) { var d = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase); foreach (var u in Aygitlar.UsbGecmisi(a)) if (u.Var) d[u.Id] = new[] { u.Ad, u.Tur }; return d; }
        static void Denetle()
        {
            if (calisiyor) { tekrar = true; return; } calisiyor = true; var disp = Application.Current.Dispatcher;
            ThreadPool.QueueUserWorkItem(z =>
            {
                var ol = new List<string[]>(); try { var y = Takililar(Aygitlar.Oku()); if (onceki != null) { foreach (var x in y) if (!onceki.ContainsKey(x.Key)) ol.Add(new[] { "Takıldı", x.Value[0], x.Value[1] }); foreach (var x in onceki) if (!y.ContainsKey(x.Key)) ol.Add(new[] { "Çıkarıldı", x.Value[0], x.Value[1] }); } onceki = y; if (ol.Count > 0 && Ayar.Al("aygit_gunlugu") != "0") { Directory.CreateDirectory(Y.VeriKlasoru); File.AppendAllLines(Dosya, ol.Select(o => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\t" + string.Join("\t", o.Select(s => s.Replace('\t', ' ')).ToArray())), Encoding.UTF8); Y.Kirp(Dosya, 1 << 20); } if (ol.Count > 0) { Veri.Aygit.Yenile(); Veri.Usb.Yenile(); Veri.Takma.Yenile(); Veri.Disk.Yenile(); } } catch (Exception e) { Y.Gunluk("nöbet", e); }
                disp.BeginInvoke(new Action(() => { calisiyor = false; if (tekrar) { tekrar = false; gec.Start(); } if (ol.Count == 0) return; foreach (string k in new[] { "usb", "aygit", "cevre", "disk" }) Bolumler.Bul(k).Icerik = null; if (simge != null && simge.Visible) simge.ShowBalloonTip(4000, ol[0][0] + ": " + ol[0][1], ol[0][2] + (ol.Count > 1 ? " ve " + (ol.Count - 1) + " aygıt daha" : ""), System.Windows.Forms.ToolTipIcon.Info); Program.Olay(ol); }));
            });
        }
        public static void SimgeGoster()
        {
            if (simge == null)
            {
                simge = new System.Windows.Forms.NotifyIcon { Text = "PC Röntgeni arka planda çalışıyor" }; try { using (var s = typeof(Nobetci).Assembly.GetManifestResourceStream("simge.ico")) simge.Icon = new System.Drawing.Icon(s, 16, 16); } catch { simge.Icon = System.Drawing.SystemIcons.Application; }
                var m = new System.Windows.Forms.ContextMenuStrip(); m.Items.Add("PC Röntgeni'ni aç", null, (s, e) => Program.PencereAc()); m.Items.Add("Tamamen kapat", null, (s, e) => Program.Kapat()); simge.ContextMenuStrip = m; simge.MouseClick += (s, e) => { if (e.Button == System.Windows.Forms.MouseButtons.Left) Program.PencereAc(); };
            }
            simge.Visible = true;
        }
        public static void GizlendiBildir() { SimgeGoster(); if (!bildirildi) { bildirildi = true; simge.ShowBalloonTip(5000, "PC Röntgeni arka planda", "Açtığınız kayıtlar sürüyor. Durdurmak için simgeye sağ tıklayın.", System.Windows.Forms.ToolTipIcon.Info); } }
        public static void Kapat() { if (simge != null) { simge.Visible = false; simge.Dispose(); simge = null; } }
        public static UIElement Ayarlar() { return ArkaPlan.Kutu("arkaplan", "Nöbet", "Program açıkken takılan ve çıkarılan her aygıt ayrıca kaydedilir. Pencere kapalıyken de sürsün isterseniz açın.", "Pencereyi kapatınca arka planda nöbete devam et"); }
        public static void Bildir(string baslik, string metin) { Application.Current.Dispatcher.BeginInvoke(new Action(() => { if (simge != null && simge.Visible) simge.ShowBalloonTip(6000, baslik, metin, System.Windows.Forms.ToolTipIcon.Info); })); }
    }
}
