using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace CleanYourTVDesktop
{
    public static class SafetyGuard
    {
        // Ported directly from gathin23/cleanyourtv tools/disable.ps1
        private static readonly Regex CorePackageRegex = new Regex(
            @"^(android|android\.ext\.(services|shared)|com\.(google\.)?android\.sdksandbox|com\.android\.location\.fused|com\.android\.systemui|com\.android\.shell|com\.android\.phone|com\.android\.settings|com\.android\.tv\.settings|com\.(google\.)?android\.(permissioncontroller|packageinstaller|ext\.services|ext\.shared|modulemetadata)|com\.google\.android\.overlay\.modules.*|com\.android\.providers\..*|com\.cltv\.mal|com\.mediatek\.(tis|tv\.service|tv\.agent))$",
            RegexOptions.Compiled);

        private static readonly Regex CoreAllowedRegex = new Regex(
            @"^com\.android\.providers\.(calendar|contacts|userdictionary|blockednumber)$",
            RegexOptions.Compiled);

        private static readonly Regex PackageNameRegex = new Regex(
            @"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z0-9_]+)+$",
            RegexOptions.Compiled);

        public static bool IsValidPackageName(string pkg)
        {
            if (string.IsNullOrWhiteSpace(pkg)) return false;
            return PackageNameRegex.IsMatch(pkg.Trim());
        }

        public static bool IsCoreProtected(string pkg)
        {
            if (string.IsNullOrWhiteSpace(pkg)) return false;
            string p = pkg.Trim();
            return CorePackageRegex.IsMatch(p) && !CoreAllowedRegex.IsMatch(p);
        }

        public static string GetWarningReason(string pkg)
        {
            if (string.IsNullOrWhiteSpace(pkg)) return "";
            string p = pkg.Trim();
            if (IsCoreProtected(p))
            {
                return "Paket inti sistem Android TV. Menonaktifkan dapat menyebabkan bootloop (dikunci demi keamanan).";
            }
            if (p.Equals("com.google.android.tungsten.setupwraith", StringComparison.OrdinalIgnoreCase))
            {
                return "SetupWraith: kadang memiliki jaringan Wi-Fi tersimpan. Pastikan Wi-Fi milik system sebelum menonaktifkan.";
            }
            if (p.Equals("com.google.android.tvlauncher", StringComparison.OrdinalIgnoreCase) ||
                p.Equals("com.google.android.apps.tv.launcherx", StringComparison.OrdinalIgnoreCase))
            {
                return "Launcher bawaan! Hanya nonaktifkan SETELAH launcher pengganti terpasang agar tombol Home tetap berfungsi.";
            }
            if (p.Equals("com.google.android.katniss", StringComparison.OrdinalIgnoreCase))
            {
                return "Google Assistant / pencarian suara. Nonaktifkan hanya jika tidak memakai tombol Mic.";
            }
            if (p.Equals("com.google.android.apps.mediashell", StringComparison.OrdinalIgnoreCase))
            {
                return "Chromecast built-in. Nonaktifkan hanya jika tidak memakai fitur Cast.";
            }
            return "";
        }

        public static string ClassifyCategory(string pkg)
        {
            string p = (pkg ?? "").ToLowerInvariant();
            if (IsCoreProtected(pkg)) return "Inti Sistem";
            if (p.Contains("analytics") || p.Contains("statistic") || p.Contains("telemetry") ||
                p.Contains("feedback") || p.Contains("acr") || p.Contains("track") || p.Contains("adservice"))
                return "Telemetri & Iklan";
            if (p.Contains("launcher") || p.Contains("recommendation") || p.Contains("tvhome") ||
                p.Contains("partner") || p.Contains("oemtab") || p.Contains("setupwraith"))
                return "Home & Promosi";
            if (p.Contains("netflix") || p.Contains("youtube") || p.Contains("hotstar") ||
                p.Contains("amazonvideo") || p.Contains("vidio") || p.Contains("visionplus") ||
                p.Contains("qqlive") || p.Contains("appletv") || p.Contains("spotify") || p.Contains("music"))
                return "Streaming / Hiburan";
            if (p.Contains("demo") || p.Contains("emanual") || p.Contains("manager") ||
                p.Contains("housekeeper") || p.Contains("cleaner") || p.Contains("factory") || p.Contains("games"))
                return "Bloatware / Bawaan";
            if (p.Contains("update") || p.Contains("ota"))
                return "Pembaruan Sistem";
            if (p.Contains("mediashell") || p.Contains("miracast") || p.Contains("smartshare") || p.Contains("milink") || p.Contains("alexa"))
                return "Cast & Asisten";
            return "Lainnya";
        }
    }

    public static class StorageService
    {
        public static readonly string AppDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "CleanYourTVDesktop");

        public static readonly string ConfigPath = Path.Combine(AppDataDir, "config.json");
        public static readonly string BackupsDir = Path.Combine(AppDataDir, "backups");
        public static readonly string ExportsDir = Path.Combine(AppDataDir, "exports");

        private static JavaScriptSerializer CreateSerializer()
        {
            var js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            return js;
        }

        public static void EnsureDirectories()
        {
            Directory.CreateDirectory(AppDataDir);
            Directory.CreateDirectory(BackupsDir);
            Directory.CreateDirectory(ExportsDir);
        }

        public static AppConfig LoadConfig()
        {
            EnsureDirectories();
            if (File.Exists(ConfigPath))
            {
                try
                {
                    string json = File.ReadAllText(ConfigPath, Encoding.UTF8);
                    var cfg = CreateSerializer().Deserialize<AppConfig>(json);
                    if (cfg != null && cfg.Apps != null && cfg.Apps.Count > 0)
                    {
                        if (string.IsNullOrEmpty(cfg.ActiveThemeId)) cfg.ActiveThemeId = "aurora";
                        if (cfg.Columns < 3 || cfg.Columns > 6) cfg.Columns = 4;

                        // Auto-add built-in TV Digital tile for existing users who upgrade
                        if (!cfg.Apps.Any(a => a.TargetType == "internal" && a.Target == "digital-tv"))
                        {
                            int insertIdx = Math.Min(4, cfg.Apps.Count);
                            cfg.Apps.Insert(insertIdx, CreateDigitalTvTile());
                            for (int i = 0; i < cfg.Apps.Count; i++) cfg.Apps[i].SortOrder = i;
                            SaveConfig(cfg);
                        }
                        return cfg;
                    }
                }
                catch { }
            }

            var defaults = CreateDefaultConfig();
            SaveConfig(defaults);
            return defaults;
        }

        public static void SaveConfig(AppConfig config)
        {
            EnsureDirectories();
            try
            {
                string json = PrettyJson(CreateSerializer().Serialize(config));
                File.WriteAllText(ConfigPath, json, new UTF8Encoding(false));
            }
            catch { }
        }

        public static string SaveBackup(BackupRecord record)
        {
            EnsureDirectories();
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string safeModel = Regex.Replace(record.TvModel ?? "tv", @"[^A-Za-z0-9_-]", "_");
            string baseName = "backup-" + safeModel + "-" + stamp;
            string jsonPath = Path.Combine(BackupsDir, baseName + ".json");
            string txtPath = Path.Combine(BackupsDir, baseName + "-restore.txt");

            record.FileName = Path.GetFileName(jsonPath);
            record.FullPath = jsonPath;
            if (string.IsNullOrEmpty(record.CreatedAt))
            {
                record.CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            }

            string json = PrettyJson(CreateSerializer().Serialize(record));
            File.WriteAllText(jsonPath, json, new UTF8Encoding(false));

            var sb = new StringBuilder();
            sb.AppendLine("# CleanYourTV Desktop - Daftar Restore");
            sb.AppendLine("# Waktu: " + record.CreatedAt);
            sb.AppendLine("# Perangkat: " + (record.TvModel ?? "-") + " (" + (record.TvEndpoint ?? "-") + ")");
            sb.AppendLine("# Untuk memulihkan manual via adb: adb shell pm enable --user 0 <package>");
            sb.AppendLine();
            foreach (string pkg in record.PackagesToRestore.Distinct())
            {
                sb.AppendLine(pkg);
            }
            File.WriteAllText(txtPath, sb.ToString(), new UTF8Encoding(false));

            return jsonPath;
        }

        public static List<BackupRecord> ListBackups()
        {
            EnsureDirectories();
            var list = new List<BackupRecord>();
            var files = Directory.GetFiles(BackupsDir, "backup-*.json")
                                 .OrderByDescending(f => f)
                                 .ToArray();
            var js = CreateSerializer();
            foreach (string file in files)
            {
                try
                {
                    var rec = js.Deserialize<BackupRecord>(File.ReadAllText(file, Encoding.UTF8));
                    if (rec != null)
                    {
                        rec.FileName = Path.GetFileName(file);
                        rec.FullPath = file;
                        list.Add(rec);
                    }
                }
                catch { }
            }
            return list;
        }

        public static string BuildCleanYourTvThemeJson(ThemePreset theme, AppConfig config)
        {
            var dockPkgs = new List<string>
            {
                "com.netflix.ninja",
                "com.google.android.youtube.tv",
                "com.amazon.amazonvideo.livingroom",
                "in.startv.hotstar.dplus.tv"
            };
            var dict = new Dictionary<string, object>();
            dict["dock_apps"] = dockPkgs;
            dict["columns"] = config.Columns;
            dict["rows_below_dock"] = theme.RowsBelowDock;
            dict["background_color"] = theme.BackgroundHex;
            dict["wallpaper"] = (theme.Id == "aurora" || theme.Id == "midnight-glass" || theme.Id == "twilight");
            dict["dock_glass"] = theme.DockGlass;
            dict["dock_opacity"] = (int)Math.Round(theme.DockOpacity * 100);
            dict["ambient_glow"] = theme.AmbientGlow;
            dict["show_greeting"] = config.ShowGreeting;
            dict["show_stats"] = config.ShowStats;
            dict["reduced_motion"] = config.ReducedMotion;
            dict["home_idle_clock_minutes"] = config.ScreensaverMinutes;
            return PrettyJson(CreateSerializer().Serialize(dict));
        }

        public static List<ThemePreset> GetThemePresets()
        {
            return new List<ThemePreset>
            {
                new ThemePreset
                {
                    Id = "default",
                    Name = "Pure Black",
                    Tagline = "Hitam pekat klasik ala Apple TV",
                    BackgroundHex = "#000000",
                    GradientTopHex = "#07090F",
                    GradientBottomHex = "#000000",
                    SurfaceHex = "#12151C",
                    CardBorderHex = "#28303E",
                    AccentHex = "#E2E8F0",
                    DockBgHex = "#1A1E27",
                    Columns = 4,
                    RowsBelowDock = 0,
                    DockGlass = true,
                    DockOpacity = 0.62,
                    GlowOpacity = 0.36,
                    AmbientGlow = true,
                    ShowGreeting = true
                },
                new ThemePreset
                {
                    Id = "aurora",
                    Name = "Aurora",
                    Tagline = "Biru malam dalam dengan pendaran cyan-violet",
                    BackgroundHex = "#070A14",
                    GradientTopHex = "#0B1633",
                    GradientBottomHex = "#060810",
                    SurfaceHex = "#10182B",
                    CardBorderHex = "#283B63",
                    AccentHex = "#38BDF8",
                    DockBgHex = "#16213B",
                    Columns = 4,
                    RowsBelowDock = 0,
                    DockGlass = true,
                    DockOpacity = 0.60,
                    GlowOpacity = 0.50,
                    AmbientGlow = true,
                    ShowGreeting = true
                },
                new ThemePreset
                {
                    Id = "midnight-glass",
                    Name = "Midnight Glass",
                    Tagline = "Kaca ungu-gelap sinematik 6 kolom",
                    BackgroundHex = "#0B0818",
                    GradientTopHex = "#1D1138",
                    GradientBottomHex = "#080612",
                    SurfaceHex = "#19122D",
                    CardBorderHex = "#3B2B61",
                    AccentHex = "#C084FC",
                    DockBgHex = "#24193E",
                    Columns = 6,
                    RowsBelowDock = 1,
                    DockGlass = true,
                    DockOpacity = 0.68,
                    GlowOpacity = 0.52,
                    AmbientGlow = true,
                    ShowGreeting = true
                },
                new ThemePreset
                {
                    Id = "onyx",
                    Name = "Onyx",
                    Tagline = "Abu arang minimalis, tenang di mata",
                    BackgroundHex = "#101216",
                    GradientTopHex = "#1B2029",
                    GradientBottomHex = "#0D0F13",
                    SurfaceHex = "#1A1E26",
                    CardBorderHex = "#323A49",
                    AccentHex = "#94A3B8",
                    DockBgHex = "#232833",
                    Columns = 4,
                    RowsBelowDock = 0,
                    DockGlass = true,
                    DockOpacity = 0.66,
                    GlowOpacity = 0.30,
                    AmbientGlow = true,
                    ShowGreeting = true
                },
                new ThemePreset
                {
                    Id = "twilight",
                    Name = "Twilight",
                    Tagline = "Senja hangat dengan aksen amber dan rose",
                    BackgroundHex = "#140D1A",
                    GradientTopHex = "#2E152B",
                    GradientBottomHex = "#0D0912",
                    SurfaceHex = "#221426",
                    CardBorderHex = "#4B2A47",
                    AccentHex = "#FB7185",
                    DockBgHex = "#2D192D",
                    Columns = 4,
                    RowsBelowDock = 0,
                    DockGlass = true,
                    DockOpacity = 0.64,
                    GlowOpacity = 0.48,
                    AmbientGlow = true,
                    ShowGreeting = true
                },
                new ThemePreset
                {
                    Id = "six-columns",
                    Name = "Six Columns",
                    Tagline = "Tata letak padat 6 aplikasi di dock",
                    BackgroundHex = "#05070B",
                    GradientTopHex = "#0C121E",
                    GradientBottomHex = "#040508",
                    SurfaceHex = "#121722",
                    CardBorderHex = "#263146",
                    AccentHex = "#34D399",
                    DockBgHex = "#19202E",
                    Columns = 6,
                    RowsBelowDock = 1,
                    DockGlass = true,
                    DockOpacity = 0.62,
                    GlowOpacity = 0.40,
                    AmbientGlow = true,
                    ShowGreeting = true
                }
            };
        }

        public static List<DebloatPreset> GetBuiltInDebloatPresets()
        {
            return new List<DebloatPreset>
            {
                new DebloatPreset
                {
                    Id = "generic-safe",
                    Brand = "Umum",
                    Title = "Android TV Telemetri & Demo (Aman)",
                    Description = "Daftar dasar aman untuk mematikan analitik Google, demo toko, dan rekomendasi baris iklan di hampir semua Android TV.",
                    Source = "Built-in (berbasis CleanYourTV)",
                    Packages = new List<string>
                    {
                        "com.google.android.feedback",
                        "com.google.android.tvrecommendations",
                        "com.google.android.leanbacklauncher.recommendations",
                        "com.google.android.play.games",
                        "com.google.android.apps.tachyon",
                        "fusion.android.tv.demo",
                        "com.mediatek.tv.retaildemo",
                        "tv.anoki.acr.anokiacroptin"
                    }
                },
                new DebloatPreset
                {
                    Id = "xiaomi-mi-tv-4a",
                    Brand = "Xiaomi",
                    Title = "Xiaomi Mi TV 4A / PatchWall (MiTV-MOOQ1)",
                    Description = "Referensi resmi CleanYourTV untuk mematikan telemetri Mi/Xiaomi, PatchWall, Mi Channel, cleaner bawaan, dan demo.",
                    Source = "gathin23/cleanyourtv · examples/xiaomi-mi-tv-4a",
                    Packages = new List<string>
                    {
                        "com.miui.tv.analytics",
                        "com.xiaomi.statistic",
                        "com.mitv.tvhome.atv",
                        "com.mitv.tvhome.michannel",
                        "com.mitv.tvhome.mitvplus",
                        "com.xm.webcontent",
                        "com.xiaomi.floatingframe",
                        "com.xiaomi.mitv.tvmanager",
                        "com.xiaomi.mitv.smartshare",
                        "com.mitv.milinkservice",
                        "com.xiaomi.mitv.updateservice",
                        "com.xiaomi.amazon.alexa",
                        "android.autoinstalls.config.xiaomi.amelie",
                        "com.xiaomi.mimusic2",
                        "com.google.android.play.games",
                        "com.google.android.feedback",
                        "com.google.android.apps.tachyon",
                        "fusion.android.tv.demo",
                        "com.google.android.tvrecommendations",
                        "com.google.android.leanbacklauncher.recommendations",
                        "com.duokan.factorytest"
                    }
                },
                new DebloatPreset
                {
                    Id = "aqua-matrixtv-ee-50",
                    Brand = "AQUA / Haier",
                    Title = "AQUA MatrixTV EE 50\" 4K (Google TV 14)",
                    Description = "Referensi resmi CleanYourTV untuk TV AQUA/Haier Google TV (IoT, tab promo Haier, cleaner, ACR, dan bloat bawaan).",
                    Source = "gathin23/cleanyourtv · examples/aqua-matrixtv-ee-50",
                    Packages = new List<string>
                    {
                        "com.haierubic.usmartdevice",
                        "it.hon.service",
                        "com.haier.apps",
                        "com.haier.tvhousekeeper",
                        "com.haier.emanual9603",
                        "com.haier.oemtabprovider",
                        "com.haier.launcher.haiermatrix",
                        "com.google.android.feedback",
                        "tv.anoki.acr.anokiacroptin",
                        "com.mediatek.tv.launcher.partner",
                        "com.mediatek.tv.retaildemo",
                        "com.google.android.play.games",
                        "com.haier.overseastv.bluetoothspeaker",
                        "com.google.android.marvin.talkback"
                    }
                },
                new DebloatPreset
                {
                    Id = "google-tv-handover",
                    Brand = "Google TV",
                    Title = "Persiapan Handover Launcher (Hati-hati)",
                    Description = "Khusus bila launcher CleanYourTV SUDAH terpasang & dijadikan Home. Berisi setupwraith dan launcher bawaan.",
                    Source = "Built-in (berbasis CleanYourTV)",
                    Packages = new List<string>
                    {
                        "com.google.android.tungsten.setupwraith",
                        "com.google.android.tvlauncher",
                        "com.google.android.apps.tv.launcherx"
                    }
                }
            };
        }

        public static AppTile CreateDigitalTvTile()
        {
            return new AppTile
            {
                Name = "TV Digital",
                Subtitle = "Siaran Langsung Indonesia",
                Category = "TV Live",
                Description = "Tonton saluran TV Digital Indonesia gratis (Trans TV, Trans7, CNN, CNBC, Metro TV, tvOne, BTV, TVRI, dll.) langsung di dalam aplikasi.",
                AccentHex = "#0EA5E9",
                AccentSecondaryHex = "#1E3A8A",
                BadgeText = "TV",
                Glyph = "\uE7F4",
                TargetType = "internal",
                Target = "digital-tv",
                IsDock = false,
                SortOrder = 4
            };
        }

        public static AppConfig CreateDefaultConfig()
        {
            var cfg = new AppConfig();
            cfg.Apps = new List<AppTile>
            {
                new AppTile { Name = "Netflix", Subtitle = "Film & Serial", Category = "Streaming", Description = "Tonton film, serial original, dan dokumenter layar penuh.", AccentHex = "#E50914", AccentSecondaryHex = "#7F1D1D", BadgeText = "N", Glyph = "\uE714", TargetType = "url", Target = "https://www.netflix.com/browse", IsDock = true, SortOrder = 0 },
                new AppTile { Name = "YouTube TV", Subtitle = "Video & Live", Category = "Streaming", Description = "Mode layar lebar YouTube TV untuk navigasi nyaman dari sofa.", AccentHex = "#FF2D55", AccentSecondaryHex = "#991B1B", BadgeText = "YT", Glyph = "\uE768", TargetType = "url", Target = "https://www.youtube.com/tv", IsDock = true, SortOrder = 1 },
                new AppTile { Name = "Prime Video", Subtitle = "Cinema & Serial", Category = "Streaming", Description = "Akses koleksi Amazon Originals dan film box office.", AccentHex = "#00A8E1", AccentSecondaryHex = "#0369A1", BadgeText = "PV", Glyph = "\uE8B2", TargetType = "url", Target = "https://www.primevideo.com", IsDock = true, SortOrder = 2 },
                new AppTile { Name = "Disney+ Hotstar", Subtitle = "Disney · Marvel · ID", Category = "Streaming", Description = "Koleksi Disney, Pixar, Marvel, Star Wars, dan tayangan lokal.", AccentHex = "#1E6BFF", AccentSecondaryHex = "#1E3A8A", BadgeText = "D+", Glyph = "\uE734", TargetType = "url", Target = "https://www.hotstar.com/id", IsDock = true, SortOrder = 3 },

                CreateDigitalTvTile(),
                new AppTile { Name = "Vidio", Subtitle = "TV Lokal & Bola", Category = "TV & Olahraga", Description = "Live streaming TV nasional, sinetron, dan pertandingan olahraga.", AccentHex = "#ED1C24", AccentSecondaryHex = "#881337", BadgeText = "VD", Glyph = "\uE7F4", TargetType = "url", Target = "https://www.vidio.com", IsDock = false, SortOrder = 5 },
                new AppTile { Name = "Spotify", Subtitle = "Musik & Podcast", Category = "Musik", Description = "Putar musik, album, playlist, dan podcast dengan audio terbaik.", AccentHex = "#1DB954", AccentSecondaryHex = "#14532D", BadgeText = "SP", Glyph = "\uE8D6", TargetType = "url", Target = "https://open.spotify.com", IsDock = false, SortOrder = 5 },
                new AppTile { Name = "Bstation", Subtitle = "Anime & Kreator", Category = "Hiburan", Description = "Streaming anime terbaru dan video komunitas Bilibili.", AccentHex = "#00B5E5", AccentSecondaryHex = "#0E7490", BadgeText = "BS", Glyph = "\uE714", TargetType = "url", Target = "https://www.bilibili.tv/id", IsDock = false, SortOrder = 6 },
                new AppTile { Name = "Apple TV+", Subtitle = "Originals 4K", Category = "Streaming", Description = "Tayangan eksklusif Apple Originals dengan tampilan sinematik.", AccentHex = "#A1A1AA", AccentSecondaryHex = "#27272A", BadgeText = "TV", Glyph = "\uE7F4", TargetType = "url", Target = "https://tv.apple.com", IsDock = false, SortOrder = 7 },
                new AppTile { Name = "iQIYI", Subtitle = "Drama Asia", Category = "Streaming", Description = "Koleksi drama Korea, China, variety show, dan anime.", AccentHex = "#00CC36", AccentSecondaryHex = "#166534", BadgeText = "IQ", Glyph = "\uE8B2", TargetType = "url", Target = "https://www.iq.com/?lang=id_id", IsDock = false, SortOrder = 8 },
                new AppTile { Name = "Twitch", Subtitle = "Gaming & Live", Category = "Live", Description = "Siaran langsung gaming, esports, dan musik dari kreator dunia.", AccentHex = "#9146FF", AccentSecondaryHex = "#4C1D95", BadgeText = "TW", Glyph = "\uE7FC", TargetType = "url", Target = "https://www.twitch.tv", IsDock = false, SortOrder = 9 },
                new AppTile { Name = "Plex", Subtitle = "Media Pribadi", Category = "Media", Description = "Koleksi film, serial, dan perpustakaan media pribadi Anda.", AccentHex = "#E5A00D", AccentSecondaryHex = "#78350F", BadgeText = "PX", Glyph = "\uE8B7", TargetType = "url", Target = "https://app.plex.tv", IsDock = false, SortOrder = 10 },
                new AppTile { Name = "CleanYourTV ADB", Subtitle = "Kelola Android TV", Category = "Utilitas TV", Description = "Hubungkan Android TV via Wi-Fi, debloat iklan, backup, mirror scrcpy & push tema.", AccentHex = "#10B981", AccentSecondaryHex = "#064E3B", BadgeText = "ADB", Glyph = "\uE950", TargetType = "internal", Target = "adb-manager", IsDock = false, SortOrder = 11 },
                new AppTile { Name = "File Explorer", Subtitle = "Video & Folder PC", Category = "Sistem", Description = "Buka penyimpanan lokal untuk memutar video, foto, atau musik.", AccentHex = "#F59E0B", AccentSecondaryHex = "#78350F", BadgeText = "FX", Glyph = "\uE8B7", TargetType = "exe", Target = "explorer.exe", IsDock = false, SortOrder = 12 },
                new AppTile { Name = "Pengaturan PC", Subtitle = "Display & Audio", Category = "Sistem", Description = "Atur resolusi layar, HDR, audio output, atau jaringan Wi-Fi.", AccentHex = "#64748B", AccentSecondaryHex = "#1E293B", BadgeText = "ST", Glyph = "\uE713", TargetType = "url", Target = "ms-settings:display", IsDock = false, SortOrder = 13 }
            };
            return cfg;
        }

        public static string PrettyJson(string rawJson)
        {
            if (string.IsNullOrEmpty(rawJson)) return "{}";
            var sb = new StringBuilder();
            bool inQuotes = false;
            bool escaped = false;
            int indent = 0;

            for (int i = 0; i < rawJson.Length; i++)
            {
                char ch = rawJson[i];
                if (escaped)
                {
                    sb.Append(ch);
                    escaped = false;
                    continue;
                }
                if (ch == '\\')
                {
                    sb.Append(ch);
                    escaped = true;
                    continue;
                }
                if (ch == '"')
                {
                    sb.Append(ch);
                    inQuotes = !inQuotes;
                    continue;
                }
                if (inQuotes)
                {
                    sb.Append(ch);
                    continue;
                }
                switch (ch)
                {
                    case '{':
                    case '[':
                        sb.Append(ch);
                        sb.AppendLine();
                        indent++;
                        sb.Append(new string(' ', indent * 2));
                        break;
                    case '}':
                    case ']':
                        sb.AppendLine();
                        indent = Math.Max(0, indent - 1);
                        sb.Append(new string(' ', indent * 2));
                        sb.Append(ch);
                        break;
                    case ',':
                        sb.Append(ch);
                        sb.AppendLine();
                        sb.Append(new string(' ', indent * 2));
                        break;
                    case ':':
                        sb.Append(": ");
                        break;
                    default:
                        if (!char.IsWhiteSpace(ch)) sb.Append(ch);
                        break;
                }
            }
            return sb.ToString();
        }
    }
}
