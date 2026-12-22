// Yalnız TEST derlemesinde: pencereyi ekran dışında açar, sayfaların görüntüsünü kaydeder
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Isam.Esent.Interop;

namespace PCRontgeni
{
    static class Deneme
    {
        static string Arg(string[] a, string ad, string yok) { int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : yok; }
        // Bu bilgisayarda olmayan parçalar: sahte masaüstü ve bataryalı dizüstü
        static void Koy<T>(Tembel<T> t, T v) where T : class { typeof(Tembel<T>).GetField("v", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(t, v); }
        public static void Sahte(AnaPencere w, FrameworkElement kok, string kl, string on, Action<string> yaz)
        {
            var smart = new byte[512]; Action<int, int, int, ulong> oz = (sira, id, deger, ham) => { int k = 2 + sira * 12; smart[k] = (byte)id; smart[k + 1] = 1; smart[k + 3] = (byte)deger; smart[k + 4] = (byte)deger; for (int j = 0; j < 6; j++) smart[k + 5 + j] = (byte)(ham >> (8 * j)); };
            oz(0, 5, 98, 12); oz(1, 9, 80, 23456); oz(2, 12, 95, 4100); oz(3, 194, 60, 41); oz(4, 197, 99, 2); oz(5, 199, 100, 7);
            var hdd = new FizikselDisk { No = 1, Model = "WDC WD20EZRZ-00Z5HB0", Tur = "HDD", Veriyolu = "SATA", Boyut = 2000398934016, Seri = "WD-TEST" }; Diskler.SmartCoz(smart, null, hdd); hdd.SmartOkundu = true; yaz("smart uyarıları: " + string.Join(" / ", hdd.Uyarilar.ToArray()) + " | durum " + hdd.D); hdd.Birimler.Add(new Birim { Harf = "E:", Etiket = "Arşiv", Boyut = 2000e9, Bos = 60e9, Bicim = "NTFS" });
            var nv = new FizikselDisk { No = 0, Model = "Samsung SSD 980 PRO 1TB", Tur = "NVMe SSD", Veriyolu = "NVMe", Boyut = 1000204886016, Seri = "S5TEST", D = Durum.Iyi, Saglik = "Sağlam" }; nv.Birimler.Add(new Birim { Harf = "C:", Etiket = "", Boyut = 930e9, Bos = 410e9, Bicim = "NTFS" });
            Koy(Veri.Disk, new List<FizikselDisk> { nv, hdd }); Koy(Veri.Cpu, new Islemci { Ad = "AMD Ryzen 9 5950X 16-Core Processor", Uretici = "AMD", Cekirdek = 16, Is = 32, Mhz = 3400, L2 = 8192, L3 = 65536 });
            var rm = new RamBilgi { Yuva = 4, Toplam = 34359738368, EnCok = 137438953472 }; for (int i = 0; i < 2; i++) rm.L.Add(new RamModul { Yuva = "DIMM_A" + (i + 1), Tur = "DDR4", Uretici = "Corsair", Parca = "CMK32GX4M2", Boyut = 17179869184, Hiz = 3200, AyarliHiz = 3200 }); Koy(Veri.Ram, rm);
            Koy(Veri.Gpu, new List<Gpu> { new Gpu { Ad = "NVIDIA GeForce RTX 3080", Uretici = "NVIDIA", Vram = 10737418240, W = 2560, H = 1440, Hz = 144, Surucu = "31.0.15.3623", Tarih = DateTime.Today.AddYears(-1) } }); var sis = Veri.Sis.D; bool diz = sis.Dizustu; string mo = sis.Model; sis.Dizustu = false; sis.Model = "Özel masaüstü"; sis.Uretici = "";
            foreach (var b in Bolumler.L) if (b.Kod != "guc" && b.Kod != "usb") b.Icerik = null; Saglik.Bulgular.Sifirla(); foreach (string k in new[] { "ozet", "disk", "ram", "ekran", "saglik" }) { w.Ac(k); var bo = Bolumler.Bul(k); for (int i = 0; i < 200 && bo.Oku != null && bo.Icerik == null; i++) Bekle(.1); Bekle(2.5); Cek(kok, Path.Combine(kl, on + "s1-" + k + ".png")); }
            sis.Dizustu = true; sis.Model = "ThinkPad T14"; sis.Uretici = "Lenovo"; Koy(Veri.Cpu, new Islemci { Ad = "12th Gen Intel(R) Core(TM) i7-1255U", Uretici = "Intel", Cekirdek = 10, Is = 12, Mhz = 1700 }); Koy(Veri.Disk, new List<FizikselDisk> { nv }); Koy(Veri.Gpu, new List<Gpu> { new Gpu { Ad = "Intel(R) Iris(R) Xe Graphics", Dahili = true }, new Gpu { Ad = "NVIDIA GeForce MX550", Vram = 2147483648 } });
            var bt = SahteBatarya(); Koy(Veri.Bat, bt); foreach (var b in Bolumler.L) if (b.Kod != "guc" && b.Kod != "usb") b.Icerik = null; Saglik.Bulgular.Sifirla(); foreach (string k in new[] { "ozet", "batarya" }) { w.Ac(k); var bo = Bolumler.Bul(k); for (int i = 0; i < 200 && bo.Oku != null && bo.Icerik == null; i++) Bekle(.1); Bekle(2.5); Cek(kok, Path.Combine(kl, on + "s2-" + k + ".png")); }
        }
        static BataryaBilgi SahteBatarya() { var b = new BataryaBilgi { Yuzde = 64, Prizde = false }; b.L.Add(new Batarya { Ad = "5B10W51867", Uretici = "SMP", Kimya = "Lityum polimer", Tasarim = 50000, Dolu = 33500, Simdi = 21400, Dongu = 412, Volt = 15.4, Guc = -8.7, Uretim = new DateTime(2022, 4, 12) }); for (int i = 40; i >= 0; i--) b.Gecmis.Add(new BataryaKaydi { T = DateTime.Today.AddDays(-14 * i), Tasarim = 50000, Dolu = 33500 + i * 390 + (i % 3) * 150, Dongu = 412 - i * 9, Pilde = TimeSpan.FromHours(5 + i % 4), Prizde = TimeSpan.FromHours(20) }); return b; }
        // SRUM okuyucusu: gerçek veritabanı yönetici ister; aynı tablolarla sahte bir tane üretilip okutulur
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        public static void SrumDene(Action<string> yaz)
        {
            string d = Path.Combine(Path.GetTempPath(), "pcr_srumtest_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); string db = Path.Combine(d, "SRUDB.dat"), tmp = d + "\\"; var simdi = DateTime.UtcNow;
            try
            {
                Api.JetSetSystemParameter(JET_INSTANCE.Nil, JET_SESID.Nil, JET_param.DatabasePageSize, 8192, null);
                using (var ins = new Instance("uret"))
                {
                    ins.Parameters.Recovery = false; ins.Parameters.TempDirectory = tmp; ins.Parameters.SystemDirectory = tmp; ins.Parameters.LogFileDirectory = tmp; ins.Init(); using (var s = new Session(ins))
                    {
                        JET_DBID id; Api.JetCreateDatabase(s, db, null, out id, CreateDatabaseGrbit.None);
                        Action<string, string[], Action<JET_TABLEID, Dictionary<string, JET_COLUMNID>>> tablo = (ad, kol, doldur) => { JET_TABLEID t; Api.JetCreateTable(s, id, ad, 16, 100, out t); var k = new Dictionary<string, JET_COLUMNID>(); foreach (string c in kol) { var p = c.Split(':'); JET_COLUMNID ci; Api.JetAddColumn(s, t, p[0], new JET_COLUMNDEF { coltyp = (JET_coltyp)int.Parse(p[1]), cp = JET_CP.Unicode }, null, 0, out ci); k[p[0]] = ci; } doldur(t, k); Api.JetCloseTable(s, t); };
                        Action<JET_TABLEID, Action> ekle = (t, a) => { Api.JetBeginTransaction(s); Api.JetPrepareUpdate(s, t, JET_prep.Insert); a(); Api.JetUpdate(s, t); Api.JetCommitTransaction(s, CommitTransactionGrbit.None); };
                        tablo("SruDbIdMapTable", new[] { "IdType:2", "IdIndex:4", "IdBlob:11" }, (t, k) => { ekle(t, () => { Api.SetColumn(s, t, k["IdType"], (byte)0); Api.SetColumn(s, t, k["IdIndex"], 7); Api.SetColumn(s, t, k["IdBlob"], System.Text.Encoding.Unicode.GetBytes(@"\Device\HarddiskVolume3\Windows\notepad.exe" + "\0")); }); ekle(t, () => { Api.SetColumn(s, t, k["IdType"], (byte)3); Api.SetColumn(s, t, k["IdIndex"], 8); Api.SetColumn(s, t, k["IdBlob"], new byte[] { 1, 2, 3 }); }); });
                        tablo("{5C8CF1C7-7257-4F13-B223-970EF5939312}", new[] { "AutoIncId:4", "TimeStamp:8", "AppId:4", "UserId:4", "EndTime:15", "DurationMS:4", "InFocusS:4", "UserInputS:4" }, (t, k) => { foreach (int g in new[] { 0, 1, 12 }) ekle(t, () => { Api.SetColumn(s, t, k["TimeStamp"], simdi.AddDays(-g).ToOADate()); Api.SetColumn(s, t, k["AppId"], 7); Api.SetColumn(s, t, k["EndTime"], simdi.AddDays(-g).ToFileTimeUtc()); Api.SetColumn(s, t, k["DurationMS"], 60000); Api.SetColumn(s, t, k["InFocusS"], 1800); Api.SetColumn(s, t, k["UserInputS"], 600); }); });
                        tablo("{973F5D5C-1D90-4944-BE8E-24B94231A174}", new[] { "AutoIncId:4", "TimeStamp:8", "AppId:4", "UserId:4", "BytesSent:15", "BytesRecvd:15" }, (t, k) => { foreach (int g in new[] { 1, 2 }) ekle(t, () => { Api.SetColumn(s, t, k["TimeStamp"], simdi.AddDays(-g).ToOADate()); Api.SetColumn(s, t, k["AppId"], 7); Api.SetColumn(s, t, k["BytesSent"], 1000000L); Api.SetColumn(s, t, k["BytesRecvd"], 5000000000L); }); });
                        Api.JetCloseDatabase(s, id, CloseDatabaseGrbit.None); Api.JetDetachDatabase(s, db);
                    }
                }
                for (int i = 0; i < 2; i++)
                {
                    string c = Path.Combine(d, "k" + i); Directory.CreateDirectory(c); object r = typeof(Srum).GetMethod("Oku", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { db, c, 8192 }); Func<string, object> al = f => r.GetType().GetField(f).GetValue(r); var od = (Dictionary<int, double[]>)al("Odak"); var ne = (Dictionary<int, double[]>)al("Net"); var gu = (Dictionary<DateTime, double>)al("Gun"); var ad = (Dictionary<int, string>)al("Ad");
                    yaz("srum okuma " + (i + 1) + ": ad=" + ad[7] + " sid atlandı=" + !ad.ContainsKey(8) + " odak=" + od[7][0] + "/" + od[7][1] + " son7=" + od[7][2] + " gün=" + gu.Count + " net=" + ne[7][0] + "/" + ne[7][1] + " ilk=" + al("Ilk") + "  beklenen 5400/1800, 3600, 3 gün, 10000000000/2000000");
                }
            }
            catch (Exception e) { yaz("srum HATA " + (e.InnerException ?? e)); }
            finally { try { Directory.Delete(d, true); } catch { } }
        }
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr FindWindow(string s, string a); [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        // ad, bitiş, süre ve önde kalma (sn) ile küçük bir kullanım veritabanı üretir
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        public static void SrumUret(string db, string tmp, Tuple<string, DateTime, double, double>[] l)
        {
            Api.JetSetSystemParameter(JET_INSTANCE.Nil, JET_SESID.Nil, JET_param.DatabasePageSize, 8192, null); using (var ins = new Instance("uyku")) { ins.Parameters.Recovery = false; ins.Parameters.TempDirectory = tmp; ins.Parameters.SystemDirectory = tmp; ins.Parameters.LogFileDirectory = tmp; ins.Init(); using (var s = new Session(ins)) { JET_DBID id; Api.JetCreateDatabase(s, db, null, out id, CreateDatabaseGrbit.None);
                Func<string, string[], Tuple<JET_TABLEID, Dictionary<string, JET_COLUMNID>>> tablo = (ad, kol) => { JET_TABLEID t; Api.JetCreateTable(s, id, ad, 16, 100, out t); var k = new Dictionary<string, JET_COLUMNID>(); foreach (string c in kol) { var p = c.Split(':'); JET_COLUMNID ci; Api.JetAddColumn(s, t, p[0], new JET_COLUMNDEF { coltyp = (JET_coltyp)int.Parse(p[1]), cp = JET_CP.Unicode }, null, 0, out ci); k[p[0]] = ci; } return Tuple.Create(t, k); };
                var m = tablo("SruDbIdMapTable", new[] { "IdType:2", "IdIndex:4", "IdBlob:11" }); var o = tablo("{5C8CF1C7-7257-4F13-B223-970EF5939312}", new[] { "AutoIncId:4", "TimeStamp:8", "AppId:4", "UserId:4", "EndTime:15", "DurationMS:4", "InFocusS:4", "UserInputS:4" }); int no = 10;
                foreach (var x in l) { var z = x; int n = no++; Api.JetBeginTransaction(s); Api.JetPrepareUpdate(s, m.Item1, JET_prep.Insert); Api.SetColumn(s, m.Item1, m.Item2["IdType"], (byte)0); Api.SetColumn(s, m.Item1, m.Item2["IdIndex"], n); Api.SetColumn(s, m.Item1, m.Item2["IdBlob"], System.Text.Encoding.Unicode.GetBytes(z.Item1 + "\0")); Api.JetUpdate(s, m.Item1); Api.JetPrepareUpdate(s, o.Item1, JET_prep.Insert); Api.SetColumn(s, o.Item1, o.Item2["TimeStamp"], z.Item2.ToUniversalTime().ToOADate()); Api.SetColumn(s, o.Item1, o.Item2["AppId"], n); Api.SetColumn(s, o.Item1, o.Item2["EndTime"], z.Item2.ToFileTimeUtc()); Api.SetColumn(s, o.Item1, o.Item2["DurationMS"], (int)(z.Item3 * 1000)); Api.SetColumn(s, o.Item1, o.Item2["InFocusS"], (int)z.Item4); Api.SetColumn(s, o.Item1, o.Item2["UserInputS"], 5); Api.JetUpdate(s, o.Item1); Api.JetCommitTransaction(s, CommitTransactionGrbit.None); }
                Api.JetCloseTable(s, m.Item1); Api.JetCloseTable(s, o.Item1); Api.JetCloseDatabase(s, id, CloseDatabaseGrbit.None); Api.JetDetachDatabase(s, db); } }
        }
        public static void NobetDene(Action<string> yaz)
        {
            Nobetci.Baslat(); var f = typeof(Nobetci).GetField("onceki", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static); for (int i = 0; i < 150 && f.GetValue(null) == null; i++) Bekle(.2); var d = (Dictionary<string, string[]>)f.GetValue(null); yaz("nöbet ilk liste " + (d == null ? "YOK" : d.Count.ToString()));
            string ilk = d.Keys.First(); d["USB\\SAHTE"] = new[] { "Deneme belleği", "USB bellek / disk" }; d.Remove(ilk); var h = FindWindow(null, "PC Röntgeni nöbet"); yaz("pencere " + (h != IntPtr.Zero)); SendMessage(h, 0x219, new IntPtr(7), IntPtr.Zero); SendMessage(h, 0x219, new IntPtr(7), IntPtr.Zero); for (int i = 0; i < 100 && !File.Exists(Nobetci.Dosya); i++) Bekle(.2); Bekle(1); foreach (string s in File.ReadAllLines(Nobetci.Dosya)) yaz("  " + s);
        }
        // gerçek ölçümler (arayüzsüz)
        static void Olc(Action<string> yaz)
        {
            var bt = new System.Threading.Thread(() =>
            {
                Func<string, Action, Exception> den = (ad, f) => { var s = System.Diagnostics.Stopwatch.StartNew(); try { f(); Gonder(yaz, ad + " tamam " + s.ElapsedMilliseconds + " ms"); return null; } catch (Exception e) { Gonder(yaz, ad + " HATA " + e.Message); return e; } };
                den("canlı", () => { var o = new CanliOlcer(); for (int i = 0; i < 5; i++) { var s = System.Diagnostics.Stopwatch.StartNew(); var x = o.Olc(true, true); Gonder(yaz, "  olc " + s.ElapsedMilliseconds + " ms cpu " + x.Cpu.ToString("0") + " gpu " + x.Gpu); System.Threading.Thread.Sleep(1000); } });
                foreach (string su in new[] { "C:", "D:" }) den("disk " + su, () => { var r = new double[4]; DiskTesti.Olc(su, (i, m, o) => r[i] = m, () => false); Gonder(yaz, "  " + string.Join(" / ", r.Select(x => x.ToString("0.0")).ToArray()) + " MB/sn"); });
                Gonder(yaz, "  kalan geçici dosya: " + (Directory.GetFiles(Path.GetTempPath(), "pc_rontgeni_hiz_*").Length + Directory.GetFiles("D:\\", "pc_rontgeni_hiz_*").Length));
                den("hız", () => { var r = HizTesti.Olc((i, v) => { }); Gonder(yaz, "  " + string.Join(" / ", r.Select(x => x.ToString("0.0")).ToArray())); });
                den("ping", () => { string g = AgTesti.Gecit(); Gonder(yaz, "  modem " + string.Join("/", AgTesti.PingOlc(g).Select(x => x.ToString("0.0")).ToArray()) + "  internet " + string.Join("/", AgTesti.PingOlc("1.1.1.1").Select(x => x.ToString("0.0")).ToArray())); });
                den("indirme", () => Gonder(yaz, "  " + AgTesti.Indir(v => { }, () => false).ToString("0.0") + " Mbit/sn")); den("yükleme", () => Gonder(yaz, "  " + AgTesti.Yukle(v => { }, () => false).ToString("0.0") + " Mbit/sn"));
                den("büyük dosya", () => { List<BuyukDosya.Oge> d, k; long t; int kp; BuyukDosya.Tara(@"D:\", () => false, (n, b, y) => { }, out d, out k, out t, out kp); Gonder(yaz, "  D: " + Y.Boyut(t) + ", " + d.Count + " dosya, " + k.Count + " klasör, kapalı " + kp + (d.Count > 0 ? ", en büyük " + Y.Boyut(d[0].Boy) : "")); });
                den("wav", () => { var w = SesTesti.Wav(.3, 0, false); Gonder(yaz, "  " + w.Length + " bayt"); new System.Media.SoundPlayer(new MemoryStream(w)).Load(); });
            }); bt.Start(); while (bt.IsAlive) Bekle(.2); Bekle(.5);
        }
        static void Gonder(Action<string> yaz, string s) { Application.Current.Dispatcher.BeginInvoke(new Action(() => yaz(s))); }
        public static void Bekle(double sn) { var f = new DispatcherFrame(); var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(sn) }; t.Tick += (s, e) => { t.Stop(); f.Continue = false; }; t.Start(); Dispatcher.PushFrame(f); }
        public static void Cek(FrameworkElement e, string yol) { if (e.LayoutTransform != null && !e.LayoutTransform.Value.IsIdentity) { var u = VisualTreeHelper.GetParent(e) as FrameworkElement; if (u != null) e = u; } var w = Window.GetWindow(e); int en = (int)e.ActualWidth, boy = (int)e.ActualHeight; var r = new RenderTargetBitmap(en, boy, 96, 96, PixelFormats.Pbgra32); var dv = new DrawingVisual(); using (var dc = dv.RenderOpen()) { dc.DrawRectangle(w.Background ?? Brushes.White, null, new Rect(0, 0, en, boy)); dc.DrawRectangle(new VisualBrush(e) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top }, null, new Rect(0, 0, en, boy)); } r.Render(dv); var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (var s = File.Create(yol)) p.Save(s); }
        public static void Ekranlar(string[] a, string kl)
        {
            Directory.CreateDirectory(kl); Arayuz.TemaSec(Arg(a, "--tema", "koyu")); double olc; if (double.TryParse(Arg(a, "--olcek", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out olc)) Arayuz.OlcekKoy(olc, false); else Arayuz.OlcekKoy(1, false); var g = new List<string>(); string on = Arg(a, "--on", ""); Action<string> yaz = s => { g.Add(s); File.WriteAllLines(Path.Combine(kl, on + "gunluk.txt"), g.ToArray()); };
            var w = new AnaPencere { WindowStartupLocation = WindowStartupLocation.Manual, Left = -20000, Top = 0, ShowActivated = false, ShowInTaskbar = false, GercektenKapat = true }; Application.Current.MainWindow = w; w.Width = int.Parse(Arg(a, "--en", "1240")); w.Height = int.Parse(Arg(a, "--boy", "800"));
            Application.Current.DispatcherUnhandledException += (s, e) => yaz("HATA " + e.Exception);
            w.Loaded += (s, e) => w.Dispatcher.BeginInvoke(new Action(() =>
            {
                var sw = System.Diagnostics.Stopwatch.StartNew(); var kok = (FrameworkElement)w.Content; Bekle(.4); Cek(kok, Path.Combine(kl, on + "00-ilk.png")); while (!w.VeriHazir) Bekle(.1); yaz("veri hazır " + sw.ElapsedMilliseconds + " ms"); while (!w.HepsiHazir && sw.Elapsed.TotalSeconds < 120) Bekle(.2); yaz("hepsi hazır " + sw.ElapsedMilliseconds + " ms");
                if (Arg(a, "--srumdb", "") != "") Srum.DenemeDb = Arg(a, "--srumdb", ""); if (a.Contains("--yonetici")) Srum.DenemeKopya = Path.Combine(kl, "srum-kopya.dat"); if (a.Contains("--yonetici") || a.Contains("--srumdb")) { var sat = new List<string>(); Srum.Satir = sat.Add; Bolumler.Bul("kullanim").Getir(true); Srum.Satir = null; File.WriteAllLines(Path.Combine(kl, on + "srum-satir.tsv"), sat.ToArray()); if (Diskler.SonHam != null) File.WriteAllBytes(Path.Combine(kl, "smart.bin"), Diskler.SonHam); foreach (var gr in Bolumler.Bul("kullanim").Icerik.OfType<Grafik>()) foreach (string q in gr.Ipucu) yaz("  " + q); foreach (var tb in Bolumler.Bul("kullanim").Icerik.OfType<Tablo>().Take(2)) foreach (var r in tb.Satirlar.Take(24)) yaz("  " + string.Join(" | ", r.Select(x => x.M).ToArray())); }
                if (a.Contains("--yeni")) { yaz("kara kutu"); YeniDeneme.Kutu(yaz); yaz("ekran süresi"); YeniDeneme.Sure(yaz); yaz("temizlik"); YeniDeneme.Cop(yaz); yaz("başlangıç"); YeniDeneme.Baslat(yaz); yaz("sürücü"); YeniDeneme.Surucu(yaz); YeniDeneme.Sonuc(yaz); } if (a.Contains("--arka")) { YeniDeneme.ArkaPlanDene(yaz, w); YeniDeneme.Sonuc(yaz); } if (a.Contains("--olcum")) { YeniDeneme.Smart(yaz); YeniDeneme.UykuKirp(yaz); SrumDene(yaz); YeniDeneme.Sonuc(yaz); } if (a.Contains("--agtara")) YeniDeneme.Ag(yaz); if (a.Contains("--d12")) Deneme12.Hepsi(yaz); if (a.Contains("--yonetici")) YeniDeneme.Yonetici(yaz, kl); if (a.Contains("--kayit")) YeniDeneme.Kayit(yaz, int.Parse(Arg(a, "--kayit", "100")));
                string ist = Arg(a, "--sayfa", "hepsi"); int n = 1; foreach (var b in Bolumler.L) { string no = n++.ToString("00"); if (ist != "hepsi" && !ist.Split(',').Contains(b.Kod)) continue; var t = System.Diagnostics.Stopwatch.StartNew(); w.Ac(b.Kod); while (b.Oku != null && b.Icerik == null && t.Elapsed.TotalSeconds < 90) Bekle(.1); Bekle(b.Kod == "canli" ? 14 : b.Kod == "ozet" ? 2.5 : .7); Cek(kok, Path.Combine(kl, on + no + "-" + b.Kod + ".png")); if (a.Contains("--tam")) { if (b.Kod == "hizlandir") Bekle(100); var sv = Arayuz.Bul<ScrollViewer>((DependencyObject)((Grid)kok).Children[1]); var ic = (FrameworkElement)sv.Content; Cek(ic, Path.Combine(kl, on + no + "-" + b.Kod + "-tam.png")); } yaz(b.Kod + " " + t.ElapsedMilliseconds + " ms"); }
                if (a.Contains("--ara")) { var ar = Arayuz.Bul<TextBox>(kok); ar.Text = "bellek"; Bekle(1); Cek(kok, Path.Combine(kl, on + "90-ara.png")); ar.Text = ""; Bekle(1); }
                if (a.Contains("--testler"))
                {
                    var l = new List<TestPencere> { new KlavyeTesti(), new FareTesti(), new SesTesti(), new MikrofonTesti(), new DiskTesti(), new HizTesti(), new AgTesti(), new BuyukDosya() }; foreach (var t in l) { t.WindowStartupLocation = WindowStartupLocation.Manual; t.Left = -20000; t.ShowActivated = false; t.Goster(w); Bekle(1.2); var k = t as KlavyeTesti; if (k != null) { foreach (int c in new[] { 0x1E, 0x30, 0x17, 0x28, 0x2A, 0x1C }) { k.Basim(IntPtr.Zero, c, 0, 0, false); if (c != 0x1C) k.Basim(IntPtr.Zero, c, 1, 0, true); } k.Basim(IntPtr.Zero, 0x1D, 4, 0, false); k.Basim(IntPtr.Zero, 0x45, 0, 0, false); k.Basim(IntPtr.Zero, 0x48, 2, 0, false); Bekle(.2); } Cek((FrameworkElement)t.Content, Path.Combine(kl, on + "t-" + t.GetType().Name + ".png")); t.Close(); }
                }
                if (a.Contains("--olc")) Olc(yaz); if (a.Contains("--nobet")) NobetDene(yaz); if (a.Contains("--srum")) SrumDene(yaz); if (a.Contains("--sahte")) Sahte(w, kok, kl, on, yaz);
                foreach (string h in Y.Hatalar) yaz("Y.Hatalar: " + h); yaz("bitti " + sw.ElapsedMilliseconds + " ms, bellek " + System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64 / 1048576 + " MB"); w.Close();
            }), DispatcherPriority.Background); w.Show();
        }
    }
}
