using System;
using System.Collections.Generic;

namespace CleanYourTVDesktop
{
    public class AppTile
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Subtitle { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public string AccentHex { get; set; }
        public string AccentSecondaryHex { get; set; }
        public string BadgeText { get; set; }
        public string Glyph { get; set; }
        public string TargetType { get; set; } // "url", "exe", "internal", "folder"
        public string Target { get; set; }
        public string Arguments { get; set; }
        public bool IsDock { get; set; }
        public bool IsHidden { get; set; }
        public int SortOrder { get; set; }

        public AppTile()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = "";
            Subtitle = "";
            Category = "Aplikasi";
            Description = "";
            AccentHex = "#38BDF8";
            AccentSecondaryHex = "#0EA5E9";
            BadgeText = "APP";
            Glyph = "\uE71D";
            TargetType = "url";
            Target = "";
            Arguments = "";
        }

        public AppTile Clone()
        {
            return new AppTile
            {
                Id = this.Id,
                Name = this.Name,
                Subtitle = this.Subtitle,
                Category = this.Category,
                Description = this.Description,
                AccentHex = this.AccentHex,
                AccentSecondaryHex = this.AccentSecondaryHex,
                BadgeText = this.BadgeText,
                Glyph = this.Glyph,
                TargetType = this.TargetType,
                Target = this.Target,
                Arguments = this.Arguments,
                IsDock = this.IsDock,
                IsHidden = this.IsHidden,
                SortOrder = this.SortOrder
            };
        }
    }

    public class ThemePreset
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Tagline { get; set; }
        public string BackgroundHex { get; set; }
        public string GradientTopHex { get; set; }
        public string GradientBottomHex { get; set; }
        public string SurfaceHex { get; set; }
        public string CardBorderHex { get; set; }
        public string AccentHex { get; set; }
        public string DockBgHex { get; set; }
        public int Columns { get; set; }
        public int RowsBelowDock { get; set; }
        public bool DockGlass { get; set; }
        public double DockOpacity { get; set; }
        public double GlowOpacity { get; set; }
        public bool AmbientGlow { get; set; }
        public bool ShowGreeting { get; set; }
        public bool ReducedMotion { get; set; }

        public ThemePreset()
        {
            Id = "default";
            Name = "Pure Black";
            Tagline = "Hitam pekat ala Apple TV";
            BackgroundHex = "#000000";
            GradientTopHex = "#07090F";
            GradientBottomHex = "#000000";
            SurfaceHex = "#141820";
            CardBorderHex = "#2A3242";
            AccentHex = "#60A5FA";
            DockBgHex = "#1C212C";
            Columns = 4;
            RowsBelowDock = 0;
            DockGlass = true;
            DockOpacity = 0.62;
            GlowOpacity = 0.42;
            AmbientGlow = true;
            ShowGreeting = true;
            ReducedMotion = false;
        }
    }

    public class DebloatPreset
    {
        public string Id { get; set; }
        public string Brand { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Source { get; set; }
        public List<string> Packages { get; set; }

        public DebloatPreset()
        {
            Packages = new List<string>();
        }
    }

    public class TvPackageItem
    {
        public string PackageName { get; set; }
        public string Label { get; set; }
        public string Category { get; set; }
        public string StateText { get; set; } // "Aktif", "Nonaktif", "Preset"
        public bool IsEnabled { get; set; }
        public bool IsInstalled { get; set; }
        public bool IsCoreProtected { get; set; }
        public bool IsWarningPackage { get; set; }
        public string WarningReason { get; set; }
        public bool IsSelected { get; set; }

        public TvPackageItem()
        {
            PackageName = "";
            Label = "";
            Category = "Lainnya";
            StateText = "Aktif";
            WarningReason = "";
        }
    }

    public class TvDeviceInfo
    {
        public bool IsConnected { get; set; }
        public string Endpoint { get; set; }
        public string Manufacturer { get; set; }
        public string Model { get; set; }
        public string AndroidVersion { get; set; }
        public string SdkLevel { get; set; }
        public string AdbSecure { get; set; }
        public string Serial { get; set; }
        public int EnabledCount { get; set; }
        public int DisabledCount { get; set; }

        public TvDeviceInfo()
        {
            Endpoint = "";
            Manufacturer = "-";
            Model = "-";
            AndroidVersion = "-";
            SdkLevel = "-";
            AdbSecure = "-";
            Serial = "";
        }
    }

    public class BackupRecord
    {
        public string FileName { get; set; }
        public string FullPath { get; set; }
        public string CreatedAt { get; set; }
        public string TvEndpoint { get; set; }
        public string TvModel { get; set; }
        public string Note { get; set; }
        public List<string> PackagesToRestore { get; set; }
        public List<string> AllEnabledSnapshot { get; set; }
        public List<string> AllDisabledSnapshot { get; set; }

        public BackupRecord()
        {
            PackagesToRestore = new List<string>();
            AllEnabledSnapshot = new List<string>();
            AllDisabledSnapshot = new List<string>();
        }
    }

    public class AppConfig
    {
        public string ActiveThemeId { get; set; }
        public int Columns { get; set; }
        public bool ShowGreeting { get; set; }
        public bool ShowStats { get; set; }
        public bool ReducedMotion { get; set; }
        public bool SoundEffectsEnabled { get; set; }
        public bool StartFullscreen { get; set; }
        public int ScreensaverMinutes { get; set; }
        public string LastTvHost { get; set; }
        public string AdbPath { get; set; }
        public string ScrcpyPath { get; set; }
        public bool UseEdgeAppMode { get; set; }
        public List<AppTile> Apps { get; set; }

        public AppConfig()
        {
            ActiveThemeId = "aurora";
            Columns = 4;
            ShowGreeting = true;
            ShowStats = true;
            ReducedMotion = false;
            SoundEffectsEnabled = true;
            StartFullscreen = false;
            ScreensaverMinutes = 5;
            LastTvHost = "192.168.1.50:5555";
            AdbPath = "";
            ScrcpyPath = "";
            UseEdgeAppMode = true;
            Apps = new List<AppTile>();
        }
    }
}
