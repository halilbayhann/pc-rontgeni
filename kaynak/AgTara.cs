// Ağdaki cihazlar: aynı modeme bağlı telefon, televizyon, bilgisayar ve diğerleri. Yalnız yerel ağa sorar, internete bir şey göndermez.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

namespace PCRontgeni
{
    class AgCihaz
    {
        public string Gecit = "", Mac = "", Ip = "", Ad = "", Takma = "", Uretici = "", Tur = ""; public DateTime Ilk, Son; public string Hal = "ilk";   // ilk, yeni, tanidik
        public bool Simdi; public readonly HashSet<string> Servis = new HashSet<string>(StringComparer.OrdinalIgnoreCase); public string AdM = "", AdN = "", AdD = "", AdU = "", Tip = "", Marka = "";
        public bool Gizli { get { int b; return Mac.Length >= 2 && int.TryParse(Mac.Substring(0, 2), NumberStyles.HexNumber, null, out b) && (b & 2) != 0; } }
        public string GorunenAd { get { return Takma != "" ? Takma : Ad != "" ? Ad : Tur != "" ? Tur : Uretici != "" ? Uretici + " cihazı" : "Adını bildirmeyen cihaz"; } }
        public double IpSira { get { IPAddress a; return IPAddress.TryParse(Ip.Split(',')[0], out a) ? AgTara.Sayi(a) : 0; } }
    }
    class AgKart { public IPAddress Ip, Gecit; public uint Maske; public int No; public string Mac; public bool Daraltildi; }

    static class AgTara
    {
        [DllImport("iphlpapi.dll")] static extern int GetIpNetTable2(ushort aile, out IntPtr t); [DllImport("iphlpapi.dll")] static extern void FreeMibTable(IntPtr t); [DllImport("iphlpapi.dll")] static extern int ResolveIpNetEntry2(IntPtr r, IntPtr kaynak);
        static readonly object kilit = new object(), dosyaKilit = new object(); public static volatile bool Calisiyor; public static string Dosya { get { return Path.Combine(Y.VeriKlasoru, "ag_cihazlari.tsv"); } }
        public static string SonNot = "";      // son taramayla ilgili kullanıcıya söylenecek not
        // VPN, Tailscale, sanal makine kartları: modem ararken ve hız testinde atlanır
        public static bool SanalKart(NetworkInterface n) { return Regex.IsMatch(n.Description + " " + n.Name, "Virtual|VMware|Hyper-V|VirtualBox|TAP|Wintun|Tailscale|ZeroTier|WireGuard|VPN|vEthernet|Loopback", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); }
        class Bayrak { public bool Bitti; }
        public static uint Sayi(IPAddress a) { var b = a.GetAddressBytes(); return (uint)(b[0] << 24 | b[1] << 16 | b[2] << 8 | b[3]); }
        static IPAddress Adres(uint s) { return new IPAddress(new[] { (byte)(s >> 24), (byte)(s >> 16), (byte)(s >> 8), (byte)s }); }
        static string MacYaz(byte[] b, int bas, int n) { return string.Join(":", b.Skip(bas).Take(n).Select(x => x.ToString("X2")).ToArray()); }

