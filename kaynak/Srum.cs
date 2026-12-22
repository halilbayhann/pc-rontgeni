// SRUM: Windows'un uygulama bazlı kullanım ve internet veritabanı (yönetici gerekir, yalnız kopyası okunur)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Isam.Esent.Interop;

namespace PCRontgeni
{
    static class Srum
    {
        // Esent kitaplığının sürümü Windows'a göre değişir; hangisi varsa onu yükle
        public static Assembly KitaplikBul(object s, ResolveEventArgs a)
        {
            if (!a.Name.StartsWith("Microsoft.Isam.Esent.Interop", StringComparison.OrdinalIgnoreCase)) return null;
            try
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Microsoft.NET\assembly\GAC_MSIL\microsoft.isam.esent.interop");
                if (!Directory.Exists(d)) return null; string f = Directory.GetFiles(d, "Microsoft.Isam.Esent.Interop.dll", SearchOption.AllDirectories).FirstOrDefault(); return f == null ? null : Assembly.LoadFrom(f);
            }
            catch { return null; }
        }

        class Sonuc { public Dictionary<int, string> Ad = new Dictionary<int, string>(); public Dictionary<int, double[]> Odak = new Dictionary<int, double[]>(), Net = new Dictionary<int, double[]>(); public Dictionary<DateTime, double> Gun = new Dictionary<DateTime, double>(); public DateTime Ilk = DateTime.MaxValue, Son = DateTime.MinValue, NIlk = DateTime.MaxValue; }

