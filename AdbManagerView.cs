using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace CleanYourTVDesktop
{
    public class AdbManagerView : Grid
    {
        private readonly AppConfig _config;
        private readonly AdbService _adb;
        private readonly Action _backToLauncher;
        private readonly Action<bool, string> _onConnectionChanged;
        private readonly Action _onThemeApplied;
        private readonly Action<string> _showToast;

        private string _activeSection = "connect";
        private List<Border> _navButtons = new List<Border>();
        private Grid _contentHost;

        private TvDeviceInfo _deviceInfo = new TvDeviceInfo();
        private List<TvPackageItem> _packageItems = new List<TvPackageItem>();
        private List<string> _githubModels = new List<string>();
        private List<string> _logEntries = new List<string>();
        private string _currentPresetSource = "Preset: Android TV Telemetri & Demo (Aman)";

        // Shared controls
        private Ellipse _statusDot;
        private TextBlock _statusHeaderText;
        private TextBlock _connInfoModel;
        private TextBlock _connInfoOs;
        private TextBlock _connInfoSecure;
        private TextBlock _connInfoPkgs;
        private TextBox _hostInput;
        private TextBox _adbPathInput;
        private TextBox _scrcpyPathInput;
        private Image _screenshotImage;
        private TextBlock _screenshotPlaceholder;

        private TextBox _pkgSearchBox;
        private StackPanel _pkgListPanel;
        private TextBlock _pkgSummaryText;
        private string _pkgFilter = "all"; // all, enabled, disabled, safe

        private ListBox _ghModelsList;
        private TextBox _ghSearchBox;
        private TextBox _themeJsonPreview;
        private string _selectedThemeId;
        private TextBox _logBox;
        private StackPanel _backupListPanel;
        private bool _isBusy = false;
        private TextBlock _busyText;
        private Border _busyBar;

        public AdbManagerView(
            AppConfig config,
            AdbService adb,
            Action backToLauncher,
            Action<bool, string> onConnectionChanged,
            Action onThemeApplied,
            Action<string> showToast)
        {
            _config = config;
            _adb = adb;
            _backToLauncher = backToLauncher;
            _onConnectionChanged = onConnectionChanged;
            _onThemeApplied = onThemeApplied;
            _showToast = showToast;
            _selectedThemeId = _config.ActiveThemeId;

            if (!string.IsNullOrWhiteSpace(_config.AdbPath) && File.Exists(_config.AdbPath))
                _adb.AdbPath = _config.AdbPath;
            if (!string.IsNullOrWhiteSpace(_config.ScrcpyPath) && File.Exists(_config.ScrcpyPath))
                _adb.ScrcpyPath = _config.ScrcpyPath;

            LoadPresetIntoList(StorageService.GetBuiltInDebloatPresets()[0]);
            BuildShell();
            ShowSection("connect");
            AppendLog("CleanYourTV ADB Manager siap. ADB terdeteksi: " + (_adb.IsAdbAvailable() ? _adb.AdbPath : "TIDAK DITEMUKAN"));
            AppendLog("scrcpy terdeteksi: " + (_adb.IsScrcpyAvailable() ? _adb.ScrcpyPath : "Tidak ditemukan"));
        }

        private void BuildShell()
        {
            var bg = new LinearGradientBrush(
                SystemHelper.ParseHexColor("#090D16", Colors.Black),
                SystemHelper.ParseHexColor("#05070C", Colors.Black),
                new Point(0, 0), new Point(1, 1));
            Background = bg;

            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(252) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Sidebar
            var sidebar = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(220, 12, 16, 26)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(38, 255, 255, 255)),
                BorderThickness = new Thickness(0, 0, 1, 0),
                Padding = new Thickness(20, 24, 20, 20)
            };

            var sideDock = new DockPanel();

            // Back button at top
            var backBtn = UiFactory.MakeGlassPillButton("\uE72B", "Kembali ke TV Launcher", (s, e) =>
            {
                if (_backToLauncher != null) _backToLauncher();
            }, 38, false);
            backBtn.Margin = new Thickness(0, 0, 0, 22);
            DockPanel.SetDock(backBtn, Dock.Top);
            sideDock.Children.Add(backBtn);

            // Title
            var brandStack = new StackPanel { Margin = new Thickness(4, 0, 0, 22) };
            var brandRow = new StackPanel { Orientation = Orientation.Horizontal };
            brandRow.Children.Add(UiFactory.MakeIcon("\uE950", 20, SystemHelper.ParseHexColor("#34D399", Colors.MediumSpringGreen)));
            var brandTitle = UiFactory.MakeText("CleanYourTV", 19, Colors.White, FontWeights.Bold);
            brandTitle.Margin = new Thickness(10, 0, 0, 0);
            brandRow.Children.Add(brandTitle);
            brandStack.Children.Add(brandRow);
            var brandSub = UiFactory.MakeText("ADB Manager · Windows", 11.5, Colors.White, FontWeights.Normal, 0.52);
            brandSub.Margin = new Thickness(30, 2, 0, 0);
            brandStack.Children.Add(brandSub);
            DockPanel.SetDock(brandStack, Dock.Top);
            sideDock.Children.Add(brandStack);

            // Status card at bottom
            var statusCard = new Border
            {
                CornerRadius = new CornerRadius(14),
                Background = new SolidColorBrush(Color.FromArgb(34, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12)
            };
            var statusRow = new StackPanel { Orientation = Orientation.Horizontal };
            _statusDot = new Ellipse
            {
                Width = 9,
                Height = 9,
                Fill = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 9, 0)
            };
            _statusHeaderText = UiFactory.MakeText("Belum terhubung", 12, Colors.White, FontWeights.Medium, 0.85);
            statusRow.Children.Add(_statusDot);
            statusRow.Children.Add(_statusHeaderText);
            statusCard.Child = statusRow;
            DockPanel.SetDock(statusCard, Dock.Bottom);
            sideDock.Children.Add(statusCard);

            // Nav items
            var navPanel = new StackPanel();
            navPanel.Children.Add(MakeNavItem("connect", "\uE839", "Koneksi & Remote"));
            navPanel.Children.Add(MakeNavItem("debloat", "\uE74D", "Debloat & Paket TV"));
            navPanel.Children.Add(MakeNavItem("themes", "\uE790", "Tema TV & Config"));
            navPanel.Children.Add(MakeNavItem("backups", "\uE81C", "Backup & Log"));
            sideDock.Children.Add(navPanel);

            sidebar.Child = sideDock;
            Grid.SetColumn(sidebar, 0);
            Children.Add(sidebar);

            // Main content area
            var mainArea = new Grid();
            mainArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainArea.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            _busyBar = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(220, 14, 165, 233)),
                Padding = new Thickness(18, 7, 18, 7),
                Visibility = Visibility.Collapsed
            };
            _busyText = UiFactory.MakeText("Memproses...", 12.5, Colors.White, FontWeights.SemiBold);
            _busyBar.Child = _busyText;
            Grid.SetRow(_busyBar, 0);
            mainArea.Children.Add(_busyBar);

            _contentHost = new Grid { Margin = new Thickness(32, 26, 32, 26) };
            Grid.SetRow(_contentHost, 1);
            mainArea.Children.Add(_contentHost);

            Grid.SetColumn(mainArea, 1);
            Children.Add(mainArea);
        }

        private Border MakeNavItem(string id, string glyph, string label)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 11, 12, 11) };
            var ic = UiFactory.MakeIcon(glyph, 15, Colors.White, 0.88);
            ic.Margin = new Thickness(0, 0, 12, 0);
            var tb = UiFactory.MakeText(label, 13.5, Colors.White, FontWeights.Medium, 0.9);
            tb.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(ic);
            row.Children.Add(tb);

            var border = new Border
            {
                Tag = id,
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(0, 0, 0, 6),
                Cursor = Cursors.Hand,
                Child = row,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(1),
                BorderBrush = Brushes.Transparent
            };
            border.MouseEnter += (s, e) =>
            {
                if (_activeSection != id)
                    border.Background = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255));
            };
            border.MouseLeave += (s, e) =>
            {
                if (_activeSection != id)
                    border.Background = Brushes.Transparent;
            };
            border.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                ShowSection(id);
            };
            _navButtons.Add(border);
            return border;
        }

        private void ShowSection(string id)
        {
            _activeSection = id;
            foreach (var btn in _navButtons)
            {
                bool active = Convert.ToString(btn.Tag) == id;
                btn.Background = new SolidColorBrush(active ? Color.FromArgb(52, 52, 211, 153) : Color.FromArgb(0, 0, 0, 0));
                btn.BorderBrush = new SolidColorBrush(active ? Color.FromArgb(130, 52, 211, 153) : Color.FromArgb(0, 0, 0, 0));
            }

            _contentHost.Children.Clear();
            switch (id)
            {
                case "connect":
                    _contentHost.Children.Add(BuildConnectSection());
                    break;
                case "debloat":
                    _contentHost.Children.Add(BuildDebloatSection());
                    break;
                case "themes":
                    _contentHost.Children.Add(BuildThemesSection());
                    break;
                case "backups":
                    _contentHost.Children.Add(BuildBackupsSection());
                    break;
            }
        }

        private void SetBusy(bool busy, string message = "Memproses...")
        {
            _isBusy = busy;
            Dispatcher.Invoke(() =>
            {
                _busyText.Text = message;
                _busyBar.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            });
        }

        private void AppendLog(string line)
        {
            string entry = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + line;
            _logEntries.Add(entry);
            if (_logEntries.Count > 300) _logEntries.RemoveAt(0);
            Dispatcher.Invoke(() =>
            {
                if (_logBox != null)
                {
                    _logBox.Text = string.Join(Environment.NewLine, _logEntries.ToArray());
                    _logBox.ScrollToEnd();
                }
            });
        }

        private void UpdateDeviceUi()
        {
            Dispatcher.Invoke(() =>
            {
                if (_deviceInfo.IsConnected)
                {
                    string shortName = _deviceInfo.Model != "-" ? _deviceInfo.Model : _deviceInfo.Endpoint;
                    _statusDot.Fill = new SolidColorBrush(Color.FromRgb(52, 211, 153));
                    _statusHeaderText.Text = shortName;
                    if (_onConnectionChanged != null) _onConnectionChanged(true, shortName);
                }
                else
                {
                    _statusDot.Fill = new SolidColorBrush(Color.FromRgb(148, 163, 184));
                    _statusHeaderText.Text = "Belum terhubung";
                    if (_onConnectionChanged != null) _onConnectionChanged(false, "ADB TV");
                }

                if (_connInfoModel != null)
                    _connInfoModel.Text = _deviceInfo.IsConnected ? (_deviceInfo.Manufacturer + " " + _deviceInfo.Model) : "-";
                if (_connInfoOs != null)
                    _connInfoOs.Text = _deviceInfo.IsConnected ? ("Android " + _deviceInfo.AndroidVersion + " (API " + _deviceInfo.SdkLevel + ")") : "-";
                if (_connInfoSecure != null)
                {
                    if (!_deviceInfo.IsConnected) _connInfoSecure.Text = "-";
                    else if (_deviceInfo.AdbSecure == "0") _connInfoSecure.Text = "0 (Terbuka - Matikan setelah selesai!)";
                    else _connInfoSecure.Text = _deviceInfo.AdbSecure + " (Aman)";
                }
                if (_connInfoPkgs != null)
                    _connInfoPkgs.Text = _deviceInfo.IsConnected ? (_deviceInfo.EnabledCount + " aktif · " + _deviceInfo.DisabledCount + " nonaktif") : "-";
            });
        }

        // ==================== SECTION 1: KONEKSI & REMOTE ====================
        private UIElement BuildConnectSection()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var root = new StackPanel();

            root.Children.Add(UiFactory.MakeText("Koneksi Android TV & Remote Virtual", 26, Colors.White, FontWeights.Light));
            var sub = UiFactory.MakeText("Aktifkan USB / Network Debugging di Opsi Pengembang TV Anda, lalu sambungkan lewat Wi-Fi.", 13, Colors.White, FontWeights.Normal, 0.58);
            sub.Margin = new Thickness(0, 4, 0, 20);
            root.Children.Add(sub);

            // Connection bar card
            var connCard = MakeCard(18);
            var connStack = new StackPanel();
            connStack.Children.Add(UiFactory.MakeText("Alamat IP Android TV (Port default 5555)", 12.5, Colors.White, FontWeights.SemiBold, 0.85));

            var inputRow = new Grid { Margin = new Thickness(0, 10, 0, 12) };
            inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _hostInput = UiFactory.MakeDarkTextBox(_config.LastTvHost);
            Grid.SetColumn(_hostInput, 0);
            inputRow.Children.Add(_hostInput);

            var connectBtn = UiFactory.MakeActionButton("Hubungkan", "\uE839", Color.FromRgb(16, 185, 129), Color.FromRgb(5, 150, 105), Colors.White, ConnectTvAsync, 38);
            connectBtn.Margin = new Thickness(10, 0, 0, 0);
            Grid.SetColumn(connectBtn, 1);
            inputRow.Children.Add(connectBtn);

            var scanBtn = UiFactory.MakeActionButton("Refresh", "\uE72C", Color.FromArgb(65, 255, 255, 255), Color.FromArgb(100, 255, 255, 255), Colors.White, RefreshDeviceAsync, 38);
            scanBtn.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(scanBtn, 2);
            inputRow.Children.Add(scanBtn);

            var discBtn = UiFactory.MakeActionButton("Putus", "\uE711", Color.FromArgb(55, 239, 68, 68), Color.FromArgb(120, 239, 68, 68), Colors.White, DisconnectTvAsync, 38);
            discBtn.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(discBtn, 3);
            inputRow.Children.Add(discBtn);

            connStack.Children.Add(inputRow);

            // Tool paths row
            var pathsGrid = new Grid();
            pathsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pathsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            pathsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var adbSp = new StackPanel();
            adbSp.Children.Add(UiFactory.MakeText("Lokasi adb.exe", 11.5, Colors.White, FontWeights.Medium, 0.6));
            _adbPathInput = UiFactory.MakeDarkTextBox(_adb.AdbPath);
            _adbPathInput.Margin = new Thickness(0, 4, 0, 0);
            _adbPathInput.LostFocus += (s, e) => { _adb.AdbPath = _adbPathInput.Text.Trim(); _config.AdbPath = _adb.AdbPath; StorageService.SaveConfig(_config); };
            adbSp.Children.Add(_adbPathInput);
            Grid.SetColumn(adbSp, 0);
            pathsGrid.Children.Add(adbSp);

            var scrSp = new StackPanel();
            scrSp.Children.Add(UiFactory.MakeText("Lokasi scrcpy.exe (Opsional untuk Mirror)", 11.5, Colors.White, FontWeights.Medium, 0.6));
            _scrcpyPathInput = UiFactory.MakeDarkTextBox(_adb.ScrcpyPath);
            _scrcpyPathInput.Margin = new Thickness(0, 4, 0, 0);
            _scrcpyPathInput.LostFocus += (s, e) => { _adb.ScrcpyPath = _scrcpyPathInput.Text.Trim(); _config.ScrcpyPath = _adb.ScrcpyPath; StorageService.SaveConfig(_config); };
            scrSp.Children.Add(_scrcpyPathInput);
            Grid.SetColumn(scrSp, 2);
            pathsGrid.Children.Add(scrSp);

            connStack.Children.Add(pathsGrid);
            connCard.Child = connStack;
            root.Children.Add(connCard);

            // Info cards row
            var infoGrid = new Grid { Margin = new Thickness(0, 14, 0, 14) };
            for (int i = 0; i < 4; i++) infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            infoGrid.Children.Add(MakeStatCard(0, "Perangkat TV", out _connInfoModel));
            infoGrid.Children.Add(MakeStatCard(1, "Sistem Operasi", out _connInfoOs));
            infoGrid.Children.Add(MakeStatCard(2, "Keamanan ADB", out _connInfoSecure));
            infoGrid.Children.Add(MakeStatCard(3, "Status Paket", out _connInfoPkgs));
            root.Children.Add(infoGrid);

            // Screenshot + Virtual Remote split
            var split = new Grid();
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.45, GridUnitType.Star) });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left: Screenshot & scrcpy
            var screenCard = MakeCard(18);
            var screenStack = new StackPanel();
            var screenHdr = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            screenHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            screenHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            screenHdr.Children.Add(UiFactory.MakeText("Pratinjau Layar TV", 15, Colors.White, FontWeights.SemiBold));

            var hdrBtns = new StackPanel { Orientation = Orientation.Horizontal };
            var capBtn = UiFactory.MakeActionButton("Ambil Screenshot", "\uE722", Color.FromArgb(65, 56, 189, 248), Color.FromArgb(120, 56, 189, 248), Colors.White, CaptureScreenshotAsync, 32);
            capBtn.Margin = new Thickness(0, 0, 8, 0);
            var mirBtn = UiFactory.MakeActionButton("Mirror scrcpy", "\uE7F4", Color.FromRgb(14, 165, 233), Color.FromRgb(2, 132, 199), Colors.White, () =>
            {
                string err;
                _adb.LaunchScrcpy(out err);
                if (!string.IsNullOrEmpty(err)) { AppendLog("scrcpy gagal: " + err); if (_showToast != null) _showToast(err); }
                else { AppendLog("Membuka mirror scrcpy..."); }
            }, 32);
            hdrBtns.Children.Add(capBtn);
            hdrBtns.Children.Add(mirBtn);
            Grid.SetColumn(hdrBtns, 1);
            screenHdr.Children.Add(hdrBtns);
            screenStack.Children.Add(screenHdr);

            var previewBox = new Border
            {
                Height = 250,
                CornerRadius = new CornerRadius(12),
                Background = new SolidColorBrush(Color.FromArgb(190, 5, 8, 14)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
                BorderThickness = new Thickness(1)
            };
            var prevGrid = new Grid();
            _screenshotPlaceholder = UiFactory.MakeText("Hubungkan Android TV lalu klik 'Ambil Screenshot'\natau tekan 'Mirror scrcpy' untuk kontrol langsung.", 12.5, Colors.White, FontWeights.Normal, 0.45);
            _screenshotPlaceholder.TextAlignment = TextAlignment.Center;
            _screenshotPlaceholder.HorizontalAlignment = HorizontalAlignment.Center;
            _screenshotPlaceholder.VerticalAlignment = VerticalAlignment.Center;
            _screenshotImage = new Image { Stretch = Stretch.Uniform };
            prevGrid.Children.Add(_screenshotPlaceholder);
            prevGrid.Children.Add(_screenshotImage);
            previewBox.Child = prevGrid;
            screenStack.Children.Add(previewBox);
            screenCard.Child = screenStack;
            Grid.SetColumn(screenCard, 0);
            split.Children.Add(screenCard);

            // Right: Virtual Remote Control
            var remoteCard = MakeCard(18);
            var remoteStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            remoteStack.Children.Add(UiFactory.MakeText("Remote Control Virtual", 15, Colors.White, FontWeights.SemiBold));
            var rSub = UiFactory.MakeText("Mengirim keyevent ADB langsung ke TV", 11.5, Colors.White, FontWeights.Normal, 0.48);
            rSub.Margin = new Thickness(0, 2, 0, 14);
            remoteStack.Children.Add(rSub);

            var topRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) };
            topRow.Children.Add(MakeRemoteKey("Power", 26, Color.FromArgb(110, 239, 68, 68)));
            topRow.Children.Add(MakeRemoteKey("Setelan", 176, Color.FromArgb(55, 255, 255, 255)));
            topRow.Children.Add(MakeRemoteKey("Mute", 164, Color.FromArgb(55, 255, 255, 255)));
            remoteStack.Children.Add(topRow);

            var dpad = new Grid { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 10) };
            for (int i = 0; i < 3; i++)
            {
                dpad.RowDefinitions.Add(new RowDefinition { Height = new GridLength(46) });
                dpad.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
            }
            PlaceDpad(dpad, 0, 1, "▲", 19, false);
            PlaceDpad(dpad, 1, 0, "◀", 21, false);
            PlaceDpad(dpad, 1, 1, "OK", 23, true);
            PlaceDpad(dpad, 1, 2, "▶", 22, false);
            PlaceDpad(dpad, 2, 1, "▼", 20, false);
            remoteStack.Children.Add(dpad);

            var navRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 8) };
            navRow.Children.Add(MakeRemoteKey("Back", 4, Color.FromArgb(55, 255, 255, 255)));
            navRow.Children.Add(MakeRemoteKey("Home", 3, Color.FromArgb(80, 56, 189, 248)));
            navRow.Children.Add(MakeRemoteKey("Menu", 82, Color.FromArgb(55, 255, 255, 255)));
            remoteStack.Children.Add(navRow);

            var volRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            volRow.Children.Add(MakeRemoteKey("Vol −", 25, Color.FromArgb(46, 255, 255, 255)));
            volRow.Children.Add(MakeRemoteKey("Play/Pause", 85, Color.FromArgb(46, 255, 255, 255)));
            volRow.Children.Add(MakeRemoteKey("Vol +", 24, Color.FromArgb(46, 255, 255, 255)));
            remoteStack.Children.Add(volRow);

            remoteCard.Child = remoteStack;
            Grid.SetColumn(remoteCard, 2);
            split.Children.Add(remoteCard);

            root.Children.Add(split);
            scroll.Content = root;

            UpdateDeviceUi();
            return scroll;
        }

        private Border MakeStatCard(int col, string label, out TextBlock valueTb)
        {
            var card = MakeCard(14);
            card.Margin = new Thickness(col == 0 ? 0 : 6, 0, col == 3 ? 0 : 6, 0);
            var sp = new StackPanel();
            sp.Children.Add(UiFactory.MakeText(label, 11.2, Colors.White, FontWeights.Medium, 0.52));
            valueTb = UiFactory.MakeText("-", 13.5, Colors.White, FontWeights.SemiBold, 0.96);
            valueTb.Margin = new Thickness(0, 5, 0, 0);
            valueTb.TextWrapping = TextWrapping.Wrap;
            sp.Children.Add(valueTb);
            card.Child = sp;
            Grid.SetColumn(card, col);
            return card;
        }

        private void PlaceDpad(Grid g, int r, int c, string label, int keyCode, bool primary)
        {
            var btn = new Border
            {
                Margin = new Thickness(3),
                CornerRadius = new CornerRadius(primary ? 20 : 12),
                Background = new SolidColorBrush(primary ? Color.FromArgb(115, 52, 211, 153) : Color.FromArgb(48, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(72, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                Child = new TextBlock
                {
                    Text = label,
                    FontFamily = UiFactory.UiFont,
                    FontSize = primary ? 13 : 15,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            btn.MouseEnter += (s, e) => { btn.Background = new SolidColorBrush(primary ? Color.FromRgb(16, 185, 129) : Color.FromArgb(95, 255, 255, 255)); };
            btn.MouseLeave += (s, e) => { btn.Background = new SolidColorBrush(primary ? Color.FromArgb(115, 52, 211, 153) : Color.FromArgb(48, 255, 255, 255)); };
            btn.MouseLeftButtonUp += (s, e) => { e.Handled = true; SendRemoteKeyAsync(label, keyCode); };
            Grid.SetRow(btn, r);
            Grid.SetColumn(btn, c);
            g.Children.Add(btn);
        }

        private Border MakeRemoteKey(string label, int keyCode, Color bg)
        {
            var btn = new Border
            {
                Margin = new Thickness(4, 0, 4, 0),
                Padding = new Thickness(12, 8, 12, 8),
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(bg),
                BorderBrush = new SolidColorBrush(Color.FromArgb(55, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                Child = UiFactory.MakeText(label, 11.5, Colors.White, FontWeights.SemiBold)
            };
            btn.MouseEnter += (s, e) => { btn.Opacity = 0.86; };
            btn.MouseLeave += (s, e) => { btn.Opacity = 1.0; };
            btn.MouseLeftButtonUp += (s, e) => { e.Handled = true; SendRemoteKeyAsync(label, keyCode); };
            return btn;
        }

        // ==================== SECTION 2: DEBLOAT & PAKET TV ====================
        private UIElement BuildDebloatSection()
        {
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Header
            var hdr = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            hdr.Children.Add(UiFactory.MakeText("Debloat & Manajemen Paket Android TV", 26, Colors.White, FontWeights.Light));
            hdr.Children.Add(UiFactory.MakeText("Aman & reversibel: menggunakan pm disable-user --user 0 (bukan uninstall), dilengkapi proteksi inti CleanYourTV.", 12.8, Colors.White, FontWeights.Normal, 0.58));
            Grid.SetRow(hdr, 0);
            grid.Children.Add(hdr);

            // Top controls card: Built-in presets + Scan TV + GitHub 560+
            var topCard = MakeCard(14);
            topCard.Margin = new Thickness(0, 0, 0, 12);
            var topStack = new StackPanel();

            var presetRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            foreach (var preset in StorageService.GetBuiltInDebloatPresets())
            {
                var p = preset;
                var chip = UiFactory.MakeActionButton(p.Brand + ": " + p.Title.Split('(')[0].Trim(), "", Color.FromArgb(46, 255, 255, 255), Color.FromArgb(90, 52, 211, 153), Colors.White, () =>
                {
                    LoadPresetIntoList(p);
                    RenderPackageList();
                    if (_showToast != null) _showToast("Memuat preset " + p.Title);
                }, 31);
                chip.Margin = new Thickness(0, 0, 8, 6);
                presetRow.Children.Add(chip);
            }
            var scanLiveBtn = UiFactory.MakeActionButton("Scan Paket di TV", "\uE721", Color.FromRgb(14, 165, 233), Color.FromRgb(2, 132, 199), Colors.White, ScanTvPackagesAsync, 31);
            scanLiveBtn.Margin = new Thickness(0, 0, 8, 6);
            presetRow.Children.Add(scanLiveBtn);

            var ghBtn = UiFactory.MakeActionButton("Daftar 560+ TV (GitHub)", "\uE774", Color.FromRgb(99, 102, 241), Color.FromRgb(79, 70, 229), Colors.White, ShowGitHubCatalogDialog, 31);
            ghBtn.Margin = new Thickness(0, 0, 0, 6);
            presetRow.Children.Add(ghBtn);

            topStack.Children.Add(presetRow);

            // Search + filter row
            var filterRow = new Grid();
            filterRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            filterRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _pkgSearchBox = UiFactory.MakeDarkTextBox("");
            _pkgSearchBox.ToolTip = "Cari nama paket atau kategori...";
            _pkgSearchBox.TextChanged += (s, e) => RenderPackageList();
            Grid.SetColumn(_pkgSearchBox, 0);
            filterRow.Children.Add(_pkgSearchBox);

            var filterBtns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 0, 0) };
            filterBtns.Children.Add(MakeFilterChip("Semua", "all"));
            filterBtns.Children.Add(MakeFilterChip("Aktif", "enabled"));
            filterBtns.Children.Add(MakeFilterChip("Nonaktif", "disabled"));
            filterBtns.Children.Add(MakeFilterChip("Pilih Aman", "__select_safe__"));
            filterBtns.Children.Add(MakeFilterChip("Kosongkan", "__clear__"));
            Grid.SetColumn(filterBtns, 1);
            filterRow.Children.Add(filterBtns);

            topStack.Children.Add(filterRow);
            topCard.Child = topStack;
            Grid.SetRow(topCard, 1);
            grid.Children.Add(topCard);

            // Package list container
            var listCard = MakeCard(10);
            listCard.Padding = new Thickness(10);
            var listScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _pkgListPanel = new StackPanel();
            listScroll.Content = _pkgListPanel;
            listCard.Child = listScroll;
            Grid.SetRow(listCard, 2);
            grid.Children.Add(listCard);

            // Bottom Action Bar
            var actionBar = new Grid { Margin = new Thickness(0, 12, 0, 0) };
            actionBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            actionBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _pkgSummaryText = UiFactory.MakeText("", 12, Colors.White, FontWeights.Medium, 0.72);
            _pkgSummaryText.VerticalAlignment = VerticalAlignment.Center;
            actionBar.Children.Add(_pkgSummaryText);

            var btns = new StackPanel { Orientation = Orientation.Horizontal };
            var backupBtn = UiFactory.MakeActionButton("Backup Dulu", "\uE74E", Color.FromArgb(65, 255, 255, 255), Color.FromArgb(100, 255, 255, 255), Colors.White, BackupNowAsync, 38);
            backupBtn.Margin = new Thickness(0, 0, 8, 0);
            var restoreBtn = UiFactory.MakeActionButton("Pulihkan (Enable)", "\uE7A7", Color.FromRgb(16, 185, 129), Color.FromRgb(5, 150, 105), Colors.White, () => ApplyPackageActionAsync(false), 38);
            restoreBtn.Margin = new Thickness(0, 0, 8, 0);
            var disableBtn = UiFactory.MakeActionButton("Nonaktifkan Terpilih", "\uE74D", Color.FromRgb(239, 68, 68), Color.FromRgb(220, 38, 38), Colors.White, () => ApplyPackageActionAsync(true), 38);
            btns.Children.Add(backupBtn);
            btns.Children.Add(restoreBtn);
            btns.Children.Add(disableBtn);
            Grid.SetColumn(btns, 1);
            actionBar.Children.Add(btns);

            Grid.SetRow(actionBar, 3);
            grid.Children.Add(actionBar);

            RenderPackageList();
            return grid;
        }

        private Border MakeFilterChip(string label, string actionKey)
        {
            var btn = UiFactory.MakeActionButton(label, "", Color.FromArgb(38, 255, 255, 255), Color.FromArgb(80, 255, 255, 255), Colors.White, () =>
            {
                if (actionKey == "__select_safe__")
                {
                    foreach (var p in _packageItems)
                        p.IsSelected = !p.IsCoreProtected && !p.IsWarningPackage;
                }
                else if (actionKey == "__clear__")
                {
                    foreach (var p in _packageItems) p.IsSelected = false;
                }
                else
                {
                    _pkgFilter = actionKey;
                }
                RenderPackageList();
            }, 34);
            btn.Margin = new Thickness(5, 0, 0, 0);
            return btn;
        }

        private void LoadPresetIntoList(DebloatPreset preset)
        {
            _currentPresetSource = preset.Source + " · " + preset.Title;
            _packageItems = preset.Packages.Select(pkg =>
            {
                bool core = SafetyGuard.IsCoreProtected(pkg);
                string warn = SafetyGuard.GetWarningReason(pkg);
                bool hasWarn = !core && !string.IsNullOrEmpty(warn);
                return new TvPackageItem
                {
                    PackageName = pkg,
                    Label = pkg,
                    Category = SafetyGuard.ClassifyCategory(pkg),
                    IsEnabled = true,
                    IsInstalled = false,
                    StateText = "Preset",
                    IsCoreProtected = core,
                    IsWarningPackage = hasWarn,
                    WarningReason = warn,
                    IsSelected = !core && !hasWarn
                };
            }).ToList();
        }

        private void RenderPackageList()
        {
            if (_pkgListPanel == null) return;
            _pkgListPanel.Children.Clear();

            string query = (_pkgSearchBox != null ? _pkgSearchBox.Text : "").Trim().ToLowerInvariant();
            var filtered = _packageItems.Where(p =>
            {
                if (_pkgFilter == "enabled" && !p.IsEnabled) return false;
                if (_pkgFilter == "disabled" && p.IsEnabled) return false;
                if (!string.IsNullOrEmpty(query))
                {
                    return p.PackageName.ToLowerInvariant().Contains(query) ||
                           p.Category.ToLowerInvariant().Contains(query);
                }
                return true;
            }).ToList();

            foreach (var item in filtered)
            {
                var pkg = item;
                var row = new Grid { Margin = new Thickness(4, 2, 4, 2) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var cb = new CheckBox
                {
                    IsChecked = pkg.IsSelected,
                    IsEnabled = !pkg.IsCoreProtected,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                cb.Checked += (s, e) => { pkg.IsSelected = true; UpdatePkgSummary(); };
                cb.Unchecked += (s, e) => { pkg.IsSelected = false; UpdatePkgSummary(); };
                Grid.SetColumn(cb, 0);
                row.Children.Add(cb);

                var txtSp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 4, 10, 4) };
                txtSp.Children.Add(UiFactory.MakeText(pkg.PackageName, 13, pkg.IsCoreProtected ? Color.FromRgb(148, 163, 184) : Colors.White, FontWeights.Medium));
                string meta = pkg.Category + (!string.IsNullOrEmpty(pkg.WarningReason) ? (" · " + pkg.WarningReason) : "");
                var metaTb = UiFactory.MakeText(meta, 11, pkg.IsCoreProtected ? Color.FromRgb(248, 113, 113) : (pkg.IsWarningPackage ? Color.FromRgb(251, 191, 36) : Colors.White), FontWeights.Normal, pkg.IsCoreProtected || pkg.IsWarningPackage ? 0.92 : 0.48);
                metaTb.TextWrapping = TextWrapping.Wrap;
                txtSp.Children.Add(metaTb);
                Grid.SetColumn(txtSp, 1);
                row.Children.Add(txtSp);

                var badges = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                if (pkg.IsCoreProtected)
                    badges.Children.Add(UiFactory.MakeBadge("DILINDUNGI", Color.FromRgb(248, 113, 113)));
                else if (pkg.IsWarningPackage)
                    badges.Children.Add(UiFactory.MakeBadge("PERINGATAN", Color.FromRgb(251, 191, 36)));

                var stateBadge = UiFactory.MakeBadge(
                    pkg.StateText,
                    pkg.StateText == "Nonaktif" ? Color.FromRgb(148, 163, 184) :
                    pkg.StateText == "Aktif" ? Color.FromRgb(52, 211, 153) : Color.FromRgb(56, 189, 248));
                stateBadge.Margin = new Thickness(6, 0, 0, 0);
                badges.Children.Add(stateBadge);
                Grid.SetColumn(badges, 2);
                row.Children.Add(badges);

                var border = new Border
                {
                    CornerRadius = new CornerRadius(10),
                    Background = new SolidColorBrush(Color.FromArgb(16, 255, 255, 255)),
                    Padding = new Thickness(6, 4, 10, 4),
                    Margin = new Thickness(0, 0, 0, 5),
                    Child = row
                };
                _pkgListPanel.Children.Add(border);
            }

            if (filtered.Count == 0)
            {
                var empty = UiFactory.MakeText("Tidak ada paket yang cocok dengan filter.", 13, Colors.White, FontWeights.Normal, 0.5);
                empty.HorizontalAlignment = HorizontalAlignment.Center;
                empty.Margin = new Thickness(0, 32, 0, 0);
                _pkgListPanel.Children.Add(empty);
            }

            UpdatePkgSummary();
        }

        private void UpdatePkgSummary()
        {
            if (_pkgSummaryText == null) return;
            int sel = _packageItems.Count(p => p.IsSelected);
            int prot = _packageItems.Count(p => p.IsCoreProtected);
            _pkgSummaryText.Text = string.Format("Sumber: {0}   |   Total: {1}   ·   Dipilih: {2}   ·   Dilindungi: {3}",
                _currentPresetSource, _packageItems.Count, sel, prot);
        }

        private void ShowGitHubCatalogDialog()
        {
            var win = new Window
            {
                Title = "Katalog Model TV CleanYourTV (GitHub)",
                Width = 560,
                Height = 560,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = SystemHelper.BrushFromHex("#0D121E", 1.0),
                Foreground = Brushes.White
            };

            var root = new Grid { Margin = new Thickness(20) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var hdr = UiFactory.MakeText("Daftar 560+ Model TV · gathin23/cleanyourtv", 18, Colors.White, FontWeights.SemiBold);
            root.Children.Add(hdr);

            _ghSearchBox = UiFactory.MakeDarkTextBox("");
            _ghSearchBox.Margin = new Thickness(0, 12, 0, 10);
            Grid.SetRow(_ghSearchBox, 1);
            root.Children.Add(_ghSearchBox);

            _ghModelsList = new ListBox
            {
                Background = new SolidColorBrush(Color.FromArgb(180, 16, 22, 34)),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)),
                FontFamily = UiFactory.UiFont,
                FontSize = 13
            };
            Grid.SetRow(_ghModelsList, 2);
            root.Children.Add(_ghModelsList);

            var status = UiFactory.MakeText("Memuat daftar model dari GitHub...", 12, Colors.White, FontWeights.Normal, 0.6);
            var btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var loadBtn = UiFactory.MakeActionButton("Gunakan Model Terpilih", "\uE896", Color.FromRgb(16, 185, 129), Color.FromRgb(5, 150, 105), Colors.White, () =>
            {
                string selected = _ghModelsList.SelectedItem as string;
                if (string.IsNullOrEmpty(selected)) return;
                win.Close();
                FetchAndLoadGitHubModelAsync(selected);
            }, 36);
            btns.Children.Add(loadBtn);

            var footer = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
            DockPanel.SetDock(btns, Dock.Right);
            footer.Children.Add(btns);
            footer.Children.Add(status);
            Grid.SetRow(footer, 3);
            root.Children.Add(footer);

            _ghSearchBox.TextChanged += (s, e) =>
            {
                string q = _ghSearchBox.Text.Trim().ToLowerInvariant();
                _ghModelsList.Items.Clear();
                foreach (var m in _githubModels.Where(x => string.IsNullOrEmpty(q) || x.ToLowerInvariant().Contains(q)))
                    _ghModelsList.Items.Add(m);
            };

            win.Content = root;

            Task.Run(() =>
            {
                string err;
                var list = _githubModels.Count > 0 ? _githubModels : AdbService.FetchGitHubExampleModels(out err);
                if (list.Count > 0) _githubModels = list;
                Dispatcher.Invoke(() =>
                {
                    _ghModelsList.Items.Clear();
                    foreach (var m in _githubModels) _ghModelsList.Items.Add(m);
                    status.Text = _githubModels.Count > 0 ? (_githubModels.Count + " model tersedia. Ketik merk (mis: tcl, xiaomi, sony, aqua).") : "Gagal memuat dari GitHub.";
                });
            });

            win.ShowDialog();
        }

        // ==================== SECTION 3: TEMA TV & CONFIG ====================
        private UIElement BuildThemesSection()
        {
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var hdr = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };
            hdr.Children.Add(UiFactory.MakeText("Tema CleanYourTV & Config JSON", 26, Colors.White, FontWeights.Light));
            hdr.Children.Add(UiFactory.MakeText("Ubah tampilan Launcher PC sekaligus buat / push file config.json resmi untuk launcher Android TV.", 13, Colors.White, FontWeights.Normal, 0.58));
            grid.Children.Add(hdr);

            var split = new Grid();
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });

            var themesScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var themesStack = new StackPanel();
            foreach (var th in StorageService.GetThemePresets())
            {
                var preset = th;
                bool active = (preset.Id == _selectedThemeId);
                var card = new Border
                {
                    CornerRadius = new CornerRadius(14),
                    Padding = new Thickness(14),
                    Margin = new Thickness(0, 0, 0, 10),
                    Background = new SolidColorBrush(active ? Color.FromArgb(65, 56, 189, 248) : Color.FromArgb(24, 255, 255, 255)),
                    BorderBrush = new SolidColorBrush(active ? Color.FromRgb(56, 189, 248) : Color.FromArgb(44, 255, 255, 255)),
                    BorderThickness = new Thickness(active ? 2 : 1),
                    Cursor = Cursors.Hand
                };
                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(54) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var swatch = new Border
                {
                    Width = 44,
                    Height = 44,
                    CornerRadius = new CornerRadius(10),
                    Background = new LinearGradientBrush(
                        SystemHelper.ParseHexColor(preset.GradientTopHex, Colors.Black),
                        SystemHelper.ParseHexColor(preset.AccentHex, Colors.DeepSkyBlue),
                        new Point(0, 0), new Point(1, 1)),
                    BorderBrush = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)),
                    BorderThickness = new Thickness(1)
                };
                row.Children.Add(swatch);

                var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                info.Children.Add(UiFactory.MakeText(preset.Name + "  (" + preset.Columns + " kolom)", 14, Colors.White, FontWeights.SemiBold));
                info.Children.Add(UiFactory.MakeText(preset.Tagline, 11.5, Colors.White, FontWeights.Normal, 0.58));
                Grid.SetColumn(info, 1);
                row.Children.Add(info);
                card.Child = row;

                card.MouseLeftButtonUp += (s, e) =>
                {
                    _selectedThemeId = preset.Id;
                    ShowSection("themes");
                };
                themesStack.Children.Add(card);
            }
            themesScroll.Content = themesStack;
            Grid.SetColumn(themesScroll, 0);
            split.Children.Add(themesScroll);

            // Right: Live JSON preview + actions
            var rightCard = MakeCard(18);
            var rightDock = new DockPanel();
            var selectedTheme = StorageService.GetThemePresets().FirstOrDefault(p => p.Id == _selectedThemeId) ?? StorageService.GetThemePresets()[0];

            var topLabel = UiFactory.MakeText("Pratinjau config.json (" + selectedTheme.Name + ")", 14, Colors.White, FontWeights.SemiBold);
            topLabel.Margin = new Thickness(0, 0, 0, 10);
            DockPanel.SetDock(topLabel, Dock.Top);
            rightDock.Children.Add(topLabel);

            var actionRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            var applyPcBtn = UiFactory.MakeActionButton("Terapkan ke PC", "\uE73E", Color.FromRgb(16, 185, 129), Color.FromRgb(5, 150, 105), Colors.White, () =>
            {
                _config.ActiveThemeId = selectedTheme.Id;
                _config.Columns = selectedTheme.Columns;
                StorageService.SaveConfig(_config);
                if (_onThemeApplied != null) _onThemeApplied();
                if (_showToast != null) _showToast("Tema '" + selectedTheme.Name + "' diterapkan ke Launcher PC!");
                AppendLog("Tema Launcher PC diubah ke: " + selectedTheme.Name);
            }, 36);
            applyPcBtn.Margin = new Thickness(0, 0, 8, 0);

            var exportBtn = UiFactory.MakeActionButton("Ekspor JSON", "\uE74E", Color.FromArgb(65, 255, 255, 255), Color.FromArgb(100, 255, 255, 255), Colors.White, () =>
            {
                StorageService.EnsureDirectories();
                string path = System.IO.Path.Combine(StorageService.ExportsDir, "config-" + selectedTheme.Id + ".json");
                File.WriteAllText(path, _themeJsonPreview.Text, new System.Text.UTF8Encoding(false));
                AppendLog("config.json diekspor ke: " + path);
                if (_showToast != null) _showToast("Tersimpan di " + path);
            }, 36);
            exportBtn.Margin = new Thickness(0, 0, 8, 0);

            var pushBtn = UiFactory.MakeActionButton("Push ke TV (ADB)", "\uE898", Color.FromRgb(14, 165, 233), Color.FromRgb(2, 132, 199), Colors.White, () => PushThemeAsync(_themeJsonPreview.Text), 36);
            actionRow.Children.Add(applyPcBtn);
            actionRow.Children.Add(exportBtn);
            actionRow.Children.Add(pushBtn);
            DockPanel.SetDock(actionRow, Dock.Bottom);
            rightDock.Children.Add(actionRow);

            _themeJsonPreview = new TextBox
            {
                Text = StorageService.BuildCleanYourTvThemeJson(selectedTheme, _config),
                AcceptsReturn = true,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 12.5,
                Foreground = new SolidColorBrush(Color.FromRgb(167, 243, 208)),
                Background = new SolidColorBrush(Color.FromArgb(220, 8, 12, 20)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(55, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12)
            };
            rightDock.Children.Add(_themeJsonPreview);
            rightCard.Child = rightDock;
            Grid.SetColumn(rightCard, 2);
            split.Children.Add(rightCard);

            Grid.SetRow(split, 1);
            grid.Children.Add(split);
            return grid;
        }

        // ==================== SECTION 4: BACKUP & LOG ====================
        private UIElement BuildBackupsSection()
        {
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.1, GridUnitType.Star) });

            var hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            var openFolderBtn = UiFactory.MakeActionButton("Buka Folder Backup", "\uE8B7", Color.FromArgb(65, 255, 255, 255), Color.FromArgb(100, 255, 255, 255), Colors.White, () =>
            {
                StorageService.EnsureDirectories();
                try { System.Diagnostics.Process.Start("explorer.exe", StorageService.BackupsDir); } catch { }
            }, 34);
            DockPanel.SetDock(openFolderBtn, Dock.Right);
            hdr.Children.Add(openFolderBtn);

            var titleStack = new StackPanel();
            titleStack.Children.Add(UiFactory.MakeText("Riwayat Backup & Log ADB", 26, Colors.White, FontWeights.Light));
            titleStack.Children.Add(UiFactory.MakeText("Setiap aksi debloat otomatis menyimpan titik pemulihan di " + StorageService.BackupsDir, 12, Colors.White, FontWeights.Normal, 0.52));
            hdr.Children.Add(titleStack);
            Grid.SetRow(hdr, 0);
            grid.Children.Add(hdr);

            var backupCard = MakeCard(14);
            backupCard.Margin = new Thickness(0, 0, 0, 14);
            var bScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _backupListPanel = new StackPanel();
            bScroll.Content = _backupListPanel;
            backupCard.Child = bScroll;
            Grid.SetRow(backupCard, 1);
            grid.Children.Add(backupCard);

            var logCard = MakeCard(14);
            var logDock = new DockPanel();
            var logTitle = UiFactory.MakeText("Log Perintah ADB", 13.5, Colors.White, FontWeights.SemiBold);
            logTitle.Margin = new Thickness(0, 0, 0, 8);
            DockPanel.SetDock(logTitle, Dock.Top);
            logDock.Children.Add(logTitle);

            _logBox = new TextBox
            {
                IsReadOnly = true,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                TextWrapping = TextWrapping.Wrap,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.8,
                Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                Background = new SolidColorBrush(Color.FromArgb(220, 6, 9, 15)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
                Padding = new Thickness(10),
                Text = string.Join(Environment.NewLine, _logEntries.ToArray())
            };
            logDock.Children.Add(_logBox);
            logCard.Child = logDock;
            Grid.SetRow(logCard, 2);
            grid.Children.Add(logCard);

            RenderBackupsList();
            return grid;
        }

        private void RenderBackupsList()
        {
            if (_backupListPanel == null) return;
            _backupListPanel.Children.Clear();
            var backups = StorageService.ListBackups();
            if (backups.Count == 0)
            {
                var empty = UiFactory.MakeText("Belum ada backup tersimpan. Klik 'Backup Dulu' di tab Debloat untuk membuat cadangan paket TV.", 12.5, Colors.White, FontWeights.Normal, 0.5);
                empty.Margin = new Thickness(8, 12, 8, 12);
                _backupListPanel.Children.Add(empty);
                return;
            }
            foreach (var rec in backups)
            {
                var b = rec;
                var row = new DockPanel();
                var restoreBtn = UiFactory.MakeActionButton("Pulihkan Paket", "\uE7A7", Color.FromRgb(16, 185, 129), Color.FromRgb(5, 150, 105), Colors.White, () => RestoreFromBackupAsync(b), 32);
                DockPanel.SetDock(restoreBtn, Dock.Right);
                row.Children.Add(restoreBtn);

                var info = new StackPanel();
                info.Children.Add(UiFactory.MakeText(b.TvModel + "  ·  " + b.CreatedAt, 13, Colors.White, FontWeights.SemiBold));
                info.Children.Add(UiFactory.MakeText(b.Note + " (" + b.PackagesToRestore.Count + " paket tercatat untuk restore)", 11.5, Colors.White, FontWeights.Normal, 0.56));
                row.Children.Add(info);

                var item = new Border
                {
                    CornerRadius = new CornerRadius(10),
                    Background = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255)),
                    Padding = new Thickness(12, 10, 12, 10),
                    Margin = new Thickness(0, 0, 0, 8),
                    Child = row
                };
                _backupListPanel.Children.Add(item);
            }
        }

        private Border MakeCard(double radius)
        {
            return new Border
            {
                CornerRadius = new CornerRadius(radius),
                Background = new SolidColorBrush(Color.FromArgb(185, 16, 22, 34)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(16)
            };
        }

        // ==================== ASYNC ACTIONS ====================
        private void ConnectTvAsync()
        {
            if (_isBusy) return;
            string host = (_hostInput != null ? _hostInput.Text : _config.LastTvHost).Trim();
            if (string.IsNullOrEmpty(host)) return;
            _config.LastTvHost = host;
            StorageService.SaveConfig(_config);

            SetBusy(true, "Menghubungkan ke " + host + "...");
            Task.Run(() =>
            {
                AppendLog("adb connect " + host);
                var res = _adb.Connect(host);
                AppendLog(res.Combined);
                _deviceInfo = _adb.GetDeviceInfo();
                UpdateDeviceUi();
                SetBusy(false);
                Dispatcher.Invoke(() =>
                {
                    if (_showToast != null)
                        _showToast(_deviceInfo.IsConnected ? ("Terhubung ke " + _deviceInfo.Model) : ("Gagal terhubung: " + res.Combined));
                });
            });
        }

        private void DisconnectTvAsync()
        {
            if (_isBusy) return;
            SetBusy(true, "Memutus koneksi ADB...");
            Task.Run(() =>
            {
                var res = _adb.Disconnect(_adb.ActiveTarget);
                AppendLog("adb disconnect -> " + res.Combined);
                _deviceInfo = new TvDeviceInfo();
                UpdateDeviceUi();
                SetBusy(false);
            });
        }

        private void RefreshDeviceAsync()
        {
            if (_isBusy) return;
            SetBusy(true, "Memeriksa perangkat ADB...");
            Task.Run(() =>
            {
                _deviceInfo = _adb.GetDeviceInfo();
                UpdateDeviceUi();
                AppendLog(_deviceInfo.IsConnected ? ("Perangkat aktif: " + _deviceInfo.Manufacturer + " " + _deviceInfo.Model) : "Tidak ada perangkat ADB aktif.");
                SetBusy(false);
            });
        }

        private void CaptureScreenshotAsync()
        {
            if (_isBusy) return;
            SetBusy(true, "Mengambil screenshot dari TV...");
            Task.Run(() =>
            {
                string err;
                byte[] bytes = _adb.CaptureScreenshotBytes(out err);
                SetBusy(false);
                Dispatcher.Invoke(() =>
                {
                    if (bytes == null)
                    {
                        AppendLog("Screenshot gagal: " + err);
                        if (_showToast != null) _showToast("Screenshot gagal: " + err);
                        return;
                    }
                    try
                    {
                        var bmp = new BitmapImage();
                        using (var ms = new MemoryStream(bytes))
                        {
                            bmp.BeginInit();
                            bmp.CacheOption = BitmapCacheOption.OnLoad;
                            bmp.StreamSource = ms;
                            bmp.EndInit();
                            bmp.Freeze();
                        }
                        _screenshotImage.Source = bmp;
                        _screenshotPlaceholder.Visibility = Visibility.Collapsed;
                        AppendLog("Screenshot TV diperbarui (" + (bytes.Length / 1024) + " KB).");
                    }
                    catch (Exception ex)
                    {
                        AppendLog("Gagal menampilkan screenshot: " + ex.Message);
                    }
                });
            });
        }

        private void SendRemoteKeyAsync(string label, int keyCode)
        {
            Task.Run(() =>
            {
                var res = _adb.SendKeyEvent(keyCode);
                AppendLog("Remote [" + label + "] keyevent " + keyCode + (res.ExitCode == 0 ? " OK" : (" ERR: " + res.Combined)));
            });
        }

        private void ScanTvPackagesAsync()
        {
            if (_isBusy) return;
            SetBusy(true, "Memindai paket terpasang di Android TV...");
            Task.Run(() =>
            {
                var enabled = _adb.ListPackages("-e --user 0");
                var disabled = _adb.ListPackages("-d --user 0");
                var all = enabled.Union(disabled).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
                var disSet = new HashSet<string>(disabled, StringComparer.OrdinalIgnoreCase);

                if (all.Count == 0)
                {
                    SetBusy(false);
                    Dispatcher.Invoke(() =>
                    {
                        AppendLog("Gagal memindai paket. Pastikan Android TV sudah terhubung di tab Koneksi.");
                        if (_showToast != null) _showToast("Belum terhubung ke Android TV.");
                    });
                    return;
                }

                var items = all.Select(pkg =>
                {
                    bool core = SafetyGuard.IsCoreProtected(pkg);
                    string warn = SafetyGuard.GetWarningReason(pkg);
                    bool dis = disSet.Contains(pkg);
                    return new TvPackageItem
                    {
                        PackageName = pkg,
                        Label = pkg,
                        Category = SafetyGuard.ClassifyCategory(pkg),
                        IsEnabled = !dis,
                        IsInstalled = true,
                        StateText = dis ? "Nonaktif" : "Aktif",
                        IsCoreProtected = core,
                        IsWarningPackage = !core && !string.IsNullOrEmpty(warn),
                        WarningReason = warn,
                        IsSelected = false
                    };
                }).ToList();

                _packageItems = items;
                _currentPresetSource = "Scan Langsung TV (" + _adb.ActiveTarget + ")";
                AppendLog("Scan selesai: " + enabled.Count + " aktif, " + disabled.Count + " nonaktif.");
                SetBusy(false);
                Dispatcher.Invoke(() => RenderPackageList());
            });
        }

        private void FetchAndLoadGitHubModelAsync(string modelFolder)
        {
            SetBusy(true, "Mengunduh daftar debloat " + modelFolder + "...");
            Task.Run(() =>
            {
                string err;
                var preset = AdbService.FetchGitHubDebloatPreset(modelFolder, out err);
                SetBusy(false);
                Dispatcher.Invoke(() =>
                {
                    if (preset == null)
                    {
                        AppendLog("Gagal mengunduh " + modelFolder + ": " + err);
                        if (_showToast != null) _showToast("Gagal mengunduh daftar model.");
                        return;
                    }
                    LoadPresetIntoList(preset);
                    RenderPackageList();
                    AppendLog("Berhasil memuat " + preset.Packages.Count + " paket dari " + modelFolder);
                    if (_showToast != null) _showToast("Memuat " + preset.Packages.Count + " paket dari " + modelFolder);
                });
            });
        }

        private void BackupNowAsync()
        {
            if (_isBusy) return;
            SetBusy(true, "Membuat cadangan paket Android TV...");
            Task.Run(() =>
            {
                var enabled = _adb.ListPackages("-e --user 0");
                var disabled = _adb.ListPackages("-d --user 0");
                var selected = _packageItems.Where(p => p.IsSelected && !p.IsCoreProtected).Select(p => p.PackageName).ToList();
                var rec = new BackupRecord
                {
                    TvEndpoint = _adb.ActiveTarget,
                    TvModel = _deviceInfo.Model != "-" ? _deviceInfo.Model : "TV",
                    Note = "Backup manual dari CleanYourTV Desktop",
                    AllEnabledSnapshot = enabled,
                    AllDisabledSnapshot = disabled,
                    PackagesToRestore = selected.Count > 0 ? selected : disabled
                };
                string path = StorageService.SaveBackup(rec);
                AppendLog("Backup tersimpan: " + path);
                SetBusy(false);
                Dispatcher.Invoke(() =>
                {
                    if (_showToast != null) _showToast("Backup tersimpan di " + System.IO.Path.GetFileName(path));
                    RenderBackupsList();
                });
            });
        }

        private void ApplyPackageActionAsync(bool disable)
        {
            if (_isBusy) return;
            var targets = _packageItems.Where(p => p.IsSelected && !p.IsCoreProtected && SafetyGuard.IsValidPackageName(p.PackageName)).ToList();
            if (targets.Count == 0)
            {
                if (_showToast != null) _showToast("Pilih minimal satu paket aman terlebih dahulu.");
                return;
            }

            if (!_adb.IsAdbAvailable())
            {
                if (_showToast != null) _showToast("adb.exe tidak ditemukan.");
                return;
            }

            string verb = disable ? "menonaktifkan" : "memulihkan";
            var confirm = MessageBox.Show(
                string.Format("Anda akan {0} {1} paket pada TV ({2}).\n\n{3}\nLanjutkan?",
                    verb,
                    targets.Count,
                    string.IsNullOrEmpty(_adb.ActiveTarget) ? "default" : _adb.ActiveTarget,
                    disable ? "Backup otomatis akan dibuat sebelum menonaktifkan. Paket TIDAK di-uninstall." : "Paket akan diaktifkan kembali (pm enable --user 0)."),
                "Konfirmasi CleanYourTV",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            SetBusy(true, (disable ? "Menonaktifkan " : "Memulihkan ") + targets.Count + " paket...");
            Task.Run(() =>
            {
                if (disable)
                {
                    var rec = new BackupRecord
                    {
                        TvEndpoint = _adb.ActiveTarget,
                        TvModel = _deviceInfo.Model != "-" ? _deviceInfo.Model : "TV",
                        Note = "Auto-backup sebelum menonaktifkan " + targets.Count + " paket",
                        PackagesToRestore = targets.Select(t => t.PackageName).ToList()
                    };
                    string bPath = StorageService.SaveBackup(rec);
                    AppendLog("Auto-backup ditulis: " + bPath);
                }

                int ok = 0;
                int fail = 0;
                foreach (var pkg in targets)
                {
                    string cmd = disable
                        ? ("pm disable-user --user 0 " + pkg.PackageName)
                        : ("pm enable --user 0 " + pkg.PackageName);
                    var res = _adb.Shell(cmd, 8000);
                    if (res.ExitCode == 0 && res.Combined.IndexOf("Exception", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        ok++;
                        pkg.IsEnabled = !disable;
                        pkg.StateText = disable ? "Nonaktif" : "Aktif";
                        AppendLog("OK: " + cmd);
                    }
                    else
                    {
                        fail++;
                        AppendLog("GAGAL: " + cmd + " -> " + res.Combined);
                    }
                }

                SetBusy(false);
                Dispatcher.Invoke(() =>
                {
                    RenderPackageList();
                    if (_showToast != null)
                        _showToast(string.Format("Selesai: {0} berhasil, {1} gagal.", ok, fail));
                });
            });
        }

        private void RestoreFromBackupAsync(BackupRecord rec)
        {
            if (_isBusy || rec.PackagesToRestore.Count == 0) return;
            SetBusy(true, "Memulihkan " + rec.PackagesToRestore.Count + " paket dari backup...");
            Task.Run(() =>
            {
                int ok = 0;
                foreach (string pkg in rec.PackagesToRestore.Distinct())
                {
                    if (!SafetyGuard.IsValidPackageName(pkg)) continue;
                    var res = _adb.Shell("pm enable --user 0 " + pkg, 8000);
                    if (res.ExitCode == 0) ok++;
                    AppendLog("RESTORE " + pkg + ": " + res.Combined);
                }
                SetBusy(false);
                Dispatcher.Invoke(() =>
                {
                    if (_showToast != null) _showToast("Pulih " + ok + " / " + rec.PackagesToRestore.Count + " paket.");
                });
            });
        }

        private void PushThemeAsync(string json)
        {
            if (_isBusy) return;
            SetBusy(true, "Mengirim config.json ke Android TV...");
            Task.Run(() =>
            {
                string localPath;
                var res = _adb.PushThemeConfigJson(json, out localPath);
                AppendLog("Push config.json (" + localPath + ") -> " + res.Combined);
                SetBusy(false);
                Dispatcher.Invoke(() =>
                {
                    if (_showToast != null)
                        _showToast(res.ExitCode == 0 ? "Tema config.json terkirim ke TV!" : ("Gagal push: " + res.Combined));
                });
            });
        }
    }
}
