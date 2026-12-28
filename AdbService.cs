using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace CleanYourTVDesktop
{
    public class CommandResult
    {
        public int ExitCode { get; set; }
        public string StdOut { get; set; }
        public string StdErr { get; set; }
        public bool TimedOut { get; set; }

        public string Combined
        {
            get
            {
                string s = (StdOut ?? "").Trim();
                string e = (StdErr ?? "").Trim();
                if (s.Length > 0 && e.Length > 0) return s + Environment.NewLine + e;
                return s.Length > 0 ? s : e;
            }
        }
    }

    public class AdbService
    {
        public string AdbPath { get; set; }
        public string ScrcpyPath { get; set; }
        public string ActiveTarget { get; set; }

        public AdbService()
        {
            AdbPath = DetectAdbPath();
            ScrcpyPath = DetectScrcpyPath();
            ActiveTarget = "";
        }

        public static string DetectAdbPath()
        {
            string[] direct = new string[]
            {
                @"C:\adb\adb.exe",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Android\Sdk\platform-tools\adb.exe"),
                @"C:\Program Files\Android\Sdk\platform-tools\adb.exe"
            };
            foreach (string path in direct)
            {
                if (File.Exists(path)) return path;
            }

            string wingetDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WinGet\Packages");
            if (Directory.Exists(wingetDir))
            {
                try
                {
                    var found = Directory.GetFiles(wingetDir, "adb.exe", SearchOption.AllDirectories).FirstOrDefault();
                    if (!string.IsNullOrEmpty(found)) return found;
                }
                catch { }
            }

            string fromPath = FindInPath("adb.exe");
            return fromPath ?? "adb.exe";
        }

        public static string DetectScrcpyPath()
        {
            string wingetDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WinGet\Packages");
            if (Directory.Exists(wingetDir))
            {
                try
                {
                    var found = Directory.GetFiles(wingetDir, "scrcpy.exe", SearchOption.AllDirectories).FirstOrDefault();
                    if (!string.IsNullOrEmpty(found)) return found;
                }
                catch { }
            }
            string fromPath = FindInPath("scrcpy.exe");
            return fromPath ?? "";
        }

        private static string FindInPath(string exeName)
        {
            string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string dir in pathEnv.Split(';'))
            {
                try
                {
                    string candidate = Path.Combine(dir.Trim(), exeName);
                    if (File.Exists(candidate)) return candidate;
                }
                catch { }
            }
            return null;
        }

        public bool IsAdbAvailable()
        {
            if (string.IsNullOrWhiteSpace(AdbPath)) return false;
            return File.Exists(AdbPath) || FindInPath("adb.exe") != null;
        }

        public bool IsScrcpyAvailable()
        {
            return !string.IsNullOrWhiteSpace(ScrcpyPath) && File.Exists(ScrcpyPath);
        }

        public CommandResult RunAdb(string arguments, int timeoutMs)
        {
            var res = new CommandResult { ExitCode = -1, StdOut = "", StdErr = "" };
            if (!IsAdbAvailable())
            {
                res.StdErr = "adb.exe tidak ditemukan. Periksa path ADB di panel Koneksi.";
                return res;
            }

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = AdbPath,
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };

                using (var proc = new Process { StartInfo = psi })
                {
                    var outSb = new StringBuilder();
                    var errSb = new StringBuilder();

                    proc.OutputDataReceived += (s, e) => { if (e.Data != null) outSb.AppendLine(e.Data); };
                    proc.ErrorDataReceived += (s, e) => { if (e.Data != null) errSb.AppendLine(e.Data); };

                    proc.Start();
                    proc.BeginOutputReadLine();
                    proc.BeginErrorReadLine();

                    if (!proc.WaitForExit(timeoutMs))
                    {
                        res.TimedOut = true;
                        try { proc.Kill(); } catch { }
                        res.StdErr = "Perintah ADB timeout setelah " + (timeoutMs / 1000) + " detik.";
                        return res;
                    }

                    proc.WaitForExit();
                    res.ExitCode = proc.ExitCode;
                    res.StdOut = outSb.ToString();
                    res.StdErr = errSb.ToString();
                }
            }
            catch (Exception ex)
            {
                res.StdErr = ex.Message;
            }
            return res;
        }

        public string TargetPrefix()
        {
            if (string.IsNullOrWhiteSpace(ActiveTarget)) return "";
            return "-s \"" + ActiveTarget.Trim() + "\" ";
        }

        public CommandResult Connect(string ipPort)
        {
            string target = (ipPort ?? "").Trim();
            if (!target.Contains(":")) target += ":5555";
            var res = RunAdb("connect " + target, 12000);
            if (res.ExitCode == 0 && (res.Combined.IndexOf("connected", StringComparison.OrdinalIgnoreCase) >= 0) &&
                res.Combined.IndexOf("cannot connect", StringComparison.OrdinalIgnoreCase) < 0 &&
                res.Combined.IndexOf("failed", StringComparison.OrdinalIgnoreCase) < 0)
            {
                ActiveTarget = target;
            }
            return res;
        }

        public CommandResult Disconnect(string ipPort)
        {
            string args = string.IsNullOrWhiteSpace(ipPort) ? "disconnect" : "disconnect " + ipPort.Trim();
            var res = RunAdb(args, 8000);
            ActiveTarget = "";
            return res;
        }

        public List<string> ListConnectedDevices()
        {
            var devices = new List<string>();
            var res = RunAdb("devices", 8000);
            if (res.ExitCode != 0) return devices;
            foreach (string line in res.StdOut.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith("List of devices")) continue;
                var parts = trimmed.Split(new[] { '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 && parts[1] == "device")
                {
                    devices.Add(parts[0]);
                }
            }
            return devices;
        }

        public TvDeviceInfo GetDeviceInfo()
        {
            var info = new TvDeviceInfo();
            var devices = ListConnectedDevices();
            if (devices.Count == 0)
            {
                info.IsConnected = false;
                return info;
            }
            if (string.IsNullOrEmpty(ActiveTarget) || !devices.Contains(ActiveTarget))
            {
                ActiveTarget = devices[0];
            }

            info.IsConnected = true;
            info.Endpoint = ActiveTarget;
            info.Serial = ActiveTarget;
            info.Manufacturer = ShellProp("ro.product.manufacturer");
            info.Model = ShellProp("ro.product.model");
            info.AndroidVersion = ShellProp("ro.build.version.release");
            info.SdkLevel = ShellProp("ro.build.version.sdk");
            info.AdbSecure = ShellProp("ro.adb.secure");

            var enabled = ListPackages("-e --user 0");
            var disabled = ListPackages("-d --user 0");
            info.EnabledCount = enabled.Count;
            info.DisabledCount = disabled.Count;
            return info;
        }

        private string ShellProp(string prop)
        {
            var res = RunAdb(TargetPrefix() + "shell getprop " + prop, 6000);
            if (res.ExitCode == 0 && !string.IsNullOrWhiteSpace(res.StdOut))
                return res.StdOut.Trim();
            return "-";
        }

        public List<string> ListPackages(string flags)
        {
            var list = new List<string>();
            var res = RunAdb(TargetPrefix() + "shell pm list packages " + flags, 15000);
            if (res.ExitCode != 0) return list;
            foreach (string line in res.StdOut.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string t = line.Trim();
                if (t.StartsWith("package:"))
                {
                    string pkg = t.Substring("package:".Length).Trim();
                    if (!string.IsNullOrEmpty(pkg)) list.Add(pkg);
                }
            }
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        public CommandResult Shell(string command, int timeoutMs)
        {
            return RunAdb(TargetPrefix() + "shell " + command, timeoutMs);
        }

        public CommandResult SendKeyEvent(int keyCode)
        {
            return Shell("input keyevent " + keyCode, 5000);
        }

        public byte[] CaptureScreenshotBytes(out string error)
        {
            error = null;
            if (!IsAdbAvailable())
            {
                error = "adb.exe tidak ditemukan.";
                return null;
            }

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = AdbPath,
                    Arguments = TargetPrefix() + "exec-out screencap -p",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using (var proc = new Process { StartInfo = psi })
                {
                    proc.Start();
                    using (var ms = new MemoryStream())
                    {
                        proc.StandardOutput.BaseStream.CopyTo(ms);
                        if (!proc.WaitForExit(15000))
                        {
                            try { proc.Kill(); } catch { }
                            error = "Timeout mengambil screenshot dari TV.";
                            return null;
                        }
                        byte[] bytes = ms.ToArray();
                        if (bytes.Length < 100)
                        {
                            error = "Screenshot kosong. Pastikan perangkat terhubung & diotorisasi.";
                            return null;
                        }
                        return bytes;
                    }
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return null;
            }
        }

        public void LaunchScrcpy(out string error)
        {
            error = null;
            if (!IsScrcpyAvailable())
            {
                error = "scrcpy.exe tidak ditemukan di komputer ini.";
                return;
            }

            try
            {
                string args = "--stay-awake --window-title \"CleanYourTV Mirror\"";
                if (!string.IsNullOrWhiteSpace(ActiveTarget))
                {
                    args = "-s \"" + ActiveTarget.Trim() + "\" " + args;
                }
                var psi = new ProcessStartInfo
                {
                    FileName = ScrcpyPath,
                    Arguments = args,
                    UseShellExecute = false
                };
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }
        }

        public CommandResult PushThemeConfigJson(string configJson, out string localPath)
        {
            StorageService.EnsureDirectories();
            localPath = Path.Combine(StorageService.ExportsDir, "config.json");
            File.WriteAllText(localPath, configJson, new UTF8Encoding(false));

            // Push to CleanYourTV launcher external dir (/sdcard/Android/data/... or /data/local/tmp/cleanyourtv_config.json)
            var res = RunAdb(TargetPrefix() + "push \"" + localPath + "\" /sdcard/Download/cleanyourtv-config.json", 12000);
            if (res.ExitCode == 0)
            {
                // Also copy to standard launcher theme folder if launcher is installed (non-fatal if absent)
                RunAdb(TargetPrefix() + "shell mkdir -p /sdcard/Android/data/com.cleanyourtv.launcher/files/theme", 5000);
                RunAdb(TargetPrefix() + "shell cp /sdcard/Download/cleanyourtv-config.json /sdcard/Android/data/com.cleanyourtv.launcher/files/theme/config.json", 5000);
            }
            return res;
        }

        public static List<string> FetchGitHubExampleModels(out string error)
        {
            error = null;
            var list = new List<string>();
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                var req = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/gathin23/cleanyourtv/contents/examples");
                req.UserAgent = "CleanYourTVDesktop/1.0";
                req.Timeout = 12000;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string json = reader.ReadToEnd();
                    var js = new JavaScriptSerializer();
                    js.MaxJsonLength = int.MaxValue;
                    var items = js.Deserialize<List<Dictionary<string, object>>>(json);
                    if (items != null)
                    {
                        foreach (var item in items)
                        {
                            object typeObj, nameObj;
                            if (item.TryGetValue("type", out typeObj) && item.TryGetValue("name", out nameObj))
                            {
                                if (Convert.ToString(typeObj) == "dir")
                                    list.Add(Convert.ToString(nameObj));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }
            return list;
        }

        public static DebloatPreset FetchGitHubDebloatPreset(string modelFolder, out string error)
        {
            error = null;
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                string url = "https://raw.githubusercontent.com/gathin23/cleanyourtv/main/examples/" + modelFolder + "/debloat.txt";
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.UserAgent = "CleanYourTVDesktop/1.0";
                req.Timeout = 12000;
                string raw;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    raw = reader.ReadToEnd();
                }

                var preset = new DebloatPreset
                {
                    Id = modelFolder,
                    Brand = modelFolder.Split('-')[0].ToUpperInvariant(),
                    Title = modelFolder,
                    Description = "Diambil langsung dari repositori resmi gathin23/cleanyourtv.",
                    Source = "GitHub · examples/" + modelFolder + "/debloat.txt"
                };

                foreach (string line in raw.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string cleaned = Regex.Replace(line, @"#.*$", "").Trim();
                    if (string.IsNullOrEmpty(cleaned)) continue;
                    string pkg = cleaned.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)[0];
                    if (SafetyGuard.IsValidPackageName(pkg) && !preset.Packages.Contains(pkg))
                    {
                        preset.Packages.Add(pkg);
                    }
                }
                return preset;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return null;
            }
        }
    }
}