        // Windows bu kayıtta uykuda geçen süreyi de "önde" sayar; açık kalma süreleriyle kırpılır. Bilinmeyen aralıkta null döner.
        static Func<DateTime, DateTime, Dictionary<DateTime, double>> acik; static Dictionary<string, string> adlar;
        static Dictionary<DateTime, double> AcikSure(DateTime a, DateTime b)
        {
            var g = Veri.Guc.D; if (!g.EnEski.HasValue || a < g.EnEski.Value || g.L.Count == 0) return null; var d = new Dictionary<DateTime, double>();
            foreach (var o in g.L) { var x = o.Bas > a ? o.Bas : a; var s = o.Suruyor ? DateTime.MaxValue : o.Son; var y = s < b ? s : b; while (x < y) { var gs = x.Date.AddDays(1); var z = y < gs ? y : gs; double v; d.TryGetValue(x.Date, out v); d[x.Date] = v + (z - x).TotalSeconds; x = z; } } return d;
        }
#if TEST
        public static string DenemeDb, DenemeKopya; public static Action<string> Satir;
        public static bool DenemeVar { get { return DenemeDb != null; } }
#else
        public const bool DenemeVar = false;
#endif
        // Program yarıda kapandıysa (elektrik kesintisi, sonlandırma) kalan veritabanı kopyalarını siler
        public static void ArtikSil() { try { foreach (string d in Directory.GetDirectories(Path.GetTempPath(), "pcr_srum_*")) try { if (Directory.GetCreationTime(d) < DateTime.Now.AddHours(-3)) Directory.Delete(d, true); } catch { } } catch { } }
        public static List<object> Tablolar()
        {
            acik = AcikSure; var guc = Veri.Guc.D;
            var l = new List<object>(); string d = Path.Combine(Path.GetTempPath(), "pcr_srum_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d);
            try
            {
                string kaynak = Y.System32("sru"), db = Path.Combine(d, "SRUDB.dat"), es = Y.System32("esentutl.exe");
#if TEST
                if (DenemeDb != null) File.Copy(DenemeDb, db); else
#endif
                Y.Komut(es, "/y \"" + Path.Combine(kaynak, "SRUDB.dat") + "\" /vssrec sru \"" + kaynak + "\" /d \"" + db + "\" /o", 120000);
                if (!File.Exists(db)) Y.Komut(es, "/y \"" + Path.Combine(kaynak, "SRUDB.dat") + "\" /vss /d \"" + db + "\" /o", 120000);
                if (!File.Exists(db)) throw new IOException("veritabanı kopyalanamadı");
#if TEST
                if (DenemeKopya != null) File.Copy(db, DenemeKopya, true);
#endif
                string mh = Y.Komut(es, "/mh \"" + db + "\""); int sayfa = 32768; var m = Regex.Match(mh, @"cbDbPage:\s*(\d+)"); if (m.Success) sayfa = int.Parse(m.Groups[1].Value);
                if (Regex.IsMatch(mh, @"State:\s*Dirty", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) Y.Komut(es, "/p \"" + db + "\" /o", 180000);
                var r = Oku(db, d, sayfa);
                adlar = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (string v in r.Ad.Values.Where(x => x.Contains("\\"))) { string s = Gecmis.UygulamaAdi(v); var q = Regex.Match(s, @" \(([^()\\]+\.exe)\)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); if (q.Success) adlar[q.Groups[1].Value] = s; }
                if (r.Odak.Count > 0)
                {
                    var g = new Grafik { Baslik = "Günde kaç saat ekran başında kullanıldı", Aciklama = "Bir pencere öndeyken geçen süre. Başında olmasanız da açık duran pencere sayılır, uyku sayılmaz. Daha kesin sayım için Ekran süresi sayacını açın.", Birim = " sa" };
                    int n = Math.Min(60, Math.Max(7, (int)(DateTime.Today - r.Ilk.Date).TotalDays + 1));
                    for (int i = n - 1; i >= 0; i--) { var t0 = DateTime.Today.AddDays(-i); double v; r.Gun.TryGetValue(t0, out v); v /= 3600; double ak; if (guc.EnEski.HasValue && t0 > guc.EnEski.Value) { guc.Gunluk.TryGetValue(t0, out ak); if (v > ak) v = ak; } g.Etiket.Add(t0.ToString("dd.MM")); g.Deger.Add(Math.Round(v, 2)); g.Ipucu.Add(t0.ToString("d MMMM dddd", Y.TR) + ": " + (v > 0 ? Y.Sure(TimeSpan.FromHours(v)) : "kayıt yok")); } l.Add(g);
                    var t = new Tablo("Programların kullanım süresi", "Program", "Önde kalma", "Klavye / fare kullanımı", "Son 7 gün") { Aciklama = r.Ilk.ToString("dd.MM.yyyy") + " – " + r.Son.ToString("dd.MM.yyyy") + " arası, Windows'un kendi ölçümü." }.Genislik(5, 1.3, 1.6, 1.2);
                    foreach (var x in r.Odak.GroupBy(x => Ad(r, x.Key)).Select(x => new { Ad = x.Key, O = x.Sum(y => y.Value[0]), G = x.Sum(y => y.Value[1]), H = x.Sum(y => y.Value[2]) }).Where(x => x.O >= 30).OrderByDescending(x => x.O)) t.Ekle(x.Ad, Hucre.Sure(TimeSpan.FromSeconds(x.O)), Hucre.Sure(TimeSpan.FromSeconds(x.G)), Hucre.Sure(TimeSpan.FromSeconds(x.H))); l.Add(t);
                }
                if (r.Net.Count > 0)
                {
                    var t = new Tablo("Programların internet kullanımı", "Program", "İndirilen", "Gönderilen", "Toplam") { Aciklama = r.NIlk.ToString("dd.MM.yyyy") + " tarihinden beri." }.Genislik(5, 1.2, 1.2, 1.2);
                    foreach (var x in r.Net.GroupBy(x => Ad(r, x.Key)).Select(x => new { Ad = x.Key, G = x.Sum(y => y.Value[0]), V = x.Sum(y => y.Value[1]) }).Where(x => x.G + x.V > 1048576).OrderByDescending(x => x.G + x.V)) t.Ekle(x.Ad, Hucre.Boyut(x.G), Hucre.Boyut(x.V), Hucre.Boyut(x.G + x.V)); l.Add(t);
                }
                if (l.Count == 0) l.Add(new Not { Metin = "Windows bu bilgisayarda program kullanım süresi kaydı tutmamış." });
            }
            finally { acik = null; adlar = null; try { Directory.Delete(d, true); } catch { } }
            return l;
        }
        // Aynı programın eski sürümleri ve yolu bilinmeyen kayıtları tek satırda toplansın
        static string Ad(Sonuc r, int id) { string s, t; if (!r.Ad.TryGetValue(id, out s)) return "Bilinmeyen (" + id + ")"; s = Gecmis.UygulamaAdi(s); if (adlar != null && adlar.TryGetValue(s, out t)) return t; s = Regex.Replace(s, @"(?<=Svc|Service)_[0-9a-f]{4,8}$", ""); return Regex.Replace(s, @"(?<=[A-Za-z]Service)\d+(\.\d+){2,}$", ""); }
        static bool Kilit(Sonuc r, int id) { string s; return r.Ad.TryGetValue(id, out s) && Regex.IsMatch(s, @"LockApp|LogonUI\.exe", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static Sonuc Oku(string db, string d, int sayfa)
        {
            var r = new Sonuc(); string tmp = Path.Combine(d, "t"); Directory.CreateDirectory(tmp); tmp += "\\";
            Api.JetSetSystemParameter(JET_INSTANCE.Nil, JET_SESID.Nil, JET_param.DatabasePageSize, sayfa, null);
            using (var ins = new Instance("pcr" + DateTime.Now.Ticks))
            {
                ins.Parameters.Recovery = false; ins.Parameters.CircularLog = true; ins.Parameters.NoInformationEvent = true; ins.Parameters.CreatePathIfNotExist = true; ins.Parameters.TempDirectory = tmp; ins.Parameters.SystemDirectory = tmp; ins.Parameters.LogFileDirectory = tmp; ins.Init();
                using (var s = new Session(ins))
                {
                    Api.JetAttachDatabase(s, db, AttachDatabaseGrbit.ReadOnly); JET_DBID id; Api.JetOpenDatabase(s, db, null, out id, OpenDatabaseGrbit.ReadOnly); var ad = new HashSet<string>(Api.GetTableNames(s, id), StringComparer.OrdinalIgnoreCase);
                    Satirlar(s, id, ad, "SruDbIdMapTable", (t, k) =>
                    {
                        var tur = Api.RetrieveColumnAsByte(s, t, k["IdType"]); if (tur == 3) return; var b = Api.RetrieveColumn(s, t, k["IdBlob"]); var no = Api.RetrieveColumnAsInt32(s, t, k["IdIndex"]);
                        if (b != null && no.HasValue) r.Ad[no.Value] = Encoding.Unicode.GetString(b).TrimEnd('\0');
                    });
                    Satirlar(s, id, ad, "{5C8CF1C7-7257-4F13-B223-970EF5939312}", (t, k) =>
                    {
                        double o = Sayi(s, t, k, "InFocusS"), g = Sayi(s, t, k, "UserInputS"); if (o <= 0 && g <= 0) return; var z = Zaman(s, t, k); if (!z.HasValue) return; int a = (int)Sayi(s, t, k, "AppId"); if (Kilit(r, a)) return; double uz = Sayi(s, t, k, "DurationMS") / 1000; var orta = z.Value.AddSeconds(-Math.Min(3600, uz) / 2);
#if TEST
                        if (Satir != null) Satir(z.Value + "\t" + uz + "\t" + o + "\t" + g + "\t" + (r.Ad.ContainsKey(a) ? r.Ad[a] : ""));
#endif
                        var ac = acik == null ? null : acik(z.Value.AddSeconds(-Math.Max(uz, o)), z.Value); if (ac != null) { double top = ac.Values.Sum(); if (top < 1) return; if (top < o) o = top; if (g > o) g = o; orta = ac.OrderByDescending(x => x.Value).First().Key.AddHours(12); if (orta > z.Value) orta = z.Value; }
                        double[] v; if (!r.Odak.TryGetValue(a, out v)) r.Odak[a] = v = new double[3]; v[0] += o; v[1] += g; if (orta > DateTime.Now.AddDays(-7)) v[2] += o; if (ac == null) ac = new Dictionary<DateTime, double> { { orta.Date, 1 } }; double pay = ac.Values.Sum(); foreach (var q in ac) { double e; r.Gun.TryGetValue(q.Key, out e); r.Gun[q.Key] = e + o * q.Value / pay; } if (orta < r.Ilk) r.Ilk = orta; if (orta > r.Son) r.Son = orta;
                    });
                    Satirlar(s, id, ad, "{973F5D5C-1D90-4944-BE8E-24B94231A174}", (t, k) =>
                    {
                        int a = (int)Sayi(s, t, k, "AppId"); if (a == 1) return; double v = Sayi(s, t, k, "BytesSent"), g = Sayi(s, t, k, "BytesRecvd"); if (v + g <= 0) return; double[] n; if (!r.Net.TryGetValue(a, out n)) r.Net[a] = n = new double[2]; n[0] += g; n[1] += v; var z = Zaman(s, t, k); if (z.HasValue && z.Value < r.NIlk) r.NIlk = z.Value;
                    });
                    Api.JetCloseDatabase(s, id, CloseDatabaseGrbit.None); Api.JetDetachDatabase(s, db);
                }
            }
            return r;
        }
        static DateTime? Zaman(Session s, Table t, Dictionary<string, JET_COLUMNID> k)
        {
            if (k.ContainsKey("EndTime")) { var f = Api.RetrieveColumnAsInt64(s, t, k["EndTime"]); if (f.HasValue && f > 0) return Y.Ft(f.Value); }
            var d = Api.RetrieveColumnAsDouble(s, t, k["TimeStamp"]); if (!d.HasValue) return null; try { return DateTime.SpecifyKind(DateTime.FromOADate(d.Value), DateTimeKind.Utc).ToLocalTime(); } catch { return null; }
        }
        static double Sayi(Session s, Table t, Dictionary<string, JET_COLUMNID> k, string ad)
        {
            JET_COLUMNID c; if (!k.TryGetValue(ad, out c)) return 0; var b = Api.RetrieveColumn(s, t, c); if (b == null) return 0;
            return b.Length == 8 ? BitConverter.ToInt64(b, 0) : b.Length == 4 ? BitConverter.ToInt32(b, 0) : b.Length == 2 ? BitConverter.ToInt16(b, 0) : b.Length == 1 ? b[0] : 0;
        }
        static void Satirlar(Session s, JET_DBID id, HashSet<string> var, string ad, Action<Table, Dictionary<string, JET_COLUMNID>> is_)
        {
            if (!var.Contains(ad)) return;
            using (var t = new Table(s, id, ad, OpenTableGrbit.ReadOnly))
            {
                var k = new Dictionary<string, JET_COLUMNID>(StringComparer.OrdinalIgnoreCase); foreach (var c in Api.GetTableColumns(s, t)) k[c.Name] = c.Columnid;
                if (Api.TryMoveFirst(s, t)) do { try { is_(t, k); } catch (KeyNotFoundException) { return; } } while (Api.TryMoveNext(s, t));
            }
        }
    }
}
