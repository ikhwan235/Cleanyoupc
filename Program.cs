using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace CleanYourTVDesktop
{
    public class MainWindow : Window
    {
        private readonly AppConfig _config;
        private readonly AdbService _adb;
        private readonly Grid _root;
        private readonly LauncherView _launcherView;
        private readonly AdbManagerView _adbView;
        private readonly DigitalTvView _digitalTvView;
        private readonly EmbeddedWebView _embeddedWeb;
        private readonly PhoneRemoteServer _phoneRemote;
        private readonly ClockScreensaverOverlay _screensaver;
        private readonly SettingsOverlay _settingsOverlay;
        private readonly AppLibraryOverlay _libraryOverlay;
        private readonly Border _toastBorder;
        private readonly TextBlock _toastText;
        private readonly DispatcherTimer _toastTimer;
        private readonly DispatcherTimer _idleTimer;

        private DateTime _lastActivity = DateTime.Now;
        private bool _isFullscreen = false;
        private WindowState _prevState = WindowState.Maximized;
        private WindowStyle _prevStyle = WindowStyle.SingleBorderWindow;

        public MainWindow()
        {
            _config = StorageService.LoadConfig();
            SoundEffects.Enabled = _config.SoundEffectsEnabled;
            _adb = new AdbService();

            Title = "CleanYourTV Desktop — TV Launcher & ADB Manager";
            Width = 1280;
            Height = 760;
            MinWidth = 960;
            MinHeight = 620;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowState = WindowState.Maximized;
            Background = Brushes.Black;
            UseLayoutRounding = true;

            _root = new Grid();

            _digitalTvView = new DigitalTvView(
                BackFromDigitalTv,
                ToggleFullscreen,
                ShowToast);

            _embeddedWeb = new EmbeddedWebView(
                BackFromWebAndStop,
                BackFromWebKeepPlaying,
                ToggleFullscreen,
                ShowToast);

            _launcherView = new LauncherView(
                _config,
                _adb,
                OpenAdbManager,
                OpenDigitalTv,
                OpenEmbeddedWebApp,
                ResumeBackgroundWebApp,
                ToggleFullscreen,
                ShowToast,
                StartScreensaver,
                OpenSettings,
                OpenLibrary,
                OpenPhoneRemotePopup);

            _phoneRemote = new PhoneRemoteServer(HandleRemoteCommand, GetRemoteStateJson, GetRemoteAppsJson);
            _phoneRemote.Start(8765);

            _adbView = new AdbManagerView(
                _config,
                _adb,
                BackToLauncher,
                (connected, label) => _launcherView.SetTvConnectionState(connected, label),
                () => _launcherView.ApplyThemeAndRebuild(true),
                ShowToast);
            _adbView.Visibility = Visibility.Collapsed;

            _settingsOverlay = new SettingsOverlay(
                _config,
                () => _launcherView.ApplyThemeAndRebuild(true),
                () => _launcherView.Focus(),
                ToggleFullscreen,
                OpenAdbManager);

            _libraryOverlay = new AppLibraryOverlay(
                _config,
                () => _launcherView.ApplyThemeAndRebuild(false),
                () => _launcherView.Focus(),
                ShowToast);

            _screensaver = new ClockScreensaverOverlay(() =>
            {
                _lastActivity = DateTime.Now;
                _launcherView.Focus();
            });

            // Floating toast banner
            _toastText = UiFactory.MakeText("", 13, Colors.White, FontWeights.Medium);
            _toastBorder = new Border
            {
                CornerRadius = new CornerRadius(14),
                Background = new SolidColorBrush(Color.FromArgb(232, 18, 24, 36)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(80, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(18, 10, 18, 10),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 32),
                Opacity = 0,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false,
                Child = _toastText
            };

            _root.Children.Add(_launcherView);
            _root.Children.Add(_adbView);
            _root.Children.Add(_digitalTvView);
            _root.Children.Add(_embeddedWeb);
            _root.Children.Add(_settingsOverlay);
            _root.Children.Add(_libraryOverlay);
            _root.Children.Add(_screensaver);
            _root.Children.Add(_toastBorder);
            Content = _root;

            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.8) };
            _toastTimer.Tick += (s, e) =>
            {
                _toastTimer.Stop();
                _toastBorder.Visibility = Visibility.Collapsed;
            };

            _idleTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
            _idleTimer.Tick += (s, e) =>
            {
                if (_config.ScreensaverMinutes > 0 &&
                    _adbView.Visibility != Visibility.Visible &&
                    _digitalTvView.Visibility != Visibility.Visible &&
                    _embeddedWeb.Visibility != Visibility.Visible &&
                    _screensaver.Visibility != Visibility.Visible &&
                    _settingsOverlay.Visibility != Visibility.Visible &&
                    _libraryOverlay.Visibility != Visibility.Visible)
                {
                    if ((DateTime.Now - _lastActivity).TotalMinutes >= _config.ScreensaverMinutes)
                    {
                        StartScreensaver();
                    }
                }
            };
            _idleTimer.Start();

            PreviewKeyDown += OnPreviewKeyDown;
            PreviewMouseMove += (s, e) => { _lastActivity = DateTime.Now; };
            PreviewMouseDown += (s, e) => { _lastActivity = DateTime.Now; };

            Loaded += (s, e) =>
            {
                if (_config.StartFullscreen) SetFullscreen(true);
                _launcherView.Focus();
            };
            Closed += (s, e) =>
            {
                try { _phoneRemote.Stop(); } catch { }
            };
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            _lastActivity = DateTime.Now;

            if (_screensaver.Visibility == Visibility.Visible)
            {
                _screensaver.Dismiss();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.F11)
            {
                ToggleFullscreen();
                e.Handled = true;
                return;
            }

            if (_settingsOverlay.Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Escape) { _settingsOverlay.Hide(); e.Handled = true; }
                return;
            }

            if (_libraryOverlay.Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Escape) { _libraryOverlay.Hide(); e.Handled = true; }
                return;
            }

            if (_adbView.Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Escape) { BackToLauncher(); e.Handled = true; }
                return;
            }

            if (_digitalTvView.Visibility == Visibility.Visible)
            {
                if (_digitalTvView.HandleKeyDown(e.Key)) { e.Handled = true; }
                return;
            }

            if (_embeddedWeb.Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Escape) { BackFromWebAndStop(); e.Handled = true; }
                return;
            }

            // Don't hijack key if user is typing in a TextBox
            if (Keyboard.FocusedElement is TextBox) return;

            if (_launcherView.HandleKeyDown(e.Key))
            {
                e.Handled = true;
            }
        }

        private void OpenAdbManager()
        {
            _launcherView.Visibility = Visibility.Collapsed;
            _embeddedWeb.Visibility = Visibility.Collapsed;
            _digitalTvView.Visibility = Visibility.Collapsed;
            _adbView.Visibility = Visibility.Visible;
        }

        private void OpenDigitalTv()
        {
            _launcherView.Visibility = Visibility.Collapsed;
            _adbView.Visibility = Visibility.Collapsed;
            _embeddedWeb.Visibility = Visibility.Collapsed;
            _digitalTvView.Open();
        }

        private void BackFromDigitalTv()
        {
            _digitalTvView.Visibility = Visibility.Collapsed;
            _launcherView.Visibility = Visibility.Visible;
            _launcherView.Focus();
        }

        private void OpenEmbeddedWebApp(AppTile tile)
        {
            _launcherView.Visibility = Visibility.Collapsed;
            _adbView.Visibility = Visibility.Collapsed;
            _digitalTvView.Visibility = Visibility.Collapsed;
            _launcherView.SetNowPlayingBadge(false, "");
            _embeddedWeb.OpenTile(tile);
        }

        private void ResumeBackgroundWebApp()
        {
            if (!_embeddedWeb.IsAliveInBackground) return;
            _launcherView.Visibility = Visibility.Collapsed;
            _adbView.Visibility = Visibility.Collapsed;
            _launcherView.SetNowPlayingBadge(false, "");
            _embeddedWeb.ResumeBackgroundApp();
        }

        private void BackFromWebAndStop()
        {
            _launcherView.SetNowPlayingBadge(false, "");
            _embeddedWeb.Visibility = Visibility.Collapsed;
            _launcherView.Visibility = Visibility.Visible;
            _launcherView.Focus();
        }

        private void BackFromWebKeepPlaying()
        {
            string title = _embeddedWeb.CurrentTile != null ? _embeddedWeb.CurrentTile.Name : "Media";
            _launcherView.SetNowPlayingBadge(true, title);
            _launcherView.Visibility = Visibility.Visible;
            _launcherView.Focus();
            ShowToast(title + " tetap berjalan di latar belakang.");
        }

        private void BackToLauncher()
        {
            _adbView.Visibility = Visibility.Collapsed;
            _launcherView.Visibility = Visibility.Visible;
            _launcherView.Focus();
        }

        private void OpenSettings()
        {
            SoundEffects.PlaySelect();
            // Prevent WebView2 HWND airspace from hiding WPF overlay
            if (_embeddedWeb.Visibility == Visibility.Visible) _embeddedWeb.HideKeepPlaying();
            if (_digitalTvView.Visibility == Visibility.Visible) _digitalTvView.CloseAndStop();
            _launcherView.Visibility = Visibility.Visible;
            _settingsOverlay.Show();
        }

        private void OpenLibrary()
        {
            SoundEffects.PlaySelect();
            if (_embeddedWeb.Visibility == Visibility.Visible) _embeddedWeb.HideKeepPlaying();
            if (_digitalTvView.Visibility == Visibility.Visible) _digitalTvView.CloseAndStop();
            _launcherView.Visibility = Visibility.Visible;
            _libraryOverlay.Show();
        }

        private void StartScreensaver()
        {
            SoundEffects.PlayBack();
            if (_embeddedWeb.Visibility == Visibility.Visible) _embeddedWeb.HideKeepPlaying();
            if (_digitalTvView.Visibility == Visibility.Visible) _digitalTvView.CloseAndStop();
            _launcherView.Visibility = Visibility.Visible;
            _screensaver.Show();
        }

        private void ToggleFullscreen()
        {
            SetFullscreen(!_isFullscreen);
        }

        private void SetFullscreen(bool fullscreen)
        {
            if (fullscreen == _isFullscreen) return;
            _isFullscreen = fullscreen;
            if (fullscreen)
            {
                _prevStyle = WindowStyle;
                _prevState = WindowState;
                WindowStyle = WindowStyle.None;
                WindowState = WindowState.Maximized;
                ShowToast("Mode Layar Penuh Aktif (tekan F11 untuk keluar)");
            }
            else
            {
                WindowStyle = _prevStyle == WindowStyle.None ? WindowStyle.SingleBorderWindow : _prevStyle;
                WindowState = _prevState;
                ShowToast("Keluar dari Mode Layar Penuh");
            }
        }

        private void OpenPhoneRemotePopup()
        {
            BackToLauncherViewOnly();
            _launcherView.ShowPhoneRemotePopup(_phoneRemote);
        }

        private void BackToLauncherViewOnly()
        {
            _adbView.Visibility = Visibility.Collapsed;
            _settingsOverlay.Visibility = Visibility.Collapsed;
            _libraryOverlay.Visibility = Visibility.Collapsed;
            _screensaver.Visibility = Visibility.Collapsed;
            _launcherView.Visibility = Visibility.Visible;
            _launcherView.Focus();
        }

        private string GetRemoteStateJson()
        {
            string label = "Beranda";
            try
            {
                Dispatcher.Invoke(() =>
                {
                    if (_screensaver.Visibility == Visibility.Visible) label = "Screensaver";
                    else if (_digitalTvView.Visibility == Visibility.Visible) label = "TV Digital";
                    else if (_embeddedWeb.Visibility == Visibility.Visible && _embeddedWeb.CurrentTile != null) label = _embeddedWeb.CurrentTile.Name;
                    else if (_adbView.Visibility == Visibility.Visible) label = "ADB Manager";
                    else if (_settingsOverlay.Visibility == Visibility.Visible) label = "Pengaturan";
                    else label = "Beranda";
                });
            }
            catch { }
            return "{\"label\":\"" + label.Replace("\"", "\\\"") + "\"}";
        }

        private string GetRemoteAppsJson()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("[");
            bool first = true;
            foreach (var app in _config.Apps)
            {
                if (app == null || app.IsHidden) continue;
                if (!first) sb.Append(",");
                first = false;
                string name = (app.Name ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
                string accent = (app.AccentHex ?? "#0EA5E9").Replace("\"", "");
                string badge = (app.BadgeText ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
                sb.Append("{\"name\":\"").Append(name).Append("\",\"accent\":\"").Append(accent).Append("\",\"badge\":\"").Append(badge).Append("\"}");
            }
            sb.Append("]");
            return sb.ToString();
        }

        private void HandleRemoteCommand(string action, string value)
        {
            // Volume keys always control Windows system volume immediately
            if (action == "vol_up" || action == "vol_down" || action == "next" || action == "prev")
            {
                PhoneRemoteServer.HandleSystemMediaKey(action);
                return;
            }
            if (action == "mouse_move" || action == "mouse_click" || action == "mouse_rclick")
            {
                PhoneRemoteServer.HandleMouseCommand(action, value);
                return;
            }

            Dispatcher.Invoke(() =>
            {
                _lastActivity = DateTime.Now;
                if (_screensaver.Visibility == Visibility.Visible && action != "screensaver")
                {
                    _screensaver.Dismiss();
                }

                // Smart media routing: control WebView2 / Digital TV <video> directly when open!
                if (action == "play" || action == "pause" || action == "play_pause" || action == "mute")
                {
                    if (_digitalTvView.Visibility == Visibility.Visible)
                    {
                        _digitalTvView.ExecuteMediaCommand(action);
                        return;
                    }
                    if (_embeddedWeb.Visibility == Visibility.Visible)
                    {
                        _embeddedWeb.ExecuteMediaCommand(action);
                        return;
                    }
                    PhoneRemoteServer.HandleSystemMediaKey(action == "mute" ? "mute" : "play_pause");
                    return;
                }

                switch (action)
                {
                    case "fullscreen":
                        SoundEffects.PlaySelect();
                        ToggleFullscreen();
                        return;
                    case "screensaver":
                        if (_screensaver.Visibility == Visibility.Visible) { SoundEffects.PlayMove(); _screensaver.Dismiss(); }
                        else StartScreensaver();
                        return;
                    case "settings":
                        Activate();
                        OpenSettings();
                        return;
                    case "adb":
                        Activate();
                        SoundEffects.PlaySelect();
                        OpenAdbManager();
                        return;
                    case "home":
                        Activate();
                        SoundEffects.PlayBack();
                        if (_digitalTvView.Visibility == Visibility.Visible) _digitalTvView.CloseAndStop();
                        else if (_embeddedWeb.Visibility == Visibility.Visible) _embeddedWeb.CloseAndStop();
                        else BackToLauncherViewOnly();
                        return;
                    case "launch":
                        Activate();
                        _settingsOverlay.Visibility = Visibility.Collapsed;
                        _libraryOverlay.Visibility = Visibility.Collapsed;
                        _screensaver.Visibility = Visibility.Collapsed;
                        _adbView.Visibility = Visibility.Collapsed;
                        _launcherView.LaunchTileByKeyword(value);
                        return;
                    case "text":
                        if (!string.IsNullOrEmpty(value))
                        {
                            SoundEffects.PlaySelect();
                            if (_embeddedWeb.Visibility == Visibility.Visible)
                            {
                                _embeddedWeb.InsertWebText(value);
                            }
                            else
                            {
                                try
                                {
                                    Clipboard.SetText(value);
                                    System.Windows.Forms.SendKeys.SendWait("^v");
                                }
                                catch { }
                            }
                        }
                        return;
                }

                // Directional & action keys routed cleanly to active view / overlay
                Key key = Key.None;
                if (action == "up") key = Key.Up;
                else if (action == "down") key = Key.Down;
                else if (action == "left") key = Key.Left;
                else if (action == "right") key = Key.Right;
                else if (action == "ok") key = Key.Enter;
                else if (action == "back") key = Key.Escape;
                else if (action == "menu") key = Key.M;

                if (key == Key.None) return;

                if (_settingsOverlay.Visibility == Visibility.Visible)
                {
                    if (key == Key.Escape) { SoundEffects.PlayBack(); _settingsOverlay.Hide(); }
                }
                else if (_libraryOverlay.Visibility == Visibility.Visible)
                {
                    if (key == Key.Escape) { SoundEffects.PlayBack(); _libraryOverlay.Hide(); }
                }
                else if (_digitalTvView.Visibility == Visibility.Visible)
                {
                    _digitalTvView.HandleKeyDown(key);
                }
                else if (_embeddedWeb.Visibility == Visibility.Visible)
                {
                    if (key == Key.Escape)
                    {
                        SoundEffects.PlayBack();
                        BackFromWebAndStop();
                    }
                    else
                    {
                        SoundEffects.PlayMove();
                        _embeddedWeb.SendWebKey(action);
                    }
                }
                else if (_adbView.Visibility == Visibility.Visible)
                {
                    if (key == Key.Escape) { SoundEffects.PlayBack(); BackToLauncher(); }
                }
                else
                {
                    _launcherView.HandleKeyDown(key);
                }
            });
        }

        private void ShowToast(string message)
        {
            _toastText.Text = message;
            _toastBorder.Opacity = 1;
            _toastBorder.Visibility = Visibility.Visible;
            _toastTimer.Stop();
            _toastTimer.Start();
        }
    }

    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            var app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            UiFactory.ApplyDarkWindowResources(app);
            var win = new MainWindow();
            app.Run(win);
        }
    }
}
