using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace CleanYourTVDesktop
{
    public class EmbeddedWebView : Grid
    {
        private readonly Action _onReturnHome;
        private readonly Action _onHideKeepPlaying;
        private readonly Action _onToggleFullscreen;
        private readonly Action<string> _showToast;

        private Border _topBar;
        private Ellipse _appDot;
        private TextBlock _appTitle;
        private TextBlock _urlText;
        private TextBlock _loadingText;
        private Grid _browserHost;
        private Border _loadingOverlay;

        private WebView2 _webView;
        private CoreWebView2Environment _env;
        private bool _initialized = false;
        private bool _initializing = false;
        private string _defaultUserAgent = "";
        private AppTile _currentTile;
        private bool _isPlayingInBackground = false;
        private string _pendingUrl;

        public AppTile CurrentTile { get { return _currentTile; } }
        public bool IsAliveInBackground { get { return _isPlayingInBackground && _currentTile != null; } }

        public EmbeddedWebView(
            Action onReturnHome,
            Action onHideKeepPlaying,
            Action onToggleFullscreen,
            Action<string> showToast)
        {
            _onReturnHome = onReturnHome;
            _onHideKeepPlaying = onHideKeepPlaying;
            _onToggleFullscreen = onToggleFullscreen;
            _showToast = showToast;

            Background = Brushes.Black;
            Visibility = Visibility.Collapsed;

            RowDefinitions.Add(new RowDefinition { Height = new GridLength(46) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            BuildTopBar();

            _browserHost = new Grid { Background = Brushes.Black };
            Grid.SetRow(_browserHost, 1);
            Children.Add(_browserHost);

            _loadingOverlay = new Border
            {
                Background = SystemHelper.BrushFromHex("#070A12", 0.96),
                Visibility = Visibility.Collapsed
            };
            var loadStack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var ic = UiFactory.MakeIcon("\uE7F4", 44, SystemHelper.ParseHexColor("#38BDF8", Colors.DeepSkyBlue), 0.9);
            ic.HorizontalAlignment = HorizontalAlignment.Center;
            loadStack.Children.Add(ic);
            _loadingText = UiFactory.MakeText("Memuat aplikasi...", 16, Colors.White, FontWeights.Medium, 0.9);
            _loadingText.HorizontalAlignment = HorizontalAlignment.Center;
            _loadingText.Margin = new Thickness(0, 14, 0, 0);
            loadStack.Children.Add(_loadingText);
            var hint = UiFactory.MakeText("Berjalan langsung di dalam CleanYourTV Desktop (DRM & login tersimpan otomatis)", 11.5, Colors.White, FontWeights.Normal, 0.48);
            hint.HorizontalAlignment = HorizontalAlignment.Center;
            hint.Margin = new Thickness(0, 6, 0, 0);
            loadStack.Children.Add(hint);
            _loadingOverlay.Child = loadStack;
            Grid.SetRow(_loadingOverlay, 1);
            Children.Add(_loadingOverlay);
        }

        private void BuildTopBar()
        {
            _topBar = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(245, 11, 14, 22)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(38, 255, 255, 255)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(12, 0, 12, 0)
            };

            var dock = new DockPanel { LastChildFill = true };

            // Left controls
            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var homeBtn = UiFactory.MakeGlassPillButton("\uE80F", "Beranda", (s, e) => CloseAndStop(), 31);
            homeBtn.Margin = new Thickness(0, 0, 8, 0);
            left.Children.Add(homeBtn);

            left.Children.Add(MakeMiniIconBtn("\uE72B", "Kembali (Alt+Left)", () =>
            {
                if (_webView != null && _webView.CoreWebView2 != null && _webView.CoreWebView2.CanGoBack)
                    _webView.CoreWebView2.GoBack();
            }));
            left.Children.Add(MakeMiniIconBtn("\uE72A", "Maju (Alt+Right)", () =>
            {
                if (_webView != null && _webView.CoreWebView2 != null && _webView.CoreWebView2.CanGoForward)
                    _webView.CoreWebView2.GoForward();
            }));
            left.Children.Add(MakeMiniIconBtn("\uE72C", "Muat Ulang", () =>
            {
                if (_webView != null && _webView.CoreWebView2 != null)
                    _webView.CoreWebView2.Reload();
            }));

            DockPanel.SetDock(left, Dock.Left);
            dock.Children.Add(left);

            // Right controls
            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var bgBtn = UiFactory.MakeGlassPillButton("\uE8D6", "Putar di Latar", (s, e) => HideKeepPlaying(), 31);
            bgBtn.ToolTip = "Kembali ke Beranda tanpa menghentikan audio (cocok untuk Spotify / Musik)";
            bgBtn.Margin = new Thickness(0, 0, 8, 0);
            right.Children.Add(bgBtn);

            var fsBtn = MakeMiniIconBtn("\uE740", "Layar Penuh (F11)", () =>
            {
                if (_onToggleFullscreen != null) _onToggleFullscreen();
            });
            right.Children.Add(fsBtn);

            DockPanel.SetDock(right, Dock.Right);
            dock.Children.Add(right);

            // Center title + URL
            var center = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(14, 0, 14, 0)
            };
            _appDot = new Ellipse
            {
                Width = 9,
                Height = 9,
                Fill = Brushes.DeepSkyBlue,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 9, 0)
            };
            _appTitle = UiFactory.MakeText("Aplikasi TV", 13, Colors.White, FontWeights.SemiBold, 0.96);
            _appTitle.VerticalAlignment = VerticalAlignment.Center;
            _urlText = UiFactory.MakeText("", 11.5, Colors.White, FontWeights.Normal, 0.42);
            _urlText.VerticalAlignment = VerticalAlignment.Center;
            _urlText.Margin = new Thickness(10, 0, 0, 0);

            center.Children.Add(_appDot);
            center.Children.Add(_appTitle);
            center.Children.Add(_urlText);
            dock.Children.Add(center);

            _topBar.Child = dock;
            Grid.SetRow(_topBar, 0);
            Children.Add(_topBar);
        }

        private Border MakeMiniIconBtn(string glyph, string tooltip, Action onClick)
        {
            var b = new Border
            {
                Width = 31,
                Height = 31,
                CornerRadius = new CornerRadius(15.5),
                Background = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 6, 0),
                Cursor = Cursors.Hand,
                ToolTip = tooltip,
                Child = UiFactory.MakeIcon(glyph, 12.5, Colors.White, 0.92)
            };
            b.MouseEnter += (s, e) => { b.Background = new SolidColorBrush(Color.FromArgb(72, 255, 255, 255)); };
            b.MouseLeave += (s, e) => { b.Background = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)); };
            b.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (onClick != null) onClick(); };
            return b;
        }

        public void OpenTile(AppTile tile)
        {
            if (tile == null) return;
            bool sameTile = (_currentTile != null && _currentTile.Id == tile.Id && _initialized && _isPlayingInBackground);
            _currentTile = tile;
            _isPlayingInBackground = false;

            Color accent = SystemHelper.ParseHexColor(tile.AccentHex, Colors.DeepSkyBlue);
            _appDot.Fill = new SolidColorBrush(accent);
            _appTitle.Text = tile.Name;
            _urlText.Text = tile.Target;
            Visibility = Visibility.Visible;

            if (sameTile)
            {
                _loadingOverlay.Visibility = Visibility.Collapsed;
                if (_webView != null) _webView.Focus();
                return;
            }

            _loadingText.Text = "Membuka " + tile.Name + "...";
            _loadingOverlay.Visibility = Visibility.Visible;
            _pendingUrl = tile.Target;

            EnsureAndNavigateAsync(tile.Target);
        }

        public void ResumeBackgroundApp()
        {
            if (_currentTile == null) return;
            _isPlayingInBackground = false;
            Visibility = Visibility.Visible;
            if (_webView != null) _webView.Focus();
        }

        public void CloseAndStop()
        {
            _isPlayingInBackground = false;
            _currentTile = null;
            _pendingUrl = null;
            if (_webView != null && _webView.CoreWebView2 != null)
            {
                try { _webView.CoreWebView2.Navigate("about:blank"); } catch { }
            }
            _loadingOverlay.Visibility = Visibility.Collapsed;
            _topBar.Visibility = Visibility.Visible;
            RowDefinitions[0].Height = new GridLength(46);
            Visibility = Visibility.Collapsed;
            if (_onReturnHome != null) _onReturnHome();
        }

        public void HideKeepPlaying()
        {
            _isPlayingInBackground = (_currentTile != null);
            Visibility = Visibility.Collapsed;
            if (_onHideKeepPlaying != null) _onHideKeepPlaying();
        }

        public void ExecuteMediaCommand(string cmd)
        {
            if (_webView == null || _webView.CoreWebView2 == null) return;
            try
            {
                string js = "";
                if (cmd == "play")
                {
                    js = "(function(){var ms=document.querySelectorAll('video,audio');if(ms.length){ms.forEach(m=>{try{m.play();}catch(e){}});return 'ok';}var b=document.querySelector('[data-testid=\"control-button-playpause\"],[aria-label=\"Play\"],[title=\"Play\"]');if(b)b.click();})();";
                }
                else if (cmd == "pause")
                {
                    js = "(function(){var ms=document.querySelectorAll('video,audio');if(ms.length){ms.forEach(m=>{try{m.pause();}catch(e){}});return 'ok';}var b=document.querySelector('[data-testid=\"control-button-playpause\"],[aria-label=\"Pause\"],[title=\"Pause\"]');if(b)b.click();})();";
                }
                else if (cmd == "play_pause")
                {
                    js = "(function(){var ms=document.querySelectorAll('video,audio');if(ms.length){var m=ms[0];if(m.paused)m.play();else m.pause();return 'ok';}var b=document.querySelector('[data-testid=\"control-button-playpause\"]');if(b)b.click();})();";
                }
                else if (cmd == "mute")
                {
                    _webView.CoreWebView2.IsMuted = !_webView.CoreWebView2.IsMuted;
                    return;
                }
                if (!string.IsNullOrEmpty(js)) _webView.CoreWebView2.ExecuteScriptAsync(js);
            }
            catch { }
        }

        public void SendWebKey(string direction)
        {
            if (_webView == null || _webView.CoreWebView2 == null) return;
            try
            {
                _webView.Focus();
                string key = "Enter"; int code = 13;
                if (direction == "up") { key = "ArrowUp"; code = 38; }
                else if (direction == "down") { key = "ArrowDown"; code = 40; }
                else if (direction == "left") { key = "ArrowLeft"; code = 37; }
                else if (direction == "right") { key = "ArrowRight"; code = 39; }
                else if (direction == "ok") { key = "Enter"; code = 13; }

                string js = "(function(){var t=document.activeElement||document.body;" +
                            "var o={key:'" + key + "',code:'" + key + "',keyCode:" + code + ",which:" + code + ",bubbles:true,cancelable:true};" +
                            "t.dispatchEvent(new KeyboardEvent('keydown',o));" +
                            "t.dispatchEvent(new KeyboardEvent('keyup',o));" +
                            (direction == "ok" ? "if(t && t.click && t!==document.body && t.tagName!=='INPUT'){try{t.click();}catch(e){}}" : "") +
                            "})();";
                _webView.CoreWebView2.ExecuteScriptAsync(js);
            }
            catch { }
        }

        public void InsertWebText(string text)
        {
            if (_webView == null || _webView.CoreWebView2 == null || string.IsNullOrEmpty(text)) return;
            try
            {
                _webView.Focus();
                string esc = text.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\r", "").Replace("\n", " ");
                string js = "(function(){var el=document.activeElement;" +
                            "if(!el || (el.tagName!=='INPUT' && el.tagName!=='TEXTAREA' && !el.isContentEditable)){" +
                            "  el=document.querySelector('input[type=\"search\"],input[type=\"text\"],input[placeholder*=\"Search\"],input[placeholder*=\"Cari\"],input');" +
                            "  if(el) el.focus();" +
                            "}" +
                            "if(el){" +
                            "  if(el.tagName==='INPUT' || el.tagName==='TEXTAREA'){" +
                            "    var setter=Object.getOwnPropertyDescriptor(window.HTMLInputElement.prototype,'value');" +
                            "    if(setter && el.tagName==='INPUT'){setter.set.call(el,'" + esc + "');}else{el.value='" + esc + "';}" +
                            "    el.dispatchEvent(new Event('input',{bubbles:true}));" +
                            "    el.dispatchEvent(new Event('change',{bubbles:true}));" +
                            "  } else if(el.isContentEditable){ el.innerText='" + esc + "'; }" +
                            "}" +
                            "})();";
                _webView.CoreWebView2.ExecuteScriptAsync(js);
            }
            catch { }
        }

        private async void EnsureAndNavigateAsync(string url)
        {
            if (!_initialized)
            {
                if (_initializing) return;
                _initializing = true;
                try
                {
                    string userData = System.IO.Path.Combine(StorageService.AppDataDir, "WebView2Data");
                    Directory.CreateDirectory(userData);

                    // Clean Evergreen flags: let built-in WidevineCdm + PlayReady DRM load properly!
                    // (Invalid --enable-features=Widevine flag removed; enable autoplay & disable automation detection.)
                    var options = new CoreWebView2EnvironmentOptions(
                        "--autoplay-policy=no-user-gesture-required --disable-blink-features=AutomationControlled");
                    _env = await CoreWebView2Environment.CreateAsync(null, userData, options);

                    _webView = new WebView2
                    {
                        DefaultBackgroundColor = System.Drawing.Color.Black
                    };
                    _browserHost.Children.Clear();
                    _browserHost.Children.Add(_webView);

                    await _webView.EnsureCoreWebView2Async(_env);
                    _defaultUserAgent = _webView.CoreWebView2.Settings.UserAgent ?? "";
                    ConfigureCoreWebView(_webView.CoreWebView2);
                    _initialized = true;
                }
                catch (Exception ex)
                {
                    _initializing = false;
                    _loadingOverlay.Visibility = Visibility.Collapsed;
                    if (_showToast != null) _showToast("Gagal memuat WebView2: " + ex.Message);
                    return;
                }
                _initializing = false;
            }

            try
            {
                string target = !string.IsNullOrEmpty(_pendingUrl) ? _pendingUrl : url;

                // Ensure sound is unmuted
                try { _webView.CoreWebView2.IsMuted = false; } catch { }

                // Give YouTube TV a Smart TV UA; for Spotify / Netflix / all other sites restore the REAL Edge UA!
                if (target.IndexOf("youtube.com/tv", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _webView.CoreWebView2.Settings.UserAgent =
                        "Mozilla/5.0 (SMART-TV; LINUX; Tizen 6.5) AppleWebKit/537.36 (KHTML, like Gecko) 85.0.4183.93/6.5 TV Safari/537.36";
                }
                else if (!string.IsNullOrEmpty(_defaultUserAgent))
                {
                    _webView.CoreWebView2.Settings.UserAgent = _defaultUserAgent;
                }

                _webView.CoreWebView2.Navigate(target);
                _webView.Focus();
            }
            catch (Exception ex)
            {
                _loadingOverlay.Visibility = Visibility.Collapsed;
                if (_showToast != null) _showToast("Gagal membuka halaman: " + ex.Message);
            }
        }

        private void ConfigureCoreWebView(CoreWebView2 core)
        {
            core.Settings.AreDefaultContextMenusEnabled = true;
            core.Settings.AreDevToolsEnabled = true;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = true;
            core.Settings.IsScriptEnabled = true;
            core.Settings.IsWebMessageEnabled = true;
            core.Settings.AreBrowserAcceleratorKeysEnabled = true;

            // Allow media, autoplay, notifications & protected content permissions inside trusted streaming apps
            core.PermissionRequested += (s, e) =>
            {
                e.State = CoreWebView2PermissionState.Allow;
            };

            // Keep ALL links/popups INSIDE this app window — NEVER open external Chrome/Edge tabs!
            core.NewWindowRequested += (s, e) =>
            {
                e.Handled = true;
                try { core.Navigate(e.Uri); } catch { }
            };

            core.NavigationStarting += (s, e) =>
            {
                Dispatcher.Invoke(() =>
                {
                    if (!string.Equals(e.Uri, "about:blank", StringComparison.OrdinalIgnoreCase))
                        _urlText.Text = e.Uri;
                });
            };

            core.NavigationCompleted += (s, e) =>
            {
                Dispatcher.Invoke(() =>
                {
                    _loadingOverlay.Visibility = Visibility.Collapsed;
                });

                // Extra check for Spotify Web DRM diagnostic (prints clear toast if Widevine is blocked by Spotify)
                try
                {
                    if (core.Source != null && core.Source.IndexOf("spotify.com", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        core.ExecuteScriptAsync(
                            "(async function(){try{" +
                            "if(navigator.requestMediaKeySystemAccess){" +
                            "await navigator.requestMediaKeySystemAccess('com.widevine.alpha',[{initDataTypes:['cenc'],audioCapabilities:[{contentType:'audio/mp4; codecs=\"mp4a.40.2\"'}]}]);" +
                            "window.chrome.webview.postMessage('DRM_OK');" +
                            "}else{window.chrome.webview.postMessage('DRM_MISSING');}" +
                            "}catch(e){window.chrome.webview.postMessage('DRM_FAIL:'+e.message);}})();");
                    }
                }
                catch { }
            };

            core.WebMessageReceived += (s, e) =>
            {
                try
                {
                    string msg = e.TryGetWebMessageAsString();
                    if (msg != null && msg.StartsWith("DRM_FAIL:"))
                    {
                        Dispatcher.Invoke(() =>
                        {
                            if (_showToast != null)
                                _showToast("Widevine DRM Spotify diblokir di WebView2. Gunakan Spotify Desktop atau cek komponen Widevine.");
                        });
                    }
                }
                catch { }
            };

            core.ContainsFullScreenElementChanged += (s, e) =>
            {
                Dispatcher.Invoke(() =>
                {
                    bool fs = core.ContainsFullScreenElement;
                    _topBar.Visibility = fs ? Visibility.Collapsed : Visibility.Visible;
                    RowDefinitions[0].Height = new GridLength(fs ? 0 : 46);
                });
            };

            core.DocumentTitleChanged += (s, e) =>
            {
                Dispatcher.Invoke(() =>
                {
                    if (_currentTile != null && !string.IsNullOrWhiteSpace(core.DocumentTitle) && core.DocumentTitle != "about:blank")
                    {
                        _appTitle.Text = _currentTile.Name;
                    }
                });
            };
        }
    }
}
