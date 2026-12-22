// Hızlandır sayfası: başlangıç programlarını aç/kapat, geçici dosya temizliği. Hiçbir şey sormadan değişmez.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace PCRontgeni
{
    class CopDosya { public string Yol; public long Boy; public DateTime T; }
    class CopTur { public string Kod, Ad, Aciklama, Engel = ""; public List<string> Kokler = new List<string>(); public List<CopDosya> L = new List<CopDosya>(); public long Boy; public bool Kutu; }

    static class Temizlik
    {
        [StructLayout(LayoutKind.Sequential)] struct SHQUERYRBINFO { public int cb; public long boy, adet; } [StructLayout(LayoutKind.Sequential, Pack = 1)] struct SHQUERYRBINFO32 { public int cb; public long boy, adet; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHQueryRecycleBinW")] static extern int Sorgu64(string k, ref SHQUERYRBINFO i); [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHQueryRecycleBinW")] static extern int Sorgu32(string k, ref SHQUERYRBINFO32 i); [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHEmptyRecycleBinW(IntPtr h, string k, uint b);
        public const int GUN = 7;
        static bool Baglanti(FileAttributes a) { return (a & FileAttributes.ReparsePoint) != 0; }

        // Kısayol klasörlerin (junction) içine girmeden dosyaları toplar
        static void Gez(DirectoryInfo d, List<CopDosya> l, ref DateTime enYeni, ref bool okunamadi, int der = 0)
        {
            if (der > 60) { okunamadi = true; return; } FileSystemInfo[] e; try { e = d.GetFileSystemInfos(); } catch { okunamadi = true; return; }
            foreach (var x in e) try { if (Baglanti(x.Attributes)) { okunamadi = true; continue; } var t = x.CreationTime > x.LastWriteTime ? x.CreationTime : x.LastWriteTime; if (t > enYeni) enYeni = t; var alt = x as DirectoryInfo; if (alt != null) { Gez(alt, l, ref enYeni, ref okunamadi, der + 1); continue; } l.Add(new CopDosya { Yol = x.FullName, Boy = ((FileInfo)x).Length, T = t }); } catch { okunamadi = true; }
        }
        // Temp: en üstteki her dosya/klasör tek parça sayılır; içinde yeni ya da okunamayan bir şey varsa hepsi bırakılır
        public static List<CopDosya> EskiGecici(string kok, int gun)
        {
            var r = new List<CopDosya>(); var sinir = DateTime.Now.AddDays(-gun); var acik = Process.GetProcesses().Select(x => { try { return EkranSuresi.Yol((uint)x.Id); } catch { return null; } }).Where(x => x != null).ToList(); FileSystemInfo[] e; try { e = new DirectoryInfo(kok).GetFileSystemInfos(); } catch { return r; }
            foreach (var x in e) try { if (Baglanti(x.Attributes)) continue; var t = x.CreationTime > x.LastWriteTime ? x.CreationTime : x.LastWriteTime; if (t > sinir) continue; var d = x as DirectoryInfo; if (d == null) { r.Add(new CopDosya { Yol = x.FullName, Boy = ((FileInfo)x).Length, T = t }); continue; } if (acik.Any(y => y.StartsWith(d.FullName + "\\", StringComparison.OrdinalIgnoreCase))) continue;      // içinden program çalışıyor
                    var l = new List<CopDosya>(); bool ok = false; var en = t; Gez(d, l, ref en, ref ok); if (!ok && en <= sinir) r.AddRange(l); } catch { } return r;
        }
        public static List<CopDosya> Hepsi(string kok) { var l = new List<CopDosya>(); var en = DateTime.MinValue; bool ok = false; try { var d = new DirectoryInfo(kok); if (d.Exists && !Baglanti(d.Attributes)) Gez(d, l, ref en, ref ok); } catch { } return l; }

        static bool Calisiyor(string ad) { return Process.GetProcessesByName(ad).Length > 0; }
        // TEMP değişkeni yanlışlıkla profil, masaüstü ya da sürücü köküne ayarlanmışsa oradaki "eski" dosyaları geçici sanıp silmeyelim
        public static bool GuvenliGecici(string yol)
        {
            try
            {
                string t = Path.GetFullPath(yol).TrimEnd('\\'); if (!Directory.Exists(t)) return false; string kok = (Path.GetPathRoot(t) ?? "").TrimEnd('\\'); if (t.Equals(kok, StringComparison.OrdinalIgnoreCase)) return false;
                Func<Environment.SpecialFolder, string> sf = f => { try { return Environment.GetFolderPath(f).TrimEnd('\\'); } catch { return ""; } };
                string yerel = sf(Environment.SpecialFolder.LocalApplicationData), win = sf(Environment.SpecialFolder.Windows);
                foreach (var f in new[] { Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.Desktop, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.Windows, Environment.SpecialFolder.System, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.CommonApplicationData, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.MyVideos })
                { string y = sf(f); if (y != "" && t.Equals(y, StringComparison.OrdinalIgnoreCase)) return false; }
                string ust = Path.GetDirectoryName(t) ?? "", ad = Path.GetFileName(t);
                if (yerel != "" && ust.Equals(Path.Combine(yerel, "Temp"), StringComparison.OrdinalIgnoreCase) && ad.All(char.IsDigit)) return true;      // uzak masaüstü oturumunun Temp\2 klasörü
                return ad.Equals("Temp", StringComparison.OrdinalIgnoreCase) || ad.Equals("Tmp", StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }
        // Son hesap 10 dakika saklanır; sayfaya her dönüşte bütün diski yeniden taramayalım
        static List<CopTur> son; static DateTime sonZaman;
        public static List<CopTur> SonHesap { get { return son != null && (DateTime.Now - sonZaman).TotalMinutes < 10 ? son : null; } }
        public static List<CopTur> Bak(Action<string> adim)
        {
            var r = new List<CopTur>(); string yerel = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), win = Environment.GetFolderPath(Environment.SpecialFolder.Windows); adim("geçici dosyalar");
            string tmp = Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\'); var a = new CopTur { Kod = "temp", Ad = "Geçici dosyalar", Aciklama = "Programların geride bıraktığı, " + GUN + " gündür dokunulmamış dosyalar." }; if (GuvenliGecici(tmp)) { a.Kokler.Add(tmp); a.L = EskiGecici(tmp, GUN); } else a.Engel = "Geçici klasör (TEMP) alışılmadık bir yeri gösteriyor: " + tmp + ". Güvenlik için dokunulmadı."; r.Add(a);
            var b = new CopTur { Kod = "wintemp", Ad = "Windows'un geçici klasörü", Aciklama = "Windows ve kurulumların " + GUN + " günden eski artıkları." }; if (!Y.Yonetici) b.Engel = "Yönetici izni gerekir"; else { b.Kokler.Add(Path.Combine(win, "Temp")); b.L = EskiGecici(b.Kokler[0], GUN); } r.Add(b);
            foreach (var t in new[] { "Microsoft Edge|msedge|Microsoft\\Edge\\User Data", "Google Chrome|chrome|Google\\Chrome\\User Data", "Brave|brave|BraveSoftware\\Brave-Browser\\User Data", "Opera|opera|Opera Software\\Opera Stable", "Yandex|browser|Yandex\\YandexBrowser\\User Data" })
            {
                var p = t.Split('|'); string k = Path.Combine(yerel, p[2]); if (!Directory.Exists(k)) continue; adim(p[0]); var c = new CopTur { Kod = "tarayici", Ad = p[0] + " önbelleği", Aciklama = "Sitelerin indirilmiş resim ve kodları. Şifre, geçmiş ve oturumlarınıza dokunmaz." }; if (Calisiyor(p[1])) c.Engel = p[0] + " açık, önce kapatın";
                try { foreach (string pr in Directory.GetDirectories(k).Concat(new[] { k })) foreach (string alt in new[] { @"Cache\Cache_Data", @"Code Cache", "GPUCache" }) { string y = Path.Combine(pr, alt); if (Directory.Exists(y)) { c.Kokler.Add(y); c.L.AddRange(Hepsi(y)); } } } catch { } if (c.L.Count > 0) r.Add(c);
            }
            string ff = Path.Combine(yerel, @"Mozilla\Firefox\Profiles"); if (Directory.Exists(ff)) { var c = new CopTur { Kod = "tarayici", Ad = "Firefox önbelleği", Aciklama = "Sitelerin indirilmiş resim ve kodları. Şifre, geçmiş ve oturumlarınıza dokunmaz." }; if (Calisiyor("firefox")) c.Engel = "Firefox açık, önce kapatın"; try { foreach (string pr in Directory.GetDirectories(ff)) { string y = Path.Combine(pr, "cache2"); if (Directory.Exists(y)) { c.Kokler.Add(y); c.L.AddRange(Hepsi(y)); } } } catch { } if (c.L.Count > 0) r.Add(c); }
            adim("çökme dökümleri"); string cd = Path.Combine(yerel, "CrashDumps"); if (Directory.Exists(cd)) { var c = new CopTur { Kod = "dokum", Ad = "Çöken programların dökümleri", Aciklama = "Geliştiriciler için yazılmış dosyalar, size gerekmez." }; c.Kokler.Add(cd); c.L = Hepsi(cd); if (c.L.Count > 0) r.Add(c); }
            foreach (var x in r) x.Boy = x.L.Sum(y => y.Boy); long boy = 0, adet = 0; if (IntPtr.Size == 8) { var q = new SHQUERYRBINFO { cb = 24 }; if (Sorgu64(null, ref q) == 0) { boy = q.boy; adet = q.adet; } } else { var q = new SHQUERYRBINFO32 { cb = 20 }; if (Sorgu32(null, ref q) == 0) { boy = q.boy; adet = q.adet; } }
            if (adet > 0) r.Add(new CopTur { Kod = "kutu", Kutu = true, Ad = "Geri Dönüşüm Kutusu", Aciklama = adet.ToString("N0", Y.TR) + " öğe. Boşaltınca geri alınamaz.", Boy = boy }); son = r; sonZaman = DateTime.Now; return r;
        }
        public static void Unut() { son = null; }
        // Yalnız kök klasörün içindekiler silinir; kullanımda olan dosya atlanır
        public static void Sil(CopTur t, out int silinen, out int kalan, out long bos)
        {
            silinen = 0; kalan = 0; bos = 0; if (t.Engel != "") return; if (t.Kutu) { int s = SHEmptyRecycleBinW(IntPtr.Zero, null, 7); if (s == 0) { silinen = 1; bos = t.Boy; } else kalan = 1; return; }
            var kok = t.Kokler.Select(k => Path.GetFullPath(k).TrimEnd('\\') + "\\").ToList(); var kl = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var temiz = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            // listeden sonra araya kısayol klasör konmuşsa dışarı çıkma
            Func<DirectoryInfo, int, bool> icerde = null; icerde = (d, n) => { if (d == null || d.FullName.Length + 1 <= n) return true; bool v; if (temiz.TryGetValue(d.FullName, out v)) return v; return temiz[d.FullName] = !Baglanti(d.Attributes) && icerde(d.Parent, n); };
            foreach (var f in t.L) { string y = Path.GetFullPath(f.Yol), k = kok.FirstOrDefault(x => y.StartsWith(x, StringComparison.OrdinalIgnoreCase)); if (k == null) { kalan++; continue; } try { var b = new FileInfo(y); if (!b.Exists) continue; if (!icerde(b.Directory, k.Length) || Baglanti(b.Attributes) || (b.CreationTime > b.LastWriteTime ? b.CreationTime : b.LastWriteTime) > f.T) { kalan++; continue; } if ((b.Attributes & FileAttributes.ReadOnly) != 0) b.Attributes = FileAttributes.Normal; b.Delete(); silinen++; bos += f.Boy; for (var d = b.Directory; d != null && d.FullName.Length + 1 > k.Length; d = d.Parent) kl.Add(d.FullName); } catch { kalan++; } }
            foreach (string d in kl.OrderByDescending(x => x.Length)) try { if (!Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d, false); } catch { }
        }
    }

    static class HizlandirSayfa
    {
        public static UIElement Yap(AnaPencere p)
        {
            var sp = new StackPanel { MaxWidth = 1500 };
            sp.Children.Add(Baslangic(p)); sp.Children.Add(Cop(p)); return sp;
        }
        // ------------------------------------------------------------ başlangıç
        static UIElement Baslangic(AnaPencere p)
        {
            var ic = new StackPanel(); ic.Children.Add(Arayuz.Yazi("Windows ile açılan programlar", 16, "Yazi", true)); ic.Children.Add(Arayuz.Yazi("Kapattığınız program silinmez, yalnız bilgisayar açılınca kendiliğinden başlamaz. İstediğiniz an geri açarsınız. Emin olmadığınızı açık bırakın.", 13.5, "Ikincil", false, new Thickness(0, 0, 0, 8)));
            var liste = new StackPanel(); ic.Children.Add(liste); liste.Children.Add(Arayuz.Yazi("Okunuyor…", 14, "Ikincil")); var ku = Arayuz.Kutu(ic); ku.Margin = new Thickness(0, 0, 0, 14);
            new Thread(() =>
            {
                // [0] bellekte duran (çalışma kümesi, Görev Yöneticisi'nin gösterdiğine yakın), [1] ayrılmış (sayfa dosyasında da olabilir)
                var b = Gecmis.Baslangiclar(); var ram = new Dictionary<string, double[]>(StringComparer.OrdinalIgnoreCase); foreach (var s in Process.GetProcesses()) try { string a = s.ProcessName + ".exe"; double[] v; if (!ram.TryGetValue(a, out v)) ram[a] = v = new double[2]; v[0] += s.WorkingSet64; v[1] += s.PrivateMemorySize64; } catch { }
                foreach (var x in b) { x.Exe = x.Komut.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? Gecmis.KisayolHedefi(x.Komut) : Gecmis.ExeBul(x.Komut); x.Ad = System.Text.RegularExpressions.Regex.Replace(x.Ad, "^MicrosoftEdgeAutoLaunch_[0-9A-F]+$", "Microsoft Edge (önceden yükleme)"); }
                p.Ui(() => { liste.Children.Clear(); if (b.Count == 0) liste.Children.Add(Arayuz.Yazi("Windows ile açılan program yok.", 14, "Ikincil")); foreach (var x in b) liste.Children.Add(Satir(x, ram)); if (!Gecmis.BaslangicDegisebilir) { var mc = Arayuz.Dugme("Sistem Yapılandırması (msconfig)", () => Y.Ac("msconfig.exe")); mc.HorizontalAlignment = HorizontalAlignment.Left; mc.Margin = new Thickness(0, 10, 0, 0); liste.Children.Add(Arayuz.Yazi("Windows 7'de başlangıç programları buradan kapatılamaz; Sistem Yapılandırması'nın Başlangıç sekmesini kullanın.", 13.5, "Ikincil", false, new Thickness(0, 10, 0, 0))); liste.Children.Add(mc); } if (Y.Yapi >= 17134) { var ma = Arayuz.Dugme("Mağaza uygulamaları için Windows ayarı", () => Y.Ac("ms-settings:startupapps")); ma.HorizontalAlignment = HorizontalAlignment.Left; ma.Margin = new Thickness(0, 10, 0, 0); liste.Children.Add(ma); } });
            }) { IsBackground = true }.Start(); return ku;
        }
        static string Ipucu(Gecmis.Baslangic x) { string s = (x.Ad + " " + x.Komut).ToLowerInvariant(); return s.Contains("securityhealth") ? "Windows Güvenliği, açık bırakın" : s.Contains("rtkaud") || s.Contains("realtek") || s.Contains("waves") ? "Ses sürücüsü, açık bırakın" : s.Contains("syntp") || s.Contains("etdctrl") ? "Touchpad sürücüsü, açık bırakın" : s.Contains("onedrive") ? "Kapalıyken dosyalar siz açana kadar eşitlenmez" : s.Contains("jusched") ? "Java güncelleyicisi" : s.Contains("pc rontgeni") ? "Bu programın kaydı" : ""; }
        static UIElement Satir(Gecmis.Baslangic x, Dictionary<string, double[]> ram)
        {
            var d = new DockPanel { Margin = new Thickness(0, 7, 0, 7) }; bool izin = (x.Kul || Y.Yonetici) && Gecmis.BaslangicDegisebilir; var c = new CheckBox { IsChecked = x.Acik, Content = x.Acik ? "Açık" : "Kapalı", IsEnabled = izin, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0), Width = 84 }; System.Windows.Automation.AutomationProperties.SetName(c, x.Ad + " başlangıçta açılsın"); DockPanel.SetDock(c, Dock.Right); d.Children.Add(c);
            string exe = x.Exe ?? ""; double[] m; string bel = x.Acik && exe != "" && ram.TryGetValue(Path.GetFileName(exe), out m) && m[0] >= 1 << 20 ? "şu an " + Y.Boyut(m[0]) + " bellek kullanıyor" + (m[1] > m[0] * 2 && m[1] - m[0] > 200 << 20 ? " (ayırdığı " + Y.Boyut(m[1]) + ")" : "") : "";
            string not = string.Join("  ·  ", new[] { Ipucu(x), bel, !Gecmis.BaslangicDegisebilir || izin ? "" : "bütün kullanıcılar için; değiştirmek yönetici izni ister", x.Kopyalar.Count > 0 ? (x.Kopyalar.Count + 1) + " yerde kayıtlı, birlikte değişir" : "" }.Where(s => s != "").ToArray());
            var y = new StackPanel(); y.Children.Add(Arayuz.Yazi(x.Ad, 14, "Yazi", true)); y.Children.Add(Arayuz.Yazi(not, 13, "Ikincil")); var k = Arayuz.Yazi(x.Komut, 12.5, "Ikincil"); k.TextWrapping = TextWrapping.NoWrap; k.TextTrimming = TextTrimming.CharacterEllipsis; k.ToolTip = x.Komut; y.Children.Add(k); d.Children.Add(y);
            // Bu programın kendi kaydı da değişmiş olabilir: kayıt sayfalarındaki "Windows ile başlasın" kutusu yeniden okunsun
            c.Click += (s, e) => { bool ac = c.IsChecked == true; try { Gecmis.BaslangicAyarla(x, ac); x.Acik = ac; foreach (string kd in new[] { "baslangic", "karakutu", "sure", "kayitlar", "yavas", "acilis" }) { var bo = Bolumler.L.FirstOrDefault(z => z.Kod == kd); if (bo != null) bo.Icerik = null; } } catch (Exception h) { c.IsChecked = !ac; Arayuz.Bildir("Değiştirilemedi: " + h.Message); } c.Content = c.IsChecked == true ? "Açık" : "Kapalı"; }; return d;
        }
        // ------------------------------------------------------------ temizlik
        static UIElement Cop(AnaPencere p)
        {
            var ic = new StackPanel(); ic.Children.Add(Arayuz.Yazi("Yer açın", 16, "Yazi", true)); ic.Children.Add(Arayuz.Yazi("Yalnız işaretledikleriniz, onayınızdan sonra silinir. Silinenler geri gelmez.", 13.5, "Ikincil", false, new Thickness(0, 0, 0, 10)));
            var liste = new StackPanel(); ic.Children.Add(liste); var du = Arayuz.Yazi("", 13.5, "Ikincil", false, new Thickness(0, 10, 0, 0)); var dg = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) }; var sil = Arayuz.Dugme("İşaretlenenleri sil", null, "AnaDugme"); sil.Margin = new Thickness(0, 0, 8, 0); sil.IsEnabled = false; var bak = Arayuz.Dugme("Yeniden hesapla", null); bak.Margin = new Thickness(0, 0, 8, 0); var win = Arayuz.Dugme("Windows'un Disk Temizleme aracı", () => Y.Ac("cleanmgr.exe")); dg.Children.Add(sil); dg.Children.Add(bak); dg.Children.Add(win); ic.Children.Add(dg); ic.Children.Add(du); var sec = new List<Tuple<CheckBox, CopTur>>();
            Action yenile = () => { long t = sec.Where(x => x.Item1.IsChecked == true).Sum(x => x.Item2.Boy); sil.IsEnabled = sec.Any(x => x.Item1.IsChecked == true); sil.Content = sil.IsEnabled ? "İşaretlenenleri sil (" + Y.Boyut(t) + ")" : "İşaretlenenleri sil"; };
            bool zorla = false; Action hesapla = () =>
            {
                sec.Clear(); yenile(); liste.Children.Clear(); var he = Arayuz.Yazi("Hesaplanıyor…", 14, "Ikincil"); liste.Children.Add(he); bak.IsEnabled = false; bool z = zorla; zorla = false; new Thread(() =>
                {
                    List<CopTur> r = z ? null : Temizlik.SonHesap; if (r == null) try { r = Temizlik.Bak(s => p.Ui(() => he.Text = "Hesaplanıyor: " + s + "… Çok dosya varsa bir iki dakika sürebilir.")); } catch (Exception e) { Y.Gunluk("temizlik", e); r = new List<CopTur>(); }
                    p.Ui(() =>
                    {
                        bak.IsEnabled = true; liste.Children.Clear(); foreach (var x in r)
                        {
                            var t = x; var d = new DockPanel { Margin = new Thickness(0, 6, 0, 6) }; var by = Arayuz.Yazi(t.Boy > 0 ? Y.Boyut(t.Boy) : t.Engel != "" && t.L.Count == 0 ? "" : "boş", 14, "Yazi", true, new Thickness(14, 0, 0, 0)); by.VerticalAlignment = VerticalAlignment.Center; by.MinWidth = 70; by.TextAlignment = TextAlignment.Right; DockPanel.SetDock(by, Dock.Right); d.Children.Add(by);
                            if (t.L.Count > 0) { var go = Arayuz.Dugme("Dosyaları gör", () => new CopListe(t).Goster(p)); go.VerticalAlignment = VerticalAlignment.Center; go.Margin = new Thickness(14, 0, 0, 0); DockPanel.SetDock(go, Dock.Right); d.Children.Add(go); }
                            var y = new StackPanel(); y.Children.Add(Arayuz.Yazi(t.Ad, 14, "Yazi", true)); y.Children.Add(Arayuz.Yazi(t.Aciklama, 13, "Ikincil")); y.Children.Add(Arayuz.Yazi(t.Engel, 13, "Uyari")); var c = new CheckBox { Content = y, IsEnabled = t.Engel == "" && t.Boy > 0 }; System.Windows.Automation.AutomationProperties.SetName(c, t.Ad); c.Click += (s, e) => yenile(); d.Children.Add(c); liste.Children.Add(d); sec.Add(Tuple.Create(c, t));
                        }
                    });
                }) { IsBackground = true }.Start();
            };
            bak.Click += (s, e) => { zorla = true; hesapla(); }; sil.Click += (s, e) =>
            {
                var l = sec.Where(x => x.Item1.IsChecked == true).Select(x => x.Item2).ToList(); if (l.Count == 0) return; if (MessageBox.Show(string.Join("\n", l.Select(x => "•  " + x.Ad + "  (" + Y.Boyut(x.Boy) + ")").ToArray()) + "\n\nBunlar kalıcı olarak silinecek, Geri Dönüşüm Kutusu'na gitmeyecek. Silinsin mi?", "Temizlik", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return; sil.IsEnabled = bak.IsEnabled = false; du.Text = "Siliniyor…";
                new Thread(() => { int si = 0, ka = 0; long bo = 0; foreach (var t in l) try { int a, b; long c; Temizlik.Sil(t, out a, out b, out c); si += a; ka += b; bo += c; } catch (Exception h) { Y.Gunluk("temizlik sil", h); ka++; } Temizlik.Unut(); p.Ui(() => { du.Text = Y.Boyut(bo) + " yer açıldı." + (ka > 0 ? " " + ka.ToString("N0", Y.TR) + " dosya kullanımda olduğu için bırakıldı." : ""); zorla = true; hesapla(); }); }) { IsBackground = true }.Start();
            };
            hesapla(); return Arayuz.Kutu(ic);
        }
    }
    class CopListe : TestPencere { public CopListe(CopTur t) : base(t.Ad, "Silinecek dosyaların listesi, büyükten küçüğe.", 900) { var b = new Tablo("Dosyalar", "Dosya", "Boyut", "Tarih") { Aciklama = t.L.Count > 2000 ? "En büyük 2.000 dosya; toplam " + t.L.Count.ToString("N0", Y.TR) + "." : null }.Genislik(7, 1, 1.2); foreach (var x in t.L.OrderByDescending(x => x.Boy).Take(2000)) b.Ekle(Hucre.Gizli(x.Yol), Hucre.Boyut(x.Boy), Hucre.Gun(x.T)); Ic.Children.Add(Arayuz.TabloYap(b)); } }
}
