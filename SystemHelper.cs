using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Windows.Media;
using Microsoft.VisualBasic.Devices;

namespace CleanYourTVDesktop
{
    public static class SystemHelper
    {
        private static PerformanceCounter _cpuCounter;
        private static bool _cpuInitTried;

        public static Color ParseHexColor(string hex, Color fallback)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(hex)) return fallback;
                string h = hex.Trim();
                if (!h.StartsWith("#")) h = "#" + h;
                return (Color)ColorConverter.ConvertFromString(h);
            }
            catch
            {
                return fallback;
            }
        }

        public static Color ColorWithAlpha(Color c, double opacity)
        {
            byte a = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(opacity * 255.0)));
            return Color.FromArgb(a, c.R, c.G, c.B);
        }

        public static SolidColorBrush BrushFromHex(string hex, double opacity)
        {
            Color c = ParseHexColor(hex, Colors.White);
            var b = new SolidColorBrush(ColorWithAlpha(c, opacity));
            if (b.CanFreeze) b.Freeze();
            return b;
        }

        public static string FindEdgePath()
        {
            string[] candidates = new string[]
            {
                @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Microsoft\Edge\Application\msedge.exe"
            };
            foreach (string c in candidates)
            {
                if (File.Exists(c)) return c;
            }
            return null;
        }

        public static void LaunchAppTile(AppTile tile, bool useEdgeAppMode, out string error)
        {
            error = null;
            if (tile == null || string.IsNullOrWhiteSpace(tile.Target))
            {
                error = "Target aplikasi kosong.";
                return;
            }

            try
            {
                if (string.Equals(tile.TargetType, "url", StringComparison.OrdinalIgnoreCase))
                {
                    if (tile.Target.StartsWith("ms-", StringComparison.OrdinalIgnoreCase))
                    {
                        Process.Start(new ProcessStartInfo(tile.Target) { UseShellExecute = true });
                        return;
                    }

                    string edge = useEdgeAppMode ? FindEdgePath() : null;
                    if (!string.IsNullOrEmpty(edge) &&
                        (tile.Target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                         tile.Target.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = edge,
                            Arguments = "--app=\"" + tile.Target + "\" --start-maximized",
                            UseShellExecute = false
                        };
                        Process.Start(psi);
                    }
                    else
                    {
                        Process.Start(new ProcessStartInfo(tile.Target) { UseShellExecute = true });
                    }
                }
                else if (string.Equals(tile.TargetType, "folder", StringComparison.OrdinalIgnoreCase))
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", "\"" + tile.Target + "\"") { UseShellExecute = true });
                }
                else
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = tile.Target,
                        Arguments = tile.Arguments ?? "",
                        UseShellExecute = true
                    };
                    Process.Start(psi);
                }
            }
            catch (Exception ex)
            {
                error = "Gagal membuka " + tile.Name + ": " + ex.Message;
            }
        }

        public static string GetNetworkSummary(out bool isOnline, out string ipAddress)
        {
            isOnline = false;
            ipAddress = "-";
            string bestName = "Offline";
            try
            {
                var nics = NetworkInterface.GetAllNetworkInterfaces();
                foreach (var nic in nics)
                {
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;

                    var props = nic.GetIPProperties();
                    foreach (var addr in props.UnicastAddresses)
                    {
                        if (addr.Address.AddressFamily == AddressFamily.InterNetwork &&
                            !IPAddress.IsLoopback(addr.Address))
                        {
                            isOnline = true;
                            ipAddress = addr.Address.ToString();
                            string kind = nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? "Wi-Fi" : "Ethernet";
                            bestName = kind + " · " + ipAddress;
                            if (nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                                return bestName;
                        }
                    }
                }
            }
            catch { }
            return bestName;
        }

        public static string GetSystemStatsLine()
        {
            try
            {
                int cpu = -1;
                if (!_cpuInitTried)
                {
                    _cpuInitTried = true;
                    try
                    {
                        _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                        _cpuCounter.NextValue();
                    }
                    catch { _cpuCounter = null; }
                }
                if (_cpuCounter != null)
                {
                    try { cpu = (int)Math.Round(_cpuCounter.NextValue()); } catch { }
                }

                string memText = "";
                try
                {
                    var ci = new ComputerInfo();
                    double freeGb = ci.AvailablePhysicalMemory / (1024.0 * 1024.0 * 1024.0);
                    double totalGb = ci.TotalPhysicalMemory / (1024.0 * 1024.0 * 1024.0);
                    memText = string.Format("RAM bebas {0:0.0} / {1:0.0} GB", freeGb, totalGb);
                }
                catch { }

                string diskText = "";
                try
                {
                    var drive = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
                    double freeDisk = drive.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
                    diskText = string.Format("Disk C: {0:0} GB bebas", freeDisk);
                }
                catch { }

                var parts = new List<string>();
                if (cpu >= 0) parts.Add("CPU " + cpu + "%");
                if (!string.IsNullOrEmpty(memText)) parts.Add(memText);
                if (!string.IsNullOrEmpty(diskText)) parts.Add(diskText);
                return string.Join("   ·   ", parts.ToArray());
            }
            catch
            {
                return "";
            }
        }

        public static string GetIndonesianGreeting()
        {
            int h = DateTime.Now.Hour;
            if (h >= 4 && h < 11) return "Selamat Pagi";
            if (h >= 11 && h < 15) return "Selamat Siang";
            if (h >= 15 && h < 19) return "Selamat Sore";
            return "Selamat Malam";
        }

        public static string GetIndonesianDate()
        {
            string[] days = { "Minggu", "Senin", "Selasa", "Rabu", "Kamis", "Jumat", "Sabtu" };
            string[] months = { "", "Januari", "Februari", "Maret", "April", "Mei", "Juni", "Juli", "Agustus", "September", "Oktober", "November", "Desember" };
            DateTime now = DateTime.Now;
            return days[(int)now.DayOfWeek] + ", " + now.Day + " " + months[now.Month] + " " + now.Year;
        }
    }
}
