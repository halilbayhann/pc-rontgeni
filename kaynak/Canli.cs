// Canlı ölçüm: işlemci, bellek, disk, ağ, ekran kartı ve süreçler (yönetici gerekmez)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;

namespace PCRontgeni
{
    class Surec { public int Pid; public string Ad; public double Cpu, Ram; public long Zaman; }
    class Olcum { public double Cpu, RamYuzde, RamKul, RamTop, DiskYuzde, DiskOku, DiskYaz, AgIndir, AgYukle, Gpu = -1; public double[] Cekirdek = new double[0]; public List<Surec> Surecler = new List<Surec>(); public int SurecSayisi; }

    class CanliOlcer
    {
        long oBos, oCek, oKul; long[,] oC; readonly Dictionary<int, long[]> oDisk = new Dictionary<int, long[]>(); long oAl, oVer; readonly Stopwatch sw = Stopwatch.StartNew(); double oT; Dictionary<int, long> oSurec = new Dictionary<int, long>(); double oSt;
        double sonGpu = -1; int gpuSayac; volatile bool gpuVar = true, gpuCalisiyor;

        public Olcum Olc(bool surecler, bool gpu)
        {
            var r = new Olcum(); double t = sw.Elapsed.TotalSeconds, dt = Math.Max(0.05, t - oT); bool ilk = oT == 0; oT = t;
            long b, c, k; if (Win32.GetSystemTimes(out b, out c, out k)) { double top = (c - oCek) + (k - oKul); if (!ilk && top > 0) r.Cpu = Math.Max(0, Math.Min(100, 100 * (1 - (b - oBos) / top))); oBos = b; oCek = c; oKul = k; }
            try { Cekirdekler(r); } catch { }
            var m = new Win32.MEMORYSTATUSEX(); if (Win32.GlobalMemoryStatusEx(m)) { r.RamTop = m.TopFiz; r.RamKul = m.TopFiz - m.BosFiz; r.RamYuzde = 100 * r.RamKul / Math.Max(1, r.RamTop); }
            try { DiskOlc(r, dt, ilk); } catch { }
            try
            {
                long al = 0, ver = 0; foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) { if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback || n.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue; if (Regex.IsMatch(n.Description, "Filter|QoS|WFP|Wintun|TAP|Tailscale|Virtual", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) continue; var s = n.GetIPv4Statistics(); al += s.BytesReceived; ver += s.BytesSent; }
                if (!ilk) { r.AgIndir = Math.Max(0, (al - oAl) / dt); r.AgYukle = Math.Max(0, (ver - oVer) / dt); } oAl = al; oVer = ver;
            }
            catch { }
            if (gpu && gpuVar) { if (!gpuCalisiyor && gpuSayac++ % 3 == 0) { gpuCalisiyor = true; ThreadPool.QueueUserWorkItem(z => { try { sonGpu = GpuOlc(); } catch { } finally { gpuCalisiyor = false; } }); } r.Gpu = sonGpu; } // yavaş bilgisayarda saniyeler sürebilir, ölçümü bekletmesin
            if (surecler) try { Surecler(r, t); } catch (Exception e) { Y.Gunluk("süreçler", e); }
            return r;
        }
        void Cekirdekler(Olcum r)
        {
            int n = Environment.ProcessorCount, boy = 48; IntPtr p = Marshal.AllocHGlobal(n * boy);
            try
            {
                int g; if (Win32.NtQuerySystemInformation(8, p, n * boy, out g) != 0) return; var y = new long[n, 3]; r.Cekirdek = new double[n];
                for (int i = 0; i < n; i++) { long b = Marshal.ReadInt64(p, i * boy), c = Marshal.ReadInt64(p, i * boy + 8), k = Marshal.ReadInt64(p, i * boy + 16); y[i, 0] = b; y[i, 1] = c; y[i, 2] = k; if (oC != null) { double top = (c - oC[i, 1]) + (k - oC[i, 2]); if (top > 0) r.Cekirdek[i] = Math.Max(0, Math.Min(100, 100 * (1 - (b - oC[i, 0]) / top))); } } oC = y;
            }
            finally { Marshal.FreeHGlobal(p); }
        }
        void DiskOlc(Olcum r, double dt, bool ilk)
        {
            for (int i = 0; i < 10; i++)
            {
                IntPtr h = Win32.AcAygit(@"\\.\PhysicalDrive" + i, 0); if (h == Win32.GECERSIZ) continue; int n; var b = Win32.Io(h, 0x70020, null, 128, out n); Win32.CloseHandle(h); if (b == null) continue;
                var y = new[] { BitConverter.ToInt64(b, 0), BitConverter.ToInt64(b, 8), BitConverter.ToInt64(b, 32), BitConverter.ToInt64(b, 56) }; long[] o;       // okunan, yazılan, boşta, sorgu zamanı
                if (!ilk && oDisk.TryGetValue(i, out o)) { r.DiskOku += Math.Max(0, y[0] - o[0]) / dt; r.DiskYaz += Math.Max(0, y[1] - o[1]) / dt; double z = y[3] - o[3]; if (z > 0) r.DiskYuzde = Math.Max(r.DiskYuzde, Math.Max(0, Math.Min(100, 100 * (1 - (y[2] - o[2]) / z)))); } oDisk[i] = y;
            }
        }
        double GpuOlc()
        {
            var w = Y.Wmi(@"root\cimv2", "SELECT Name,UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine WHERE UtilizationPercentage>0", 5); if (w.Count == 0) { if (Y.Hatalar.Any(x => x.Contains("GPUEngine"))) { gpuVar = false; return -1; } return 0; }
            return Math.Min(100, w.GroupBy(x => Regex.Match(x.S("Name"), @"phys_\d+_eng_\d+").Value).Max(g => g.Sum(x => x.N("UtilizationPercentage"))));
        }
        void Surecler(Olcum r, double t)
        {
            int n = 1 << 19, g, st; IntPtr p = Marshal.AllocHGlobal(n);
            try
            {
                while ((st = Win32.NtQuerySystemInformation(5, p, n, out g)) == unchecked((int)0xC0000004) && n < (1 << 25)) { n *= 2; p = Marshal.ReAllocHGlobal(p, new IntPtr(n)); } if (st != 0) return;
                bool x64 = IntPtr.Size == 8; var y = new Dictionary<int, long>(); double dt = Math.Max(0.1, t - oSt); long k = p.ToInt64();
                while (true)
                {
                    IntPtr q = new IntPtr(k); int sonraki = Marshal.ReadInt32(q); long ram = Marshal.ReadInt64(q, 8), kul = Marshal.ReadInt64(q, 0x28), cek = Marshal.ReadInt64(q, 0x30); int uz = Marshal.ReadInt16(q, 0x38); IntPtr ad = Marshal.ReadIntPtr(q, x64 ? 0x40 : 0x3C); int pid = x64 ? (int)Marshal.ReadInt64(q, 0x50) : Marshal.ReadInt32(q, 0x44);
                    if (pid != 0)
                    {
                        long z = kul + cek, o; y[pid] = z; double c = oSurec.TryGetValue(pid, out o) ? (z - o) / 1e7 / dt / Environment.ProcessorCount * 100 : 0;
                        r.Surecler.Add(new Surec { Pid = pid, Ad = ad == IntPtr.Zero ? "Sistem" : Marshal.PtrToStringUni(ad, uz / 2), Ram = ram, Cpu = oSt == 0 ? 0 : Math.Max(0, Math.Min(100, c)), Zaman = z });
                    }
                    if (sonraki == 0) break; k += sonraki;
                }
                oSurec = y; oSt = t; r.SurecSayisi = r.Surecler.Count;
            }
            finally { Marshal.FreeHGlobal(p); }
        }
    }
}
