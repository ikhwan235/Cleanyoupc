using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace CleanYourTVDesktop
{
    public class LauncherView : Grid
    {
        private readonly AppConfig _config;
        private readonly AdbService _adb;
        private readonly Action _openAdbManager;
        private readonly Action _openDigitalTv;
        private readonly Action<AppTile> _openEmbeddedWeb;
        private readonly Action _resumeBackgroundWeb;
        private readonly Action _toggleFullscreen;
        private readonly Action<string> _showToast;
        private readonly Action _onStartScreensaver;
        private readonly Action _onOpenSettings;
        private readonly Action _onOpenLibrary;
        private readonly Action _onOpenPhoneRemote;

        private ThemePreset _theme;
        private List<AppTile> _dockTiles = new List<AppTile>();
        private List<AppTile> _gridTiles = new List<AppTile>();
        private List<TileCard> _allCards = new List<TileCard>();
        private int _focusedIndex = 0;
        private bool _tvConnected = false;
        private string _tvStatusLabel = "ADB TV";

        // Background visuals
        private LinearGradientBrush _bgBrush;
        private GradientStop _ambientStopCenter;
        private GradientStop _ambientStopMid;
        private Ellipse _ambientOrb;
        private Ellipse _secondaryOrb;

        // Header visuals
        private TextBlock _greetingText;
        private TextBlock _clockText;
        private TextBlock _dateText;
        private TextBlock _statsText;
        private TextBlock _networkLabel;
        private TextBlock _adbLabel;
        private Ellipse _adbDot;
        private Border _nowPlayingPill;
        private TextBlock _nowPlayingLabel;

        // Top shelf visuals
        private Border _shelfBadgeBorder;
        private TextBlock _shelfBadgeText;
        private TextBlock _shelfTitle;
        private TextBlock _shelfSubtitle;
        private TextBlock _shelfDesc;
        private Border _shelfLaunchBtn;
        private StackPanel _shelfPanel;

        // Layout containers
        private ScrollViewer _scrollViewer;
        private Border _dockContainer;
        private Grid _dockGrid;
        private TextBlock _gridHeaderText;
        private Grid _appGrid;
        private Border _contextPopupBackdrop;
        private Border _inputsPopupBackdrop;

        private DispatcherTimer _clockTimer;
        private DispatcherTimer _statsTimer;

        private class TileCard
        {
            public AppTile Tile;
            public bool IsDock;
            public bool IsAddButton;
            public Border OuterBorder;
            public Border SurfaceBorder;
            public ScaleTransform Scale;
            public TextBlock TitleBelow;
            public DropShadowEffect Shadow;
        }

        public LauncherView(
            AppConfig config,
            AdbService adb,
            Action openAdbManager,
            Action openDigitalTv,
            Action<AppTile> openEmbeddedWeb,
            Action resumeBackgroundWeb,
            Action toggleFullscreen,
            Action<string> showToast,
            Action onStartScreensaver,
            Action onOpenSettings,
            Action onOpenLibrary,
            Action onOpenPhoneRemote)
        {
            _config = config;
            _adb = adb;
            _openAdbManager = openAdbManager;
            _openDigitalTv = openDigitalTv;
            _openEmbeddedWeb = openEmbeddedWeb;
            _resumeBackgroundWeb = resumeBackgroundWeb;
            _toggleFullscreen = toggleFullscreen;
            _showToast = showToast;
            _onStartScreensaver = onStartScreensaver;
            _onOpenSettings = onOpenSettings;
            _onOpenLibrary = onOpenLibrary;
            _onOpenPhoneRemote = onOpenPhoneRemote;

            Focusable = true;
            FocusVisualStyle = null;
            ClipToBounds = true;

            BuildVisualTree();
            ApplyThemeAndRebuild(true);
            StartTimers();
        }

        private void BuildVisualTree()
        {
            // 1. Base gradient background
            _bgBrush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0.4, 1)
            };
            _bgBrush.GradientStops.Add(new GradientStop(Colors.Black, 0));
            _bgBrush.GradientStops.Add(new GradientStop(Colors.Black, 1));
            Background = _bgBrush;

            // 2. Ambient glow orb (top shelf halo matching focused app color)
            _ambientStopCenter = new GradientStop(Color.FromArgb(120, 56, 189, 248), 0.0);
            _ambientStopMid = new GradientStop(Color.FromArgb(45, 56, 189, 248), 0.45);
            var ambientBrush = new RadialGradientBrush
            {
                GradientOrigin = new Point(0.5, 0.5),
                Center = new Point(0.5, 0.5),
                RadiusX = 0.5,
                RadiusY = 0.5
            };
            ambientBrush.GradientStops.Add(_ambientStopCenter);
            ambientBrush.GradientStops.Add(_ambientStopMid);
            ambientBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 1.0));

            _ambientOrb = new Ellipse
            {
                Width = 1350,
                Height = 820,
                Fill = ambientBrush,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, -250, -200, 0),
                IsHitTestVisible = false,
                Opacity = 0.96
            };
            Children.Add(_ambientOrb);

            // Secondary subtle glow orb (bottom-left atmospheric balance)
            var secBrush = new RadialGradientBrush();
            secBrush.GradientStops.Add(new GradientStop(Color.FromArgb(52, 99, 102, 241), 0.0));
            secBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 1.0));
            _secondaryOrb = new Ellipse
            {
                Width = 820,
                Height = 620,
                Fill = secBrush,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(-260, 0, 0, -220),
                IsHitTestVisible = false
            };
            Children.Add(_secondaryOrb);

            // 3. Main scrollable layout
            _scrollViewer = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Background = Brushes.Transparent,
                Padding = new Thickness(0)
            };

            var rootStack = new StackPanel
            {
                Margin = new Thickness(56, 28, 56, 40)
            };

            // Header bar
            var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 18) };
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var leftHeader = new StackPanel();
            _greetingText = UiFactory.MakeText("", 13.5, Colors.White, FontWeights.Medium, 0.72);
            _greetingText.Margin = new Thickness(2, 0, 0, 1);
            leftHeader.Children.Add(_greetingText);

            var clockRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom };
            _clockText = UiFactory.MakeText("00:00", 38, Colors.White, FontWeights.Light, 0.96);
            _clockText.Margin = new Thickness(0, -4, 14, 0);
            _dateText = UiFactory.MakeText("", 13.5, Colors.White, FontWeights.Normal, 0.65);
            _dateText.VerticalAlignment = VerticalAlignment.Bottom;
            _dateText.Margin = new Thickness(0, 0, 0, 7);
            clockRow.Children.Add(_clockText);
            clockRow.Children.Add(_dateText);
            leftHeader.Children.Add(clockRow);

            _statsText = UiFactory.MakeText("", 11.5, Colors.White, FontWeights.Normal, 0.46);
            _statsText.Margin = new Thickness(2, 3, 0, 0);
            leftHeader.Children.Add(_statsText);
            Grid.SetColumn(leftHeader, 0);
            headerGrid.Children.Add(leftHeader);

            // Right header pill buttons
            var rightHeader = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 6, 0, 0)
            };

            // Now-playing pill (visible only when audio/app is minimized in background, e.g. Spotify)
            _nowPlayingPill = BuildNowPlayingPill();
            _nowPlayingPill.Margin = new Thickness(0, 0, 10, 0);
            _nowPlayingPill.Visibility = Visibility.Collapsed;
            rightHeader.Children.Add(_nowPlayingPill);

            // Phone Remote pill
            var remotePill = UiFactory.MakeGlassPillButton("\uE8EA", "Remote HP", (s, e) => { if (_onOpenPhoneRemote != null) _onOpenPhoneRemote(); }, 36);
            remotePill.ToolTip = "Kontrol dari HP Android lewat Wi-Fi (R)";
            remotePill.Margin = new Thickness(0, 0, 10, 0);
            rightHeader.Children.Add(remotePill);

            // ADB status pill
            var adbPill = BuildAdbPill();
            adbPill.Margin = new Thickness(0, 0, 10, 0);
            rightHeader.Children.Add(adbPill);

            // Inputs / Scrcpy pill
            var inputsPill = UiFactory.MakeGlassPillButton("\uE7F4", "Input", (s, e) => ShowInputsPopup(), 36);
            inputsPill.Margin = new Thickness(0, 0, 10, 0);
            rightHeader.Children.Add(inputsPill);

            // Network pill
            var netPill = BuildNetworkPill();
            netPill.Margin = new Thickness(0, 0, 10, 0);
            rightHeader.Children.Add(netPill);

            // Screensaver icon pill
            var ssPill = UiFactory.MakeGlassPillButton("\uE823", "", (s, e) => { if (_onStartScreensaver != null) _onStartScreensaver(); }, 36);
            ssPill.ToolTip = "Screensaver Jam (S)";
            ssPill.Margin = new Thickness(0, 0, 10, 0);
            rightHeader.Children.Add(ssPill);

            // Settings / Theme pill
            var setPill = UiFactory.MakeGlassPillButton("\uE713", "Pengaturan", (s, e) => { if (_onOpenSettings != null) _onOpenSettings(); }, 36);
            rightHeader.Children.Add(setPill);

            Grid.SetColumn(rightHeader, 1);
            headerGrid.Children.Add(rightHeader);
            rootStack.Children.Add(headerGrid);

            // Top shelf hero display
            _shelfPanel = new StackPanel
            {
                Margin = new Thickness(4, 14, 0, 20),
                MinHeight = 136
            };
            _shelfBadgeBorder = new Border
            {
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(9, 3, 9, 3),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 10),
                BorderThickness = new Thickness(1)
            };
            _shelfBadgeText = UiFactory.MakeText("STREAMING", 10.5, Colors.White, FontWeights.Bold, 0.96);
            _shelfBadgeBorder.Child = _shelfBadgeText;
            _shelfPanel.Children.Add(_shelfBadgeBorder);

            _shelfTitle = UiFactory.MakeText("CleanYourTV", 52, Colors.White, FontWeights.Light, 0.98);
            _shelfTitle.Margin = new Thickness(-2, -6, 0, 4);
            _shelfPanel.Children.Add(_shelfTitle);

            _shelfSubtitle = UiFactory.MakeText("", 16, Colors.White, FontWeights.Medium, 0.78);
            _shelfSubtitle.Margin = new Thickness(1, 0, 0, 4);
            _shelfPanel.Children.Add(_shelfSubtitle);

            _shelfDesc = UiFactory.MakeText("", 13.5, Colors.White, FontWeights.Normal, 0.56);
            _shelfDesc.TextWrapping = TextWrapping.Wrap;
            _shelfDesc.MaxWidth = 560;
            _shelfDesc.HorizontalAlignment = HorizontalAlignment.Left;
            _shelfDesc.Margin = new Thickness(1, 0, 0, 14);
            _shelfPanel.Children.Add(_shelfDesc);

            var shelfActions = new StackPanel { Orientation = Orientation.Horizontal };
            _shelfLaunchBtn = UiFactory.MakeGlassPillButton("\uE768", "Buka Sekarang", (s, e) => LaunchFocusedTile(), 36, true);
            _shelfLaunchBtn.Margin = new Thickness(0, 0, 12, 0);
            shelfActions.Children.Add(_shelfLaunchBtn);

            var libBtn = UiFactory.MakeGlassPillButton("\uE71D", "Perpustakaan Aplikasi", (s, e) => { if (_onOpenLibrary != null) _onOpenLibrary(); }, 36);
            libBtn.Margin = new Thickness(0, 0, 14, 0);
            shelfActions.Children.Add(libBtn);

            var hint = UiFactory.MakeText("Panah: Navigasi  ·  Enter: Buka  ·  M: Menu Ubin  ·  A: ADB Manager  ·  F11: Layar Penuh", 11.5, Colors.White, FontWeights.Normal, 0.38);
            hint.VerticalAlignment = VerticalAlignment.Center;
            shelfActions.Children.Add(hint);

            _shelfPanel.Children.Add(shelfActions);
            rootStack.Children.Add(_shelfPanel);

            // Dock Container (Apple TV style rounded frosted bar)
            _dockContainer = new Border
            {
                CornerRadius = new CornerRadius(24),
                Padding = new Thickness(18, 16, 18, 12),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 0, 22)
            };
            _dockGrid = new Grid();
            _dockContainer.Child = _dockGrid;
            rootStack.Children.Add(_dockContainer);

            // Grid header
            var gridHeaderRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 2, 0, 14) };
            _gridHeaderText = UiFactory.MakeText("Semua Aplikasi", 16, Colors.White, FontWeights.SemiBold, 0.88);
            gridHeaderRow.Children.Add(_gridHeaderText);
            var gridSub = UiFactory.MakeText("   ·   Klik kanan atau tekan M untuk mengatur posisi", 12, Colors.White, FontWeights.Normal, 0.42);
            gridSub.VerticalAlignment = VerticalAlignment.Center;
            gridHeaderRow.Children.Add(gridSub);
            rootStack.Children.Add(gridHeaderRow);

            // Grid of apps
            _appGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            rootStack.Children.Add(_appGrid);

            _scrollViewer.Content = rootStack;
            Children.Add(_scrollViewer);

            // Popups container layers
            _contextPopupBackdrop = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(120, 0, 0, 0)),
                Visibility = Visibility.Collapsed
            };
            _contextPopupBackdrop.MouseLeftButtonDown += (s, e) => { ClosePopups(); };
            Children.Add(_contextPopupBackdrop);

            _inputsPopupBackdrop = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(120, 0, 0, 0)),
                Visibility = Visibility.Collapsed
            };
            _inputsPopupBackdrop.MouseLeftButtonDown += (s, e) => { ClosePopups(); };
            Children.Add(_inputsPopupBackdrop);

            UpdateClockAndDate();
            UpdateNetworkInfo();
            UpdateStats();
        }

        private Border BuildNowPlayingPill()
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(13, 0, 15, 0) };
            var ic = UiFactory.MakeIcon("\uE8D6", 13.5, Color.FromRgb(52, 211, 153), 0.98);
            ic.Margin = new Thickness(0, 0, 8, 0);
            _nowPlayingLabel = UiFactory.MakeText("Sedang Diputar", 12, Colors.White, FontWeights.SemiBold, 0.96);
            _nowPlayingLabel.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(ic);
            sp.Children.Add(_nowPlayingLabel);

            var border = new Border
            {
                Height = 36,
                CornerRadius = new CornerRadius(18),
                Background = new SolidColorBrush(Color.FromArgb(62, 16, 185, 129)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(145, 52, 211, 153)),
                BorderThickness = new Thickness(1),
                Child = sp,
                Cursor = Cursors.Hand
            };
            border.MouseEnter += (s, e) => { border.Background = new SolidColorBrush(Color.FromArgb(95, 16, 185, 129)); };
            border.MouseLeave += (s, e) => { border.Background = new SolidColorBrush(Color.FromArgb(62, 16, 185, 129)); };
            border.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (_resumeBackgroundWeb != null) _resumeBackgroundWeb(); };
            return border;
        }

        public void SetNowPlayingBadge(bool visible, string appName)
        {
            _nowPlayingPill.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            if (!string.IsNullOrEmpty(appName))
                _nowPlayingLabel.Text = appName;
        }

        private Border BuildAdbPill()
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(13, 0, 15, 0) };
            _adbDot = new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _adbLabel = UiFactory.MakeText("ADB TV", 12.5, Colors.White, FontWeights.Medium, 0.94);
            _adbLabel.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(_adbDot);
            sp.Children.Add(_adbLabel);

            var border = new Border
            {
                Height = 36,
                CornerRadius = new CornerRadius(18),
                Background = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(62, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Child = sp,
                Cursor = Cursors.Hand
            };
            border.MouseEnter += (s, e) => { border.Background = new SolidColorBrush(Color.FromArgb(84, 255, 255, 255)); };
            border.MouseLeave += (s, e) => { border.Background = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255)); };
            border.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (_openAdbManager != null) _openAdbManager(); };
            return border;
        }

        private Border BuildNetworkPill()
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(13, 0, 15, 0) };
            var ic = UiFactory.MakeIcon("\uE701", 13.5, Colors.White, 0.92);
            ic.Margin = new Thickness(0, 0, 8, 0);
            _networkLabel = UiFactory.MakeText("Jaringan", 12.5, Colors.White, FontWeights.Medium, 0.92);
            _networkLabel.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(ic);
            sp.Children.Add(_networkLabel);

            var border = new Border
            {
                Height = 36,
                CornerRadius = new CornerRadius(18),
                Background = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(62, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Child = sp,
                Cursor = Cursors.Hand
            };
            border.MouseEnter += (s, e) => { border.Background = new SolidColorBrush(Color.FromArgb(84, 255, 255, 255)); };
            border.MouseLeave += (s, e) => { border.Background = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255)); };
            border.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                UpdateNetworkInfo();
                if (_showToast != null) _showToast("Status jaringan: " + _networkLabel.Text);
            };
            return border;
        }

        private void StartTimers()
        {
            _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
            _clockTimer.Tick += (s, e) => UpdateClockAndDate();
            _clockTimer.Start();

            _statsTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            _statsTimer.Tick += (s, e) => UpdateStats();
            _statsTimer.Start();
        }

        private void UpdateClockAndDate()
        {
            _greetingText.Text = SystemHelper.GetIndonesianGreeting();
            _greetingText.Visibility = _config.ShowGreeting ? Visibility.Visible : Visibility.Collapsed;
            _clockText.Text = DateTime.Now.ToString("HH:mm");
            _dateText.Text = SystemHelper.GetIndonesianDate();
        }

        private void UpdateNetworkInfo()
        {
            bool online;
            string ip;
            string label = SystemHelper.GetNetworkSummary(out online, out ip);
            _networkLabel.Text = online ? label : "Offline";
        }

        private void UpdateStats()
        {
            if (!_config.ShowStats)
            {
                _statsText.Visibility = Visibility.Collapsed;
                return;
            }
            _statsText.Visibility = Visibility.Visible;
            _statsText.Text = SystemHelper.GetSystemStatsLine();
        }

        public void SetTvConnectionState(bool connected, string label)
        {
            _tvConnected = connected;
            _tvStatusLabel = string.IsNullOrWhiteSpace(label) ? (connected ? "TV Terhubung" : "ADB TV") : label;
            _adbLabel.Text = _tvStatusLabel;
            _adbDot.Fill = new SolidColorBrush(connected ? Color.FromRgb(52, 211, 153) : Color.FromRgb(148, 163, 184));
        }

        public void ApplyThemeAndRebuild(bool preserveFocus = true)
        {
            var presets = StorageService.GetThemePresets();
            _theme = presets.FirstOrDefault(p => p.Id == _config.ActiveThemeId) ?? presets[0];

            Color topCol = SystemHelper.ParseHexColor(_theme.GradientTopHex, Colors.Black);
            Color botCol = SystemHelper.ParseHexColor(_theme.GradientBottomHex, Colors.Black);
            _bgBrush.GradientStops[0].Color = topCol;
            _bgBrush.GradientStops[1].Color = botCol;

            _ambientOrb.Visibility = _theme.AmbientGlow ? Visibility.Visible : Visibility.Collapsed;
            _secondaryOrb.Visibility = _theme.AmbientGlow ? Visibility.Visible : Visibility.Collapsed;

            Color dockCol = SystemHelper.ParseHexColor(_theme.DockBgHex, Color.FromRgb(24, 28, 38));
            _dockContainer.Background = new SolidColorBrush(SystemHelper.ColorWithAlpha(dockCol, _theme.DockGlass ? _theme.DockOpacity : 0.92));
            _dockContainer.BorderBrush = new SolidColorBrush(SystemHelper.ColorWithAlpha(Colors.White, _theme.DockGlass ? 0.16 : 0.08));

            UpdateClockAndDate();
            UpdateStats();

            int oldIndex = preserveFocus ? _focusedIndex : 0;
            RebuildTiles();
            if (_allCards.Count > 0)
            {
                _focusedIndex = Math.Max(0, Math.Min(oldIndex, _allCards.Count - 1));
                UpdateFocusVisuals(false);
            }
        }

        private void RebuildTiles()
        {
            _dockGrid.Children.Clear();
            _dockGrid.ColumnDefinitions.Clear();
            _appGrid.Children.Clear();
            _appGrid.ColumnDefinitions.Clear();
            _appGrid.RowDefinitions.Clear();
            _allCards.Clear();

            var visible = _config.Apps.Where(a => !a.IsHidden).OrderBy(a => a.SortOrder).ToList();
            int cols = Math.Max(3, Math.Min(6, _config.Columns));

            _dockTiles = visible.Where(a => a.IsDock).Take(cols).ToList();
            var dockIds = new HashSet<string>(_dockTiles.Select(d => d.Id));
            _gridTiles = visible.Where(a => !dockIds.Contains(a.Id)).ToList();

            // Build dock row (evenly distributes actual dock apps without blank trailing slots)
            int dockCols = Math.Max(1, _dockTiles.Count);
            for (int c = 0; c < dockCols; c++)
                _dockGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            for (int i = 0; i < _dockTiles.Count; i++)
            {
                var card = CreateTileCard(_dockTiles[i], true, false, _allCards.Count);
                Grid.SetColumn(card.OuterBorder, i);
                _dockGrid.Children.Add(card.OuterBorder);
                _allCards.Add(card);
            }
            _dockContainer.Visibility = _dockTiles.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

            // Build app grid
            int totalGridItems = _gridTiles.Count + 1; // +1 for Add App card
            int rows = (int)Math.Ceiling(totalGridItems / (double)cols);
            for (int c = 0; c < cols; c++)
                _appGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (int r = 0; r < rows; r++)
                _appGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            for (int i = 0; i < _gridTiles.Count; i++)
            {
                var card = CreateTileCard(_gridTiles[i], false, false, _allCards.Count);
                Grid.SetRow(card.OuterBorder, i / cols);
                Grid.SetColumn(card.OuterBorder, i % cols);
                _appGrid.Children.Add(card.OuterBorder);
                _allCards.Add(card);
            }

            // Add App tile card
            var addTile = new AppTile
            {
                Id = "__add__",
                Name = "Tambah Aplikasi",
                Subtitle = "Web, .EXE, atau Folder",
                Category = "Perpustakaan",
                Description = "Tambahkan aplikasi PC, game, folder film, atau tautan streaming favorit ke layar TV Anda.",
                AccentHex = _theme.AccentHex,
                AccentSecondaryHex = "#1E293B",
                BadgeText = "+",
                Glyph = "\uE710"
            };
            var addCard = CreateTileCard(addTile, false, true, _allCards.Count);
            int addPos = _gridTiles.Count;
            Grid.SetRow(addCard.OuterBorder, addPos / cols);
            Grid.SetColumn(addCard.OuterBorder, addPos % cols);
            _appGrid.Children.Add(addCard.OuterBorder);
            _allCards.Add(addCard);
        }

        private TileCard CreateTileCard(AppTile tile, bool isDock, bool isAddButton, int index)
        {
            Color c1 = SystemHelper.ParseHexColor(tile.AccentHex, Color.FromRgb(56, 189, 248));
            Color c2 = SystemHelper.ParseHexColor(tile.AccentSecondaryHex, Color.FromRgb(15, 23, 42));

            double tileHeight = _config.Columns >= 6 ? (isDock ? 98 : 90) : (isDock ? 116 : 102);

            var scale = new ScaleTransform(1.0, 1.0);
            var shadow = new DropShadowEffect
            {
                Color = c1,
                BlurRadius = 26,
                ShadowDepth = 0,
                Opacity = 0.0
            };

            var stack = new StackPanel
            {
                Margin = new Thickness(9, 6, 9, 10),
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = scale
            };

            var bgGrad = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1)
            };
            if (isAddButton)
            {
                bgGrad.GradientStops.Add(new GradientStop(Color.FromArgb(46, 255, 255, 255), 0));
                bgGrad.GradientStops.Add(new GradientStop(Color.FromArgb(20, 255, 255, 255), 1));
            }
            else
            {
                bgGrad.GradientStops.Add(new GradientStop(SystemHelper.ColorWithAlpha(c1, 0.90), 0));
                bgGrad.GradientStops.Add(new GradientStop(SystemHelper.ColorWithAlpha(c2, 0.96), 1));
            }

            var surfaceInner = new Grid();
            // Subtle glossy sheen overlay on top half
            var sheen = new Border
            {
                CornerRadius = new CornerRadius(17, 17, 0, 0),
                VerticalAlignment = VerticalAlignment.Top,
                Height = tileHeight * 0.48,
                Background = new LinearGradientBrush(
                    Color.FromArgb(isAddButton ? (byte)16 : (byte)54, 255, 255, 255),
                    Color.FromArgb(0, 255, 255, 255),
                    new Point(0, 0), new Point(0, 1)),
                IsHitTestVisible = false
            };
            surfaceInner.Children.Add(sheen);

            // Center emblem (crisp vector brand logo!)
            var emblem = IconFactory.BuildTileEmblem(tile, isAddButton, _config.Columns >= 6);
            surfaceInner.Children.Add(emblem);

            var surfaceBorder = new Border
            {
                Height = tileHeight,
                CornerRadius = new CornerRadius(18),
                Background = bgGrad,
                BorderBrush = new SolidColorBrush(Color.FromArgb(44, 255, 255, 255)),
                BorderThickness = new Thickness(1.5),
                Child = surfaceInner,
                Effect = shadow,
                SnapsToDevicePixels = true
            };
            stack.Children.Add(surfaceBorder);

            var titleBelow = UiFactory.MakeText(tile.Name, isDock ? 13 : 12.5, Colors.White, FontWeights.Medium, 0.78);
            titleBelow.HorizontalAlignment = HorizontalAlignment.Center;
            titleBelow.Margin = new Thickness(0, 9, 0, 0);
            stack.Children.Add(titleBelow);

            var outer = new Border
            {
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                Child = stack,
                Tag = index
            };

            outer.MouseEnter += (s, e) =>
            {
                if (_focusedIndex != index)
                {
                    _focusedIndex = index;
                    SoundEffects.PlayMove();
                    UpdateFocusVisuals(false);
                }
            };
            outer.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                _focusedIndex = index;
                UpdateFocusVisuals(false);
                LaunchFocusedTile();
            };
            outer.MouseRightButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (!isAddButton)
                {
                    _focusedIndex = index;
                    UpdateFocusVisuals(false);
                    ShowTileContextPopup(tile);
                }
            };

            return new TileCard
            {
                Tile = tile,
                IsDock = isDock,
                IsAddButton = isAddButton,
                OuterBorder = outer,
                SurfaceBorder = surfaceBorder,
                Scale = scale,
                TitleBelow = titleBelow,
                Shadow = shadow
            };
        }

        private void UpdateFocusVisuals(bool scrollIntoView)
        {
            if (_allCards.Count == 0) return;
            int dur = _config.ReducedMotion ? 0 : 180;

            for (int i = 0; i < _allCards.Count; i++)
            {
                var card = _allCards[i];
                bool focused = (i == _focusedIndex);

                if (dur > 0)
                {
                    UiFactory.AnimateScale(card.Scale, focused ? 1.07 : 1.0, dur);
                }
                else
                {
                    card.Scale.ScaleX = focused ? 1.07 : 1.0;
                    card.Scale.ScaleY = focused ? 1.07 : 1.0;
                }

                card.SurfaceBorder.BorderBrush = new SolidColorBrush(focused ? Color.FromArgb(245, 255, 255, 255) : Color.FromArgb(42, 255, 255, 255));
                card.SurfaceBorder.BorderThickness = new Thickness(focused ? 2.4 : 1.2);
                card.TitleBelow.Foreground = new SolidColorBrush(SystemHelper.ColorWithAlpha(Colors.White, focused ? 1.0 : 0.62));
                card.TitleBelow.FontWeight = focused ? FontWeights.SemiBold : FontWeights.Normal;
                card.Shadow.Opacity = focused ? (_config.ReducedMotion ? 0.45 : 0.68) : 0.0;
                Panel.SetZIndex(card.OuterBorder, focused ? 10 : 1);
            }

            var active = _allCards[_focusedIndex];
            UpdateTopShelf(active.Tile, active.IsAddButton);

            if (scrollIntoView)
            {
                active.OuterBorder.BringIntoView();
            }
        }

        private void UpdateTopShelf(AppTile tile, bool isAdd)
        {
            Color accent = SystemHelper.ParseHexColor(tile.AccentHex, Color.FromRgb(56, 189, 248));
            _shelfTitle.Text = tile.Name;
            _shelfSubtitle.Text = string.IsNullOrEmpty(tile.Subtitle) ? tile.Category : tile.Subtitle;
            _shelfDesc.Text = tile.Description;
            _shelfBadgeText.Text = (tile.Category ?? "APLIKASI").ToUpperInvariant();
            _shelfBadgeBorder.Background = new SolidColorBrush(SystemHelper.ColorWithAlpha(accent, 0.22));
            _shelfBadgeBorder.BorderBrush = new SolidColorBrush(SystemHelper.ColorWithAlpha(accent, 0.68));
            _shelfLaunchBtn.Background = new SolidColorBrush(SystemHelper.ColorWithAlpha(accent, 0.30));
            _shelfLaunchBtn.BorderBrush = new SolidColorBrush(SystemHelper.ColorWithAlpha(accent, 0.80));
            _shelfLaunchBtn.Visibility = Visibility.Visible;

            // Animate ambient glow color smoothly!
            Color targetCenter = SystemHelper.ColorWithAlpha(accent, _theme.GlowOpacity);
            Color targetMid = SystemHelper.ColorWithAlpha(accent, _theme.GlowOpacity * 0.34);

            if (_config.ReducedMotion)
            {
                _ambientStopCenter.Color = targetCenter;
                _ambientStopMid.Color = targetMid;
            }
            else
            {
                var anim1 = new ColorAnimation(targetCenter, TimeSpan.FromMilliseconds(420));
                var anim2 = new ColorAnimation(targetMid, TimeSpan.FromMilliseconds(420));
                _ambientStopCenter.BeginAnimation(GradientStop.ColorProperty, anim1);
                _ambientStopMid.BeginAnimation(GradientStop.ColorProperty, anim2);
            }
        }

        public void LaunchFocusedTile()
        {
            if (_allCards.Count == 0 || _focusedIndex < 0 || _focusedIndex >= _allCards.Count) return;
            SoundEffects.PlaySelect();
            var card = _allCards[_focusedIndex];
            if (card.IsAddButton)
            {
                if (_onOpenLibrary != null) _onOpenLibrary();
                return;
            }

            var tile = card.Tile;
            if (string.Equals(tile.TargetType, "internal", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(tile.Target, "adb-manager", StringComparison.OrdinalIgnoreCase))
            {
                if (_openAdbManager != null) _openAdbManager();
                return;
            }

            if (string.Equals(tile.TargetType, "internal", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(tile.Target, "digital-tv", StringComparison.OrdinalIgnoreCase))
            {
                if (_openDigitalTv != null) _openDigitalTv();
                return;
            }

            // Open ALL http/https streaming/web apps INSIDE CleanYourTV Desktop via embedded WebView2!
            if (_config.UseEdgeAppMode &&
                string.Equals(tile.TargetType, "url", StringComparison.OrdinalIgnoreCase) &&
                (tile.Target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                 tile.Target.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
            {
                if (_openEmbeddedWeb != null) _openEmbeddedWeb(tile);
                return;
            }

            string err;
            SystemHelper.LaunchAppTile(tile, false, out err);
            if (!string.IsNullOrEmpty(err))
            {
                if (_showToast != null) _showToast(err);
            }
            else
            {
                if (_showToast != null) _showToast("Membuka " + tile.Name + "...");
            }
        }

        public bool HandleKeyDown(Key key)
        {
            if (_contextPopupBackdrop.Visibility == Visibility.Visible ||
                _inputsPopupBackdrop.Visibility == Visibility.Visible)
            {
                if (key == Key.Escape || key == Key.Back)
                {
                    ClosePopups();
                    return true;
                }
                return false;
            }

            if (key == Key.A)
            {
                if (_openAdbManager != null) _openAdbManager();
                return true;
            }
            if (key == Key.R)
            {
                if (_onOpenPhoneRemote != null) _onOpenPhoneRemote();
                return true;
            }
            if (key == Key.S)
            {
                if (_onStartScreensaver != null) _onStartScreensaver();
                return true;
            }
            if (key == Key.T)
            {
                if (_onOpenSettings != null) _onOpenSettings();
                return true;
            }
            if (key == Key.L)
            {
                if (_onOpenLibrary != null) _onOpenLibrary();
                return true;
            }
            if (key == Key.F11)
            {
                if (_toggleFullscreen != null) _toggleFullscreen();
                return true;
            }
            if (key == Key.M)
            {
                if (_allCards.Count > 0 && !_allCards[_focusedIndex].IsAddButton)
                {
                    ShowTileContextPopup(_allCards[_focusedIndex].Tile);
                    return true;
                }
            }
            if (key == Key.Enter || key == Key.Space)
            {
                LaunchFocusedTile();
                return true;
            }

            int cols = Math.Max(3, Math.Min(6, _config.Columns));
            int dockCount = _dockTiles.Count;
            int total = _allCards.Count;
            if (total == 0) return false;

            if (key == Key.Right)
            {
                if (_focusedIndex + 1 < total) { _focusedIndex++; SoundEffects.PlayMove(); }
                else SoundEffects.PlayBump();
                UpdateFocusVisuals(true);
                return true;
            }
            if (key == Key.Left)
            {
                if (_focusedIndex - 1 >= 0) { _focusedIndex--; SoundEffects.PlayMove(); }
                else SoundEffects.PlayBump();
                UpdateFocusVisuals(true);
                return true;
            }
            if (key == Key.Down)
            {
                int prev = _focusedIndex;
                if (_focusedIndex < dockCount)
                {
                    int target = dockCount + Math.Min(_focusedIndex, Math.Max(0, total - dockCount - 1));
                    if (target < total) _focusedIndex = target;
                }
                else
                {
                    int target = _focusedIndex + cols;
                    if (target < total) _focusedIndex = target;
                    else _focusedIndex = total - 1;
                }
                if (_focusedIndex != prev) SoundEffects.PlayMove(); else SoundEffects.PlayBump();
                UpdateFocusVisuals(true);
                return true;
            }
            if (key == Key.Up)
            {
                int prev = _focusedIndex;
                if (_focusedIndex >= dockCount)
                {
                    int gridIdx = _focusedIndex - dockCount;
                    if (gridIdx < cols && dockCount > 0)
                    {
                        _focusedIndex = Math.Min(gridIdx, dockCount - 1);
                    }
                    else
                    {
                        _focusedIndex = Math.Max(0, _focusedIndex - cols);
                    }
                }
                if (_focusedIndex != prev) SoundEffects.PlayMove(); else SoundEffects.PlayBump();
                UpdateFocusVisuals(true);
                return true;
            }

            return false;
        }

        private void ClosePopups()
        {
            _contextPopupBackdrop.Visibility = Visibility.Collapsed;
            _contextPopupBackdrop.Child = null;
            _inputsPopupBackdrop.Visibility = Visibility.Collapsed;
            _inputsPopupBackdrop.Child = null;
        }

        public void LaunchTileByKeyword(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword)) return;
            string q = keyword.Trim().ToLowerInvariant();
            // Prefer exact name match first, then substring match on name/target
            var match = _config.Apps.FirstOrDefault(a => !a.IsHidden && string.Equals(a.Name ?? "", keyword.Trim(), StringComparison.OrdinalIgnoreCase))
                     ?? _config.Apps.FirstOrDefault(a => !a.IsHidden && ((a.Name ?? "").ToLowerInvariant().Contains(q) || (a.Target ?? "").ToLowerInvariant().Contains(q)));
            if (match == null) return;
            SoundEffects.PlaySelect();

            if (string.Equals(match.TargetType, "internal", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(match.Target, "adb-manager", StringComparison.OrdinalIgnoreCase))
            {
                if (_openAdbManager != null) _openAdbManager();
                return;
            }
            if (string.Equals(match.TargetType, "internal", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(match.Target, "digital-tv", StringComparison.OrdinalIgnoreCase))
            {
                if (_openDigitalTv != null) _openDigitalTv();
                return;
            }
            if (_config.UseEdgeAppMode &&
                string.Equals(match.TargetType, "url", StringComparison.OrdinalIgnoreCase) &&
                (match.Target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                 match.Target.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
            {
                if (_openEmbeddedWeb != null) _openEmbeddedWeb(match);
                return;
            }
            string err;
            SystemHelper.LaunchAppTile(match, false, out err);
        }

        public void ShowPhoneRemotePopup(PhoneRemoteServer server)
        {
            ClosePopups();
            var card = new Border
            {
                Width = 440,
                CornerRadius = new CornerRadius(24),
                Background = new SolidColorBrush(Color.FromArgb(248, 13, 18, 28)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(80, 52, 211, 153)),
                BorderThickness = new Thickness(1.2),
                Padding = new Thickness(26),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            card.MouseLeftButtonDown += (s, e) => { e.Handled = true; };

            var sp = new StackPanel();
            var hdr = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            hdr.Children.Add(UiFactory.MakeIcon("\uE8EA", 22, Color.FromRgb(52, 211, 153)));
            var title = UiFactory.MakeText("Remote HP via Wi-Fi", 21, Colors.White, FontWeights.SemiBold);
            title.Margin = new Thickness(10, 0, 0, 0);
            hdr.Children.Add(title);
            sp.Children.Add(hdr);

            var sub = UiFactory.MakeText("Scan QR code atau buka alamat ini di Chrome HP Android (pastikan satu Wi-Fi):", 12, Colors.White, FontWeights.Normal, 0.65);
            sub.TextAlignment = TextAlignment.Center;
            sub.TextWrapping = TextWrapping.Wrap;
            sub.Margin = new Thickness(0, 8, 0, 14);
            sp.Children.Add(sub);

            string primaryUrl = server.GetPrimaryUrl();

            // QR code container
            var qrFrame = new Border
            {
                Width = 204,
                Height = 204,
                CornerRadius = new CornerRadius(16),
                Background = Brushes.White,
                Padding = new Thickness(10),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 14)
            };
            var qrImg = new Image { Stretch = Stretch.Uniform };
            qrFrame.Child = qrImg;
            sp.Children.Add(qrFrame);

            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12;
                    using (var wc = new System.Net.WebClient())
                    {
                        byte[] bytes = wc.DownloadData("https://api.qrserver.com/v1/create-qr-code/?size=240x240&margin=6&data=" + Uri.EscapeDataString(primaryUrl));
                        Dispatcher.Invoke(() =>
                        {
                            try
                            {
                                var bmp = new System.Windows.Media.Imaging.BitmapImage();
                                using (var ms = new System.IO.MemoryStream(bytes))
                                {
                                    bmp.BeginInit();
                                    bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                                    bmp.StreamSource = ms;
                                    bmp.EndInit();
                                    bmp.Freeze();
                                }
                                qrImg.Source = bmp;
                            }
                            catch { }
                        });
                    }
                }
                catch { }
            });

            // URL box
            var urlBox = new Border
            {
                CornerRadius = new CornerRadius(12),
                Background = new SolidColorBrush(Color.FromArgb(40, 16, 185, 129)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(115, 52, 211, 153)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 8)
            };
            var urlTxt = UiFactory.MakeText(primaryUrl, 15, Color.FromRgb(167, 243, 208), FontWeights.Bold);
            urlTxt.HorizontalAlignment = HorizontalAlignment.Center;
            urlBox.Child = urlTxt;
            sp.Children.Add(urlBox);

            var ips = PhoneRemoteServer.GetLocalIpv4Addresses();
            if (ips.Count > 1)
            {
                var alt = UiFactory.MakeText("Alternatif LAN/IP lain: http://" + ips[1] + ":" + server.Port + "/", 11, Colors.White, FontWeights.Normal, 0.52);
                alt.HorizontalAlignment = HorizontalAlignment.Center;
                alt.Margin = new Thickness(0, 0, 0, 6);
                sp.Children.Add(alt);
            }

            var status = UiFactory.MakeText(
                server.IsRunning ? ("Status: Aktif · Perintah terakhir: " + server.LastCommand) : "Status: Nonaktif",
                11.5, Colors.White, FontWeights.Normal, 0.58);
            status.HorizontalAlignment = HorizontalAlignment.Center;
            status.Margin = new Thickness(0, 2, 0, 14);
            sp.Children.Add(status);

            var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            var copyBtn = UiFactory.MakeActionButton("Salin Alamat", "\uE8C8", Color.FromRgb(14, 165, 233), Color.FromRgb(2, 132, 199), Colors.White, () =>
            {
                try { Clipboard.SetText(primaryUrl); if (_showToast != null) _showToast("Alamat disalin: " + primaryUrl); } catch { }
            }, 36);
            copyBtn.Margin = new Thickness(0, 0, 10, 0);

            var closeBtn = UiFactory.MakeActionButton("Tutup", "", Color.FromArgb(65, 255, 255, 255), Color.FromArgb(100, 255, 255, 255), Colors.White, ClosePopups, 36);
            btnRow.Children.Add(copyBtn);
            btnRow.Children.Add(closeBtn);
            sp.Children.Add(btnRow);

            var tip = UiFactory.MakeText("Scan QR untuk remote web atau unduh aplikasi Android di:\n" + primaryUrl + "CleanYourTVRemote.apk", 10.5, Colors.White, FontWeights.Normal, 0.50);
            tip.TextAlignment = TextAlignment.Center;
            tip.TextWrapping = TextWrapping.Wrap;
            tip.Margin = new Thickness(0, 12, 0, 0);
            sp.Children.Add(tip);

            card.Child = sp;
            _inputsPopupBackdrop.Child = card;
            _inputsPopupBackdrop.Visibility = Visibility.Visible;
        }

        private void ShowInputsPopup()
        {
            var card = new Border
            {
                Width = 420,
                CornerRadius = new CornerRadius(22),
                Background = new SolidColorBrush(Color.FromArgb(245, 16, 20, 30)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(75, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(24),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            card.MouseLeftButtonDown += (s, e) => { e.Handled = true; };

            var sp = new StackPanel();
            sp.Children.Add(UiFactory.MakeText("Input & Kontrol Perangkat", 20, Colors.White, FontWeights.SemiBold));
            var sub = UiFactory.MakeText(
                _tvConnected ? ("Terhubung ke " + _adb.ActiveTarget) : "Belum ada Android TV terhubung via ADB.",
                12.5, Colors.White, FontWeights.Normal, 0.62);
            sub.Margin = new Thickness(0, 4, 0, 18);
            sp.Children.Add(sub);

            AddPopupMenuItem(sp, "\uE950", "Buka CleanYourTV ADB Manager", "Kelola debloat, backup, remote & tema Android TV", () =>
            {
                ClosePopups();
                if (_openAdbManager != null) _openAdbManager();
            });
            AddPopupMenuItem(sp, "\uE7F4", "Mirror Layar Android TV (scrcpy)", _adb.IsScrcpyAvailable() ? "Buka jendela kontrol real-time scrcpy" : "scrcpy belum ditemukan", () =>
            {
                ClosePopups();
                string err;
                _adb.LaunchScrcpy(out err);
                if (!string.IsNullOrEmpty(err) && _showToast != null) _showToast(err);
            });
            AddPopupMenuItem(sp, "\uE740", "Ganti Mode Layar Penuh (F11)", "Toggle tampilan kiosk / jendela desktop", () =>
            {
                ClosePopups();
                if (_toggleFullscreen != null) _toggleFullscreen();
            });
            AddPopupMenuItem(sp, "\uE8B7", "Buka File Explorer", "Jelajahi file video, film & media lokal", () =>
            {
                ClosePopups();
                try { System.Diagnostics.Process.Start("explorer.exe"); } catch { }
            });

            var closeBtn = UiFactory.MakeActionButton("Tutup", "", Color.FromArgb(60, 255, 255, 255), Color.FromArgb(95, 255, 255, 255), Colors.White, ClosePopups, 36);
            closeBtn.Margin = new Thickness(0, 14, 0, 0);
            sp.Children.Add(closeBtn);

            card.Child = sp;
            _inputsPopupBackdrop.Child = card;
            _inputsPopupBackdrop.Visibility = Visibility.Visible;
        }

        private void ShowTileContextPopup(AppTile tile)
        {
            var card = new Border
            {
                Width = 380,
                CornerRadius = new CornerRadius(22),
                Background = new SolidColorBrush(Color.FromArgb(245, 16, 20, 30)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(75, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(24),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            card.MouseLeftButtonDown += (s, e) => { e.Handled = true; };

            var sp = new StackPanel();
            sp.Children.Add(UiFactory.MakeText(tile.Name, 20, Colors.White, FontWeights.SemiBold));
            var sub = UiFactory.MakeText(tile.Category + " · " + (tile.IsDock ? "Di Dock Utama" : "Di Grid Aplikasi"), 12, Colors.White, FontWeights.Normal, 0.58);
            sub.Margin = new Thickness(0, 3, 0, 16);
            sp.Children.Add(sub);

            AddPopupMenuItem(sp, "\uE768", "Buka Aplikasi", tile.Target, () =>
            {
                ClosePopups();
                LaunchFocusedTile();
            });
            AddPopupMenuItem(sp, "\uE718", tile.IsDock ? "Pindahkan ke Grid Aplikasi" : "Pasang di Dock Utama", "Ubah posisi pintasan favorit", () =>
            {
                ClosePopups();
                tile.IsDock = !tile.IsDock;
                NormalizeSortOrders();
                StorageService.SaveConfig(_config);
                ApplyThemeAndRebuild(false);
                if (_showToast != null) _showToast(tile.Name + (tile.IsDock ? " ditambahkan ke Dock." : " dipindahkan ke Grid."));
            });
            AddPopupMenuItem(sp, "\uE72B", "Geser ke Kiri / Awal", "Naikkan urutan tampilan aplikasi", () =>
            {
                ClosePopups();
                MoveTileOrder(tile, -1);
            });
            AddPopupMenuItem(sp, "\uE72A", "Geser ke Kanan / Akhir", "Turunkan urutan tampilan aplikasi", () =>
            {
                ClosePopups();
                MoveTileOrder(tile, 1);
            });
            AddPopupMenuItem(sp, "\uED1A", "Sembunyikan dari Home", "Dapat ditampilkan kembali di Perpustakaan Aplikasi", () =>
            {
                ClosePopups();
                tile.IsHidden = true;
                StorageService.SaveConfig(_config);
                ApplyThemeAndRebuild(false);
                if (_showToast != null) _showToast(tile.Name + " disembunyikan.");
            });

            if (!(tile.TargetType == "internal" && tile.Target == "adb-manager"))
            {
                AddPopupMenuItem(sp, "\uE74D", "Hapus Aplikasi", "Hapus pintasan ini dari launcher", () =>
                {
                    ClosePopups();
                    _config.Apps.Remove(tile);
                    NormalizeSortOrders();
                    StorageService.SaveConfig(_config);
                    ApplyThemeAndRebuild(false);
                    if (_showToast != null) _showToast(tile.Name + " dihapus.");
                });
            }

            var closeBtn = UiFactory.MakeActionButton("Batal", "", Color.FromArgb(60, 255, 255, 255), Color.FromArgb(95, 255, 255, 255), Colors.White, ClosePopups, 36);
            closeBtn.Margin = new Thickness(0, 12, 0, 0);
            sp.Children.Add(closeBtn);

            card.Child = sp;
            _contextPopupBackdrop.Child = card;
            _contextPopupBackdrop.Visibility = Visibility.Visible;
        }

        private void AddPopupMenuItem(StackPanel parent, string glyph, string title, string desc, Action onClick)
        {
            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var ic = UiFactory.MakeIcon(glyph, 16, Colors.White, 0.88);
            Grid.SetColumn(ic, 0);
            row.Children.Add(ic);

            var txt = new StackPanel();
            txt.Children.Add(UiFactory.MakeText(title, 13.5, Colors.White, FontWeights.Medium, 0.96));
            if (!string.IsNullOrEmpty(desc))
                txt.Children.Add(UiFactory.MakeText(desc, 11.2, Colors.White, FontWeights.Normal, 0.52));
            Grid.SetColumn(txt, 1);
            row.Children.Add(txt);

            var item = new Border
            {
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10, 10, 12, 10),
                Background = new SolidColorBrush(Color.FromArgb(18, 255, 255, 255)),
                Margin = new Thickness(0, 0, 0, 8),
                Cursor = Cursors.Hand,
                Child = row
            };
            item.MouseEnter += (s, e) => { item.Background = new SolidColorBrush(Color.FromArgb(52, 255, 255, 255)); };
            item.MouseLeave += (s, e) => { item.Background = new SolidColorBrush(Color.FromArgb(18, 255, 255, 255)); };
            item.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (onClick != null) onClick(); };
            parent.Children.Add(item);
        }

        private void NormalizeSortOrders()
        {
            var ordered = _config.Apps.OrderBy(a => a.SortOrder).ToList();
            for (int i = 0; i < ordered.Count; i++) ordered[i].SortOrder = i;
        }

        private void MoveTileOrder(AppTile tile, int direction)
        {
            var list = _config.Apps.Where(a => !a.IsHidden && a.IsDock == tile.IsDock).OrderBy(a => a.SortOrder).ToList();
            int idx = list.IndexOf(tile);
            int targetIdx = idx + direction;
            if (idx < 0 || targetIdx < 0 || targetIdx >= list.Count) return;

            var other = list[targetIdx];
            int temp = tile.SortOrder;
            tile.SortOrder = other.SortOrder;
            other.SortOrder = temp;

            NormalizeSortOrders();
            StorageService.SaveConfig(_config);
            ApplyThemeAndRebuild(false);
        }
    }
}