        public static AgKart Baglanti()
        {
            var l = new List<Tuple<int, AgKart>>(); foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback || n.NetworkInterfaceType == NetworkInterfaceType.Tunnel || n.NetworkInterfaceType == NetworkInterfaceType.Ppp) continue; var p = n.GetIPProperties(); var g = p.GatewayAddresses.Select(x => x.Address).FirstOrDefault(x => x.AddressFamily == AddressFamily.InterNetwork && Sayi(x) != 0); var u = p.UnicastAddresses.FirstOrDefault(x => x.Address.AddressFamily == AddressFamily.InterNetwork); if (g == null || u == null || u.IPv4Mask == null) continue;
                uint m = Sayi(u.IPv4Mask); bool dar = m < 0xFFFFFC00; if (dar) m = 0xFFFFFF00; l.Add(Tuple.Create(SanalKart(n) ? 1 : 0, new AgKart { Ip = u.Address, Gecit = g, Maske = m, No = p.GetIPv4Properties().Index, Mac = MacYaz(n.GetPhysicalAddress().GetAddressBytes(), 0, 6), Daraltildi = dar }));
            }
            return l.OrderBy(x => x.Item1).Select(x => x.Item2).FirstOrDefault();
        }
        // Windows'un komşu tablosu: ip → mac, durum (5: az önce yanıt verdi)
        static Dictionary<uint, Tuple<string, int>> Komsular(int no)
        {
            var d = new Dictionary<uint, Tuple<string, int>>(); IntPtr t; if (GetIpNetTable2(2, out t) != 0) return d; try { int n = Marshal.ReadInt32(t); for (int i = 0; i < n; i++) { var b = new byte[88]; Marshal.Copy(new IntPtr(t.ToInt64() + 8 + i * 88), b, 0, 88); if (BitConverter.ToInt32(b, 28) != no || BitConverter.ToInt32(b, 72) != 6 || (b[40] & 1) != 0 || b.Skip(40).Take(6).All(x => x == 0)) continue; d[(uint)(b[4] << 24 | b[5] << 16 | b[6] << 8 | b[7])] = Tuple.Create(MacYaz(b, 40, 6), BitConverter.ToInt32(b, 76)); } } finally { FreeMibTable(t); } return d;
        }
        // Eski kaydı atıp aygıta yeniden sorar; yanıt yoksa null
        static string Sor(uint ip, int no) { IntPtr p = Marshal.AllocHGlobal(88); try { var b = new byte[88]; b[0] = 2; b[4] = (byte)(ip >> 24); b[5] = (byte)(ip >> 16); b[6] = (byte)(ip >> 8); b[7] = (byte)ip; BitConverter.GetBytes(no).CopyTo(b, 28); Marshal.Copy(b, 0, p, 88); if (ResolveIpNetEntry2(p, IntPtr.Zero) != 0) return null; Marshal.Copy(p, b, 0, 88); return BitConverter.ToInt32(b, 72) == 6 && b.Skip(40).Take(6).Any(x => x != 0) ? MacYaz(b, 40, 6) : null; } finally { Marshal.FreeHGlobal(p); } }
        public static string GecitMac() { var k = Baglanti(); return k == null ? null : GecitMacBul(k); }
        static string GecitMacBul(AgKart k) { Tuple<string, int> v; return Komsular(k.No).TryGetValue(Sayi(k.Gecit), out v) ? v.Item1 : Sor(Sayi(k.Gecit), k.No); }

        // ------------------------------------------------------------ DNS / mDNS
        static byte[] DnsSoru(int id, bool ozyineli, params string[] adlar) { var l = new List<byte> { (byte)(id >> 8), (byte)id, (byte)(ozyineli ? 1 : 0), 0, (byte)(adlar.Length >> 8), (byte)adlar.Length, 0, 0, 0, 0, 0, 0 }; foreach (string a in adlar) { foreach (string p in a.Split('.')) { var b = Encoding.UTF8.GetBytes(p); l.Add((byte)b.Length); l.AddRange(b); } l.AddRange(new byte[] { 0, 0, 12, 0, 1 }); } return l.ToArray(); }
        static string DnsAd(byte[] b, ref int i) { var l = new List<string>(); int p = i, atla = 0; bool git = false; while (p < b.Length) { int n = b[p]; if (n == 0) { p++; if (!git) i = p; break; } if ((n & 0xC0) == 0xC0) { if (p + 1 >= b.Length || ++atla > 20) throw new FormatException(); int y = (n & 0x3F) << 8 | b[p + 1]; if (!git) i = p + 2; git = true; p = y; continue; } if (p + 1 + n > b.Length) throw new FormatException(); l.Add(Encoding.UTF8.GetString(b, p + 1, n).Replace('.', '\u2024')); p += n + 1; } return string.Join(".", l.ToArray()); }
        class Dk { public string Ad, Hedef = ""; public int Tur; public List<string> Txt = new List<string>(); }
        static List<Dk> DnsCoz(byte[] b)
        {
            var r = new List<Dk>(); if (b.Length < 12 || (b[2] & 0x80) == 0) return r; int i = 12, q = b[4] << 8 | b[5], n = (b[6] << 8 | b[7]) + (b[8] << 8 | b[9]) + (b[10] << 8 | b[11]);
            try { for (int k = 0; k < q; k++) { DnsAd(b, ref i); i += 4; } for (int k = 0; k < n && i < b.Length; k++) { var d = new Dk { Ad = DnsAd(b, ref i) }; d.Tur = b[i] << 8 | b[i + 1]; int u = b[i + 8] << 8 | b[i + 9]; i += 10; int s = i + u; if (s > b.Length) break; int j = i; if (d.Tur == 12) d.Hedef = DnsAd(b, ref j); else if (d.Tur == 33) { j += 6; d.Hedef = DnsAd(b, ref j); } else if (d.Tur == 16) while (j < s) { int z = b[j++]; if (z == 0 || j + z > s) break; d.Txt.Add(Encoding.UTF8.GetString(b, j, z)); j += z; } r.Add(d); i = s; } } catch { } return r;
        }
        static string Ters(uint ip) { return (ip & 255) + "." + (ip >> 8 & 255) + "." + (ip >> 16 & 255) + "." + (ip >> 24) + ".in-addr.arpa"; }
        static string Duz(string s) { return Y.Temiz((s ?? "").Replace('\u2024', '.').Replace('\t', ' ')); }
        static void MdnsIsle(AgCihaz c, List<Dk> l)
        {
            string ornek = ""; int onem = 0; foreach (var d in l)
            {
                string ad = d.Tur == 12 && d.Ad.StartsWith("_") ? d.Hedef : d.Tur == 33 || d.Tur == 16 ? d.Ad : ""; var m = Regex.Match(ad, @"^(?:(.*)\.)?(_[^.]+)\._(?:tcp|udp)\.local$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                if (m.Success) { string sv = m.Groups[2].Value.ToLowerInvariant(), o = Duz(m.Groups[1].Value); c.Servis.Add(sv); if (sv == "_raop") o = o.Substring(o.IndexOf('@') + 1); int v = sv == "_airplay" || sv == "_raop" ? 5 : sv == "_companion-link" || sv == "_androidtvremote2" ? 4 : sv == "_ipp" || sv == "_printer" || sv == "_pdl-datastream" ? 4 : sv == "_smb" || sv == "_workstation" ? 2 : 0; if (v > onem && o != "" && !Regex.IsMatch(o, "^[0-9A-Fa-f-]{12,}$")) { onem = v; ornek = o; } }
                foreach (string t in d.Txt) if (t.StartsWith("fn=") && t.Length > 3) { onem = 9; ornek = Duz(t.Substring(3)); } else if (t.StartsWith("md=") && c.Tip == "") c.Tip = Duz(t.Substring(3)); else if (t.StartsWith("ty=")) { onem = 6; ornek = Duz(t.Substring(3)); }
                string h = d.Tur == 33 ? d.Hedef : d.Tur == 1 ? d.Ad : d.Tur == 12 && d.Ad.EndsWith(".arpa") ? d.Hedef : ""; if (h.EndsWith(".local", StringComparison.OrdinalIgnoreCase) && c.AdD == "") { h = Duz(h.Substring(0, h.Length - 6)); if (!Regex.IsMatch(h, "^[0-9A-Fa-f-]{12,}$")) c.AdD = h; }
            }
            if (ornek != "" && (c.AdM == "" || onem >= 6)) c.AdM = ornek;
        }
        static readonly byte[] NBSTAT = new byte[] { 0x50, 0x43, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0x20, 0x43, 0x4B }.Concat(Enumerable.Repeat((byte)0x41, 30)).Concat(new byte[] { 0, 0, 0x21, 0, 1 }).ToArray();
        static string NbAd(byte[] b) { if (b.Length < 57 || b[12] != 0x20) return ""; int n = b[56]; for (int i = 0; i < n && 57 + i * 18 + 18 <= b.Length; i++) { int p = 57 + i * 18; if (b[p + 15] == 0 && (b[p + 16] & 0x80) == 0) return Duz(Encoding.Default.GetString(b, p, 15).TrimEnd()); } return ""; }

        // ------------------------------------------------------------ tarama
        public static List<AgCihaz> Tara(Action<string> adim)
        {
            lock (kilit)
            {
                Calisiyor = true; try
                {
                    var k = Baglanti(); if (k == null) throw new Exception("Bir ağa bağlı değilsiniz."); uint ben = Sayi(k.Ip), ag = ben & k.Maske, son = ag | ~k.Maske, gec = Sayi(k.Gecit); adim("Cihazlar aranıyor… On beş saniye kadar sürer."); var gelen = new List<Tuple<uint, int, byte[]>>(); bool dur = false; var lc = new Dictionary<uint, string>();
                    SonNot = k.Daraltildi ? "Ağınız çok geniş; yalnız bu bilgisayarın bulunduğu 256 adreslik bölüm tarandı, diğer bölümlerdeki cihazlar listede yok." : "";
                    using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
                    {
                        s.Bind(new IPEndPoint(IPAddress.Any, 0));      // ilk gönderim başarısız olsa da dinleyici bağlı bir sokete sahip olsun
                        try { s.IOControl(unchecked((int)0x9800000C), new byte[] { 0, 0, 0, 0 }, null); s.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastInterface, k.Ip.GetAddressBytes()); s.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastTimeToLive, 4); s.ReceiveBufferSize = 1 << 20; } catch { } Action<byte[], IPAddress, int> yolla = (b, a, p) => { try { s.SendTo(b, new IPEndPoint(a, p)); } catch { } };
                        var mdns = IPAddress.Parse("224.0.0.251"); var ssdp = IPAddress.Parse("239.255.255.250"); var sor = DnsSoru(0, false, "_googlecast._tcp.local", "_airplay._tcp.local", "_raop._tcp.local", "_companion-link._tcp.local", "_androidtvremote2._tcp.local", "_ipp._tcp.local", "_printer._tcp.local", "_pdl-datastream._tcp.local", "_hap._tcp.local", "_spotify-connect._tcp.local", "_smb._tcp.local", "_workstation._tcp.local", "_sonos._tcp.local", "_services._dns-sd._udp.local"); var ara = Encoding.ASCII.GetBytes("M-SEARCH * HTTP/1.1\r\nHOST: 239.255.255.250:1900\r\nMAN: \"ssdp:discover\"\r\nMX: 2\r\nST: upnp:rootdevice\r\n\r\n");
                        yolla(sor, mdns, 5353); s.ReceiveTimeout = 400; var al = new Thread(() => { var b = new byte[9000]; while (!dur) try { EndPoint u = new IPEndPoint(IPAddress.Any, 0); int n = s.ReceiveFrom(b, ref u); lock (gelen) if (gelen.Count < 20000) gelen.Add(Tuple.Create(Sayi(((IPEndPoint)u).Address), ((IPEndPoint)u).Port, b.Take(n).ToArray())); } catch (SocketException x) { if (x.SocketErrorCode != SocketError.TimedOut) Thread.Sleep(50); } catch (ObjectDisposedException) { return; } catch (Exception x) { Y.Gunluk("ağ dinleme", x); return; } }) { IsBackground = true }; al.Start();
                        string gm0 = GecitMacBul(k); bool ilkmi = !Oku().Any(x => x.Gecit == gm0); for (int tur = 0; tur < (ilkmi ? 5 : 3); tur++) {      // her turda Windows üç kez sorar; uyuyan cihazlar için ilk tarama uzun
                            var var_ = Komsular(k.No); int n = 0; for (uint i = ag + 1; i < son; i++) { Tuple<string, int> v; if (i == ben || (var_.TryGetValue(i, out v) && v.Item2 == 5 && tur > 0)) continue; yolla(NBSTAT, Adres(i), 137); if (++n % 32 == 0) Thread.Sleep(15); } yolla(sor, mdns, 5353); yolla(ara, ssdp, 1900); Thread.Sleep(3300); }
                        // yanıt verenler; emin olunmayanlara bir kez daha sor
                        var kom = Komsular(k.No).Where(x => x.Key > ag && x.Key < son && x.Key != ben).ToList(); foreach (var x in kom.Where(x => x.Value.Item2 == 5)) lc[x.Key] = x.Value.Item1; adim("Yanıtlar doğrulanıyor…"); var bek = kom.Where(x => x.Value.Item2 != 5).Select(x => x.Key).ToList(); if (!lc.ContainsKey(gec) && !bek.Contains(gec)) bek.Add(gec); var is_ = bek.Select(x => { var t = new Thread(() => { string m = Sor(x, k.No); if (m != null) lock (lc) lc[x] = m; }, 131072) { IsBackground = true }; t.Start(); return t; }).ToList(); foreach (var t in is_) t.Join(6000);
                        adim("Adları soruluyor…"); List<uint> ipler; lock (lc) ipler = lc.Keys.ToList(); for (int t = 0; t < 2; t++) { foreach (uint i in ipler) { yolla(DnsSoru((int)(i & 0xFFFF), false, Ters(i)), k.Gecit, 53); yolla(DnsSoru(0, false, Ters(i)), mdns, 5353); if (t == 0) yolla(NBSTAT, Adres(i), 137); } Thread.Sleep(900); } dur = true; al.Join(1000);
                    }
                    var d = new Dictionary<uint, AgCihaz>(); string gm; lock (lc) { if (!lc.TryGetValue(gec, out gm)) gm = ""; foreach (var x in lc) d[x.Key] = new AgCihaz { Ip = Adres(x.Key).ToString(), Mac = x.Value }; } d[ben] = new AgCihaz { Ip = k.Ip.ToString(), Mac = k.Mac, AdN = Environment.MachineName }; if (gm == "") throw new Exception("Modem yanıt vermedi, biraz sonra yeniden deneyin.");
                    var yer = new Dictionary<uint, List<string>>(); foreach (var g in gelen)
                    {
                        AgCihaz c; if (g.Item2 == 53 && g.Item1 == gec) { if (g.Item3.Length < 12) continue; int id = g.Item3[0] << 8 | g.Item3[1]; foreach (var x in DnsCoz(g.Item3)) if (x.Tur == 12) { var h = d.FirstOrDefault(y => (y.Key & 0xFFFF) == id).Value; if (h != null && h.AdD == "") h.AdD = Duz(x.Hedef).Split('.')[0]; } continue; }
                        if (!d.TryGetValue(g.Item1, out c)) continue; try { if (g.Item2 == 137) { string n = NbAd(g.Item3); if (n != "") c.AdN = n; } else if (g.Item2 == 5353) MdnsIsle(c, DnsCoz(g.Item3)); else { var m = Regex.Match(Encoding.ASCII.GetString(g.Item3), @"^LOCATION:\s*(http://\S+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline); if (m.Success) { List<string> yl; if (!yer.TryGetValue(g.Item1, out yl)) yer[g.Item1] = yl = new List<string>(); if (yl.Count < 4 && !yl.Contains(m.Groups[1].Value)) yl.Add(m.Groups[1].Value); } } } catch { }
                    }
                    // geç yanıt veren cihazın iş parçacığı, sonuçlar toplandıktan sonra kayda dokunmasın
                    if (yer.Count > 0) { adim("Televizyon ve benzeri cihazlar okunuyor…"); var bb = new Bayrak(); var ts = yer.Select(x => { var t = new Thread(() => { foreach (string a in x.Value) Upnp(d[x.Key], x.Key, a, bb); }) { IsBackground = true }; t.Start(); return t; }).ToList(); var sn = System.Diagnostics.Stopwatch.StartNew(); foreach (var t in ts) t.Join(Math.Max(0, 8000 - (int)sn.ElapsedMilliseconds)); lock (bb) bb.Bitti = true; }
                    Uretici(d.Values); foreach (var x in d) { var c = x.Value; c.Ad = (x.Key == gec ? new[] { c.AdD, c.AdN, c.AdU, c.AdM } : new[] { c.AdM, c.AdU, c.AdN, c.AdD }).FirstOrDefault(y => y != "") ?? ""; if (Regex.IsMatch(c.Ad, @"^(\d+[.-]){3}\d+$|^(unknown|localhost|android|\*)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) c.Ad = ""; c.Tur = Tahmin(c, x.Key == gec, x.Key == ben); }
                    return Birlestir(d.Values.GroupBy(x => x.Mac).Select(g => { var c = g.First(); if (g.Count() > 1) c.Ip = string.Join(", ", g.Select(x => x.Ip).ToArray()); return c; }).ToList(), gm, k.Mac);
                }
                finally { Calisiyor = false; }
            }
        }
        // Açıklama dosyası yalnız yanıtı veren cihazın kendisinden okunur
        static void Upnp(AgCihaz c, uint ip, string adres, Bayrak bb)
        {
            try
            {
                Uri u; IPAddress h; if (!Uri.TryCreate(adres, UriKind.Absolute, out u) || !IPAddress.TryParse(u.Host, out h) || h.AddressFamily != AddressFamily.InterNetwork || Sayi(h) != ip) return; var q = (HttpWebRequest)WebRequest.Create(u); q.Timeout = q.ReadWriteTimeout = 2500; q.AllowAutoRedirect = false; q.Proxy = null; string s; using (var r = q.GetResponse()) using (var o = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) { var b = new char[65536]; int n = 0, z; while (n < b.Length && (z = o.Read(b, n, b.Length - n)) > 0) n += z; s = new string(b, 0, n); }
                lock (bb) { if (bb.Bitti) return; UpnpIsle(c, s); }
            }
            catch { }
        }
        static void UpnpIsle(AgCihaz c, string s)
        {
            {
                Func<string, string> al = e => { var m = Regex.Match(s, "<" + e + @">\s*([^<]{1,120}?)\s*</" + e + ">", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); return m.Success ? Duz(WebUtility.HtmlDecode(m.Groups[1].Value)) : ""; }; string fa = al("friendlyName"); bool ana = Regex.IsMatch(s, "InternetGatewayDevice"), yan = Regex.IsMatch(fa, "MediaShare|DLNA|WPS|Printer Service|^(\\d+\\.){3}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); if (fa != "" && (c.AdU == "" || ana) && (ana || !yan)) c.AdU = fa; if (c.Marka == "") c.Marka = al("manufacturer"); if (c.Tip == "") c.Tip = al("modelName"); if (Regex.IsMatch(s, "MediaRenderer|dial-multiscreen", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) c.Servis.Add("ekran"); if (Regex.IsMatch(s, "InternetGatewayDevice", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) c.Servis.Add("modem");
            }
        }
        static void Uretici(IEnumerable<AgCihaz> l)
        {
            var ist = new Dictionary<string, List<AgCihaz>>(); foreach (var c in l) { if (c.Gizli || c.Mac.Length < 17) continue; string h = c.Mac.Replace(":", ""); foreach (string p in new[] { h.Substring(0, 6), h.Substring(0, 7) }) { List<AgCihaz> q; if (!ist.TryGetValue(p, out q)) ist[p] = q = new List<AgCihaz>(); q.Add(c); } } if (ist.Count == 0) return;
            using (var s = typeof(AgTara).Assembly.GetManifestResourceStream("uretici.gz")) using (var g = new GZipStream(s, CompressionMode.Decompress)) using (var r = new StreamReader(g, Encoding.UTF8)) { string x; while ((x = r.ReadLine()) != null) { int i = x.IndexOf('\t'); if (i < 0) continue; foreach (string p in x.Substring(i + 1).Split(',')) { List<AgCihaz> q; if (ist.TryGetValue(p, out q)) foreach (var c in q) if (c.Uretici == "" || p.Length == 7) c.Uretici = Kisalt(x.Substring(0, i)); } } }
        }
        static string Kisalt(string s) { string k = Regex.Replace(s, @"[,.]?\s*\b(Co|Ltd|Inc|Corp|Corporation|Limited|LLC|GmbH|S\.?A|A\.?S|B\.?V|Company|Incorporated|International|Technolog(y|ies)|Electronics|Communications?|Industries|Industrial|Trading|Ticaret|Sanayi|Ve|San|Tic)\b\.?", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); k = Regex.Replace(k, @"\([^)]*\)|[,.]+\s*$", "").Trim(' ', ',', '.', '&'); return k.Length >= 2 ? k : s; }
        static string Tahmin(AgCihaz c, bool modem, bool ben)
        {
            if (modem) return "Modem"; if (ben) return "Bu bilgisayar"; string a = (c.AdM + " " + c.AdU + " " + c.AdN + " " + c.AdD + " " + c.Tip + " " + c.Marka).ToLowerInvariant(), u = (c.Uretici + " " + c.Marka).ToLowerInvariant(); Func<string, bool> v = d => Regex.IsMatch(a, d), w = d => Regex.IsMatch(u, d);
            if (v("iphone")) return "iPhone"; if (v("ipad")) return "iPad"; if (v("apple ?tv|appletv")) return "Apple TV"; if (v("macbook|imac|mac-?mini")) return "Mac bilgisayar"; if (v("watch")) return "Akıllı saat"; if (v("playstation|ps[45]\\b|xbox|nintendo")) return "Oyun konsolu"; if (c.Servis.Contains("_ipp") || c.Servis.Contains("_printer") || c.Servis.Contains("_pdl-datastream") || v("laserjet|officejet|deskjet|printer|yazici|epson|brother|canon")) return "Yazıcı";
            if (v("chromecast|google home|nest (mini|hub|audio)|homepod|sonos|soundbar|speaker")) return v("chromecast") ? "Chromecast" : "Hoparlör"; if (v("\\b(smart ?)?tv\\b|bravia|webos|tizen|roku|fire ?tv|vestel|android ?tv") || c.Servis.Contains("_androidtvremote2") || (c.Servis.Contains("_googlecast") && !v("home|nest"))) return "Televizyon"; if (v("galaxy|redmi|poco|huawei|oppo|realme|pixel|oneplus|sm-[a-z]\\d|^ *android|phone|telefon")) return v("tab\\b|pad\\b") ? "Tablet" : "Telefon";
            if (v("camera|ipcam|kamera|\\bnvr|\\bdvr") || w("hikvision|dahua|ezviz|reolink|uniview")) return "Güvenlik kamerası"; if (w("espressif|tuya|shelly|sonoff|itead|yeelight|philips lighting|signify")) return "Akıllı ev cihazı"; if (c.Servis.Contains("modem") || v("router|access ?point|repeater|extender|range")) return "Modem / kablosuz yayın cihazı"; if (c.AdN != "" || v("desktop-|laptop|-pc\\b|pc-")) return "Bilgisayar";
            if (c.Servis.Contains("ekran")) return "Televizyon ya da medya cihazı"; if (c.Servis.Contains("_companion-link") || c.Servis.Contains("_airplay") || w("^apple")) return "Apple cihazı"; if (w("canon|epson|brother|lexmark|kyocera|ricoh|xerox")) return "Yazıcı"; if (w("vestel|arcelik|arçelik|lg innotek|hisense|tcl")) return "Televizyon ya da ev aleti"; if (w("nintendo|sony interactive")) return "Oyun konsolu"; if (w("xiaomi|oppo|vivo|oneplus|realme|motorola|samsung|huawei device|honor")) return "Telefon ya da akıllı cihaz"; if (w("tp-link|zyxel|zte|huawei|ubiquiti|mikrotik|keenetic|netgear|d-link|asustek|airties")) return "Ağ cihazı"; if (w("intel|liteon|azurewave|hon hai|realtek|dell|hewlett|lenovo|micro-star|giga-byte|rivet|chicony")) return "Bilgisayar olabilir"; if (c.Gizli) return "Telefon ya da tablet olabilir"; return "";
        }

        // ------------------------------------------------------------ kayıt
        const string ZB = "yyyy-MM-dd HH:mm";
        public static List<AgCihaz> Oku() { lock (dosyaKilit) { var l = new List<AgCihaz>(); try { if (File.Exists(Dosya)) foreach (string s in File.ReadAllLines(Dosya, Encoding.UTF8)) { var p = s.Split('\t'); DateTime a, b; if (p.Length < 10 || !DateTime.TryParseExact(p[2], ZB, CultureInfo.InvariantCulture, DateTimeStyles.None, out a) || !DateTime.TryParseExact(p[3], ZB, CultureInfo.InvariantCulture, DateTimeStyles.None, out b)) continue; l.Add(new AgCihaz { Gecit = p[0], Mac = p[1], Ilk = a, Son = b, Hal = p[4], Takma = p[5], Ad = p[6], Tur = p[7], Uretici = p[8], Ip = p[9] }); } } catch (Exception e) { Y.Gunluk("ağ cihazları", e); } return l; } }
        static void Yaz(List<AgCihaz> l) { lock (dosyaKilit) { string g = Dosya + ".yeni"; File.WriteAllLines(g, l.Select(c => string.Join("\t", new[] { c.Gecit, c.Mac, c.Ilk.ToString(ZB, CultureInfo.InvariantCulture), c.Son.ToString(ZB, CultureInfo.InvariantCulture), c.Hal, Duz(c.Takma), Duz(c.Ad), c.Tur, Duz(c.Uretici), c.Ip })).ToArray(), Encoding.UTF8); if (File.Exists(Dosya)) File.Replace(g, Dosya, null); else File.Move(g, Dosya); } }
        static List<AgCihaz> Birlestir(List<AgCihaz> yeni, string gecit, string ben)
        {
            lock (dosyaKilit)
            {
                var l = Oku(); var z = DateTime.Now; var eski = l.Where(x => x.Gecit == gecit).ToList(); bool ilk = eski.Count == 0 || z - eski.Min(x => x.Ilk) < TimeSpan.FromMinutes(30);      // ilk yarım saatte çıkanlar da baştan beri var sayılır
                var simdiki = new HashSet<string>(yeni.Select(x => x.Mac)); var alinan = new HashSet<AgCihaz>();
                foreach (var c in yeni)
                {
                    var e = eski.FirstOrDefault(x => x.Mac == c.Mac);
                    // gizli (rastgele) adresini değiştiren telefon: aynı adla görülen eski kayıt aynı cihazdır, yeni sayılmaz
                    if (e == null && c.Gizli && c.Ad != "") { e = eski.Where(x => x.Gizli && x.Ad == c.Ad && !simdiki.Contains(x.Mac) && !alinan.Contains(x)).OrderByDescending(x => x.Son).FirstOrDefault(); if (e != null) e.Mac = c.Mac; }
                    if (e == null) { e = new AgCihaz { Gecit = gecit, Mac = c.Mac, Ilk = z, Hal = c.Mac == gecit || c.Mac == ben ? "tanidik" : ilk ? "ilk" : "yeni" }; l.Add(e); }
                    alinan.Add(e); e.Son = z; e.Ip = c.Ip; e.Simdi = true; if (c.Ad != "") e.Ad = c.Ad; if (c.Uretici != "") e.Uretici = c.Uretici; if (c.Tur != "" && !(c.Tur.EndsWith("olabilir") && e.Tur != "")) e.Tur = c.Tur; else if (e.Tur == "") e.Tur = c.Tur;
                }
                // adını vermediğiniz, tanımadığınız ve 30 gündür görünmeyen gizli adresler listeyi şişirmesin
                l.RemoveAll(x => x.Gecit == gecit && x.Gizli && x.Takma == "" && x.Hal != "tanidik" && !x.Simdi && x.Son < z.AddDays(-30));
                Yaz(l); return l.Where(x => x.Gecit == gecit).ToList();
            }
        }
        public static void Degis(AgCihaz c, Action<AgCihaz> f) { f(c); lock (dosyaKilit) { var l = Oku(); var e = l.FirstOrDefault(x => x.Gecit == c.Gecit && x.Mac == c.Mac); if (e != null) { f(e); Yaz(l); } } }
        public static int YeniSayisi() { string g = Ayar.Al("agson"); return Oku().Count(x => x.Gecit == g && x.Hal == "yeni"); }

        // Arka planda yalnız kullanıcının izlemeyi açtığı ağda çalışır
        public static void ArkadaTara()
        {
            if (Calisiyor) return; new Thread(() =>
            {
                // yalnız bu taramada ilk kez görülenler bildirilir
                try { string g = GecitMac(); if (string.IsNullOrEmpty(g) || g != Ayar.Al("agizle")) return; var bas = DateTime.Now.AddMinutes(-1); var l = Tara(s => { }).Where(x => x.Hal == "yeni" && x.Ilk >= bas).ToList(); if (l.Count > 0) Nobetci.Bildir("Ağa yeni cihaz bağlandı", l[0].GorunenAd + (l[0].Uretici != "" && !l[0].GorunenAd.Contains(l[0].Uretici) ? " (" + l[0].Uretici + ")" : "") + (l.Count > 1 ? " ve " + (l.Count - 1) + " cihaz daha" : "")); } catch (Exception e) { Y.Gunluk("ağ izleme", e); }
            }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start();
        }
    }

    static class AgSayfa
    {
        static string sonGecit; static List<AgCihaz> sonListe;
        public static void Unut() { sonListe = null; sonGecit = null; }      // kayıt silinince eski liste ekranda kalmasın
        public static UIElement Yap(AnaPencere p)
        {
            var sp = new StackPanel { MaxWidth = 1500 }; var ic = new StackPanel(); var dg = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) }; var du = Arayuz.Yazi("", 13.5, "Ikincil"); du.VerticalAlignment = VerticalAlignment.Center; var liste = new StackPanel(); Button b = null;
            ic.Children.Add(Arayuz.Yazi("Modeminize bağlı cihazlar", 16, "Yazi", true)); ic.Children.Add(Arayuz.Yazi("Tarama yalnız bulunduğunuz ağa sorar, internete bir şey göndermez. Kendi ağınızda kullanın; iş yeri ağında bilgi işlem birimi taramayı uygunsuz bulabilir.", 13.5, "Ikincil"));
            b = Arayuz.Dugme("Ağı tara", () => { b.IsEnabled = false; du.Text = "Başlıyor…"; new Thread(() => { List<AgCihaz> l = null; string h = null; try { l = AgTara.Tara(s => p.Ui(() => du.Text = s)); } catch (Exception e) { h = e.Message; } p.Ui(() => { b.IsEnabled = true; if (h != null) { du.Text = "Taranamadı: " + h; return; } sonListe = l; sonGecit = l.Count > 0 ? l[0].Gecit : ""; Ayar.Koy("agson", sonGecit); int y = l.Count(x => x.Simdi && x.Hal == "yeni"); du.Text = "Bağlı " + l.Count(x => x.Simdi) + " cihaz bulundu" + (y > 0 ? ", " + y + " tanesi yeni." : ".") + (AgTara.SonNot != "" ? " " + AgTara.SonNot : ""); Doldur(liste, l, p); }); }) { IsBackground = true }.Start(); }, "AnaDugme"); b.Margin = new Thickness(0, 0, 8, 0); dg.Children.Add(b);
            var mo = Arayuz.Dugme("Modemin sayfasını aç", () => { var k = AgTara.Baglanti(); if (k == null) Arayuz.Bildir("Bir ağa bağlı değilsiniz."); else Y.Ac("http://" + k.Gecit + "/"); }); mo.Margin = new Thickness(0, 0, 14, 0); dg.Children.Add(mo); dg.Children.Add(du); ic.Children.Add(dg); var ku = Arayuz.Kutu(ic); ku.Margin = new Thickness(0, 0, 0, 14); sp.Children.Add(ku); sp.Children.Add(liste);
            if (sonListe == null) { sonGecit = Ayar.Al("agson"); var e = AgTara.Oku().Where(x => x.Gecit == sonGecit).ToList(); if (e.Count > 0) sonListe = e; } if (sonListe != null) { du.Text = sonListe.Any(x => x.Simdi) ? "Son tarama: " + Y.Tarih(sonListe.Max(x => x.Son)) : "Önceki taramanın listesi. Şu anki durumu görmek için tarayın."; Doldur(liste, sonListe, p); }
            sp.Children.Add(ArkaPlan.Kutu("agizle", "Yeni cihaz uyarısı", "Açarsanız bu ağ on dakikada bir taranır; listede olmayan bir cihaz bağlanınca saatin yanında bildirim çıkar. Başka bir ağa geçtiğinizde tarama yapmaz.", "Bu ağa yeni cihaz bağlanınca haber ver", () => { try { return AgTara.GecitMac(); } catch { return null; } }));
            sp.Children.Add(Arayuz.NotYap(new Not { Metin = "Uykudaki telefon yanıt vermeyebilir; eksik görünüyorsa birkaç dakika sonra yeniden tarayın. \"Gizli adres\" yazanlar gerçek adresini saklayan telefon ve bilgisayarlardır. Tanımadığınız bir cihaz varsa önce evdekilere sorun, sonra modemin sayfasından Wi-Fi şifresini değiştirin." }, p.Eylem)); return sp;
        }
        static void Doldur(StackPanel sp, List<AgCihaz> l, AnaPencere p)
        {
            sp.Children.Clear(); foreach (bool simdi in new[] { true, false })
            {
                var q = l.Where(x => x.Simdi == simdi).OrderByDescending(x => x.Hal == "yeni"); var s = (simdi ? q.ThenBy(x => x.IpSira) : q.ThenByDescending(x => x.Son)).ToList(); if (s.Count == 0) continue; var ic = new StackPanel(); ic.Children.Add(Arayuz.Yazi(simdi ? "Şu an bağlı (" + s.Count + ")" : l.Any(x => x.Simdi) ? "Daha önce görülenler (" + s.Count + ")" : "Kayıtlı cihazlar (" + s.Count + ")", 16, "Yazi", true, new Thickness(0, 0, 0, 4)));
                foreach (var c in s) ic.Children.Add(Satir(c, () => Doldur(sp, l, p), p)); var ku = Arayuz.Kutu(ic); ku.Margin = new Thickness(0, 0, 0, 14); sp.Children.Add(ku);
            }
        }
        static UIElement Satir(AgCihaz c, Action yenile, AnaPencere p)
        {
            var d = new DockPanel { Margin = new Thickness(0, 8, 0, 8) }; var dg = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0) }; DockPanel.SetDock(dg, Dock.Right); if (c.Hal != "tanidik") { var t = Arayuz.Dugme("Tanıyorum", () => { AgTara.Degis(c, x => x.Hal = "tanidik"); yenile(); }); t.Margin = new Thickness(0, 0, 8, 0); dg.Children.Add(t); } dg.Children.Add(Arayuz.Dugme("Ad ver", () => new AdPencere(c, yenile).Goster(p))); d.Children.Add(dg);
            var i = Arayuz.Yazi(c.Hal == "yeni" ? "!" : c.Hal == "tanidik" ? "✓" : "", 15, c.Hal == "yeni" ? "Uyari" : "Iyi", true); i.Width = 20; i.Visibility = Visibility.Visible; DockPanel.SetDock(i, Dock.Left); d.Children.Add(i);
            var y = new StackPanel(); y.Children.Add(Arayuz.Yazi(c.GorunenAd + (c.Hal == "yeni" ? "  ·  yeni" : ""), 14.5, "Yazi", true)); Func<string[], string> bir = a => string.Join("  ·  ", a.Where(x => x != "").ToArray()); y.Children.Add(Arayuz.Yazi(bir(new[] { c.Tur != c.GorunenAd ? c.Tur : "", c.Takma != "" && c.Ad != c.Takma ? c.Ad : "", c.Gizli ? "gizli adres" : c.Uretici, c.Ip, c.Mac }), 13, "Ikincil")); y.Children.Add(Arayuz.Yazi(bir(new[] { "İlk görülme " + Y.Tarih(c.Ilk), c.Simdi ? "" : "son görülme " + Y.Tarih(c.Son) }), 13, "Ikincil")); d.Children.Add(y); return d;
        }
    }
    class AdPencere : TestPencere
    {
        public AdPencere(AgCihaz c, Action bitti) : base("Cihaza ad verin", (c.Tur != "" ? c.Tur + ", " : "") + c.Ip, 420)
        {
            var t = new TextBox { Text = c.Takma, MaxLength = 60, Tag = "Örneğin: salon televizyonu" }; t.SetResourceReference(FrameworkElement.StyleProperty, "Girdi"); System.Windows.Automation.AutomationProperties.SetName(t, "Cihazın adı"); Ic.Children.Add(t); Action kay = () => { string s = t.Text.Trim(); AgTara.Degis(c, x => { x.Takma = s; if (s != "") x.Hal = "tanidik"; }); Close(); bitti(); }; var b = Arayuz.Dugme("Kaydet", kay, "AnaDugme"); b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 14, 0, 0); b.IsDefault = true; Ic.Children.Add(b); Loaded += (s, e) => { t.Focus(); t.SelectAll(); };
        }
    }
}
