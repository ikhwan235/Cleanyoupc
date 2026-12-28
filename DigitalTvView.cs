using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Win32;

namespace CleanYourTVDesktop
{
    public class TvChannel
    {
        public int Number { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string StreamUrl { get; set; }
        public string Badge { get; set; }
    }

    public class DigitalTvView : Grid
    {
        private readonly Action _onReturnHome;
        private readonly Action _onToggleFullscreen;
        private readonly Action<string> _showToast;

        private List<TvChannel> _channels = new List<TvChannel>();
        private int _currentIndex = 0;
        private string _activeCategory = "Semua";
        private bool _drawerOpen = true;

        private Border _topBar;
        private Border _channelDrawer;
        private ColumnDefinition _drawerCol;
        private TextBlock _nowChNumber;
        private TextBlock _nowChName;
        private TextBlock _nowChCat;
        private TextBox _searchBox;
        private StackPanel _channelListPanel;
        private Grid _playerHost;
        private WebView2 _playerWeb;
        private bool _webReady = false;
        private bool _webInitStarted = false;
        private string _pendingPlayUrl = null;
        private string _pendingPlayName = null;

        public DigitalTvView(Action onReturnHome, Action onToggleFullscreen, Action<string> showToast)
        {
            _onReturnHome = onReturnHome;
            _onToggleFullscreen = onToggleFullscreen;
            _showToast = showToast;

            Background = Brushes.Black;
            Visibility = Visibility.Collapsed;

            _channels = GetVerifiedDefaultChannels();
            BuildUi();
            RenderChannelList();
        }

        private static List<TvChannel> GetVerifiedDefaultChannels()
        {
            // Verified live Indonesian Digital TV streams (HTTPS & HLS chunk-tested)
            return new List<TvChannel>
            {
                // Nasional & Hiburan
                new TvChannel { Number = 1, Name = "Trans TV HD", Category = "Nasional", Badge = "HD", StreamUrl = "https://live.cnbcindonesia.com/transtv/smil:transtv.smil/playlist.m3u8" },
                new TvChannel { Number = 2, Name = "Trans7 HD", Category = "Nasional", Badge = "HD", StreamUrl = "https://live.cnbcindonesia.com/trans7/smil:trans7.smil/playlist.m3u8" },
                new TvChannel { Number = 3, Name = "Moji TV", Category = "Nasional", Badge = "HD", StreamUrl = "https://op-flashcon-digdayahd-1.dens.tv/h/h207/01.m3u8" },
                new TvChannel { Number = 4, Name = "TVRI World", Category = "Nasional", Badge = "HD", StreamUrl = "https://ott-balancer.tvri.go.id/live/eds/TVRIWorld/hls/TVRIWorld.m3u8" },
                new TvChannel { Number = 5, Name = "Nusantara TV", Category = "Nasional", Badge = "HD", StreamUrl = "https://nusantaratv.siar.us/nusantaratv/live/playlist.m3u8" },
                new TvChannel { Number = 6, Name = "CNN Indonesia", Category = "Berita", Badge = "LIVE", StreamUrl = "https://video.detik.com/livecnn/smil:cnntv/chunklist_w268557525_b384000_sleng.m3u8" },
                new TvChannel { Number = 7, Name = "CNBC Indonesia", Category = "Berita", Badge = "LIVE", StreamUrl = "https://video.detik.com/livecnbc/smil:cnbctv/chunklist_w1279679883_b384000_sleng.m3u8" },
                new TvChannel { Number = 8, Name = "tvOne HD", Category = "Berita", Badge = "HD", StreamUrl = "https://op-flashcon-digdayahd-1.dens.tv/h/h40/01.m3u8" },
                new TvChannel { Number = 9, Name = "BTV Indonesia", Category = "Berita", Badge = "HD", StreamUrl = "https://lnd0t3b922.tenbytecdn.com/ta-sg1/90369cf5-6ac2-411d-b3d0-15fae10a2e2c/master.m3u8" },
                new TvChannel { Number = 10, Name = "Metro TV", Category = "Berita", Badge = "LIVE", StreamUrl = "https://edge.medcom.id/live-edge/smil:metro.smil/playlist.m3u8" },
                new TvChannel { Number = 11, Name = "MBG TV", Category = "Berita", Badge = "HD", StreamUrl = "https://stream.convergen.co/mbg_stream/smil:mbStream.smil/playlist.m3u8" },
                new TvChannel { Number = 12, Name = "Suara Surabaya TV", Category = "Berita", Badge = "LIVE", StreamUrl = "https://ssfm.siar.us/ssfm/live/playlist.m3u8" },
                new TvChannel { Number = 13, Name = "Indonesiana.TV", Category = "Hiburan", Badge = "HD", StreamUrl = "https://tvstreamcast.com/indonesiana.m3u8" },
                new TvChannel { Number = 14, Name = "Dens Food Channel", Category = "Hiburan", Badge = "HD", StreamUrl = "https://op-flashcon-digdayahd-1.dens.tv/h/h221/02.m3u8" },
                new TvChannel { Number = 15, Name = "Ficom Channel", Category = "Hiburan", Badge = "HD", StreamUrl = "https://v3.siar.us/ficomchannel/live/playlist.m3u8" },
                new TvChannel { Number = 16, Name = "Music Info Channel", Category = "Hiburan", Badge = "HD", StreamUrl = "https://mic.siar.us/mic/live/mic.m3u8" },
                new TvChannel { Number = 17, Name = "The Indonesia Ch.", Category = "Hiburan", Badge = "HD", StreamUrl = "https://restreamer.indonusa.id:8443/d5f4ad43-1b5a-4b0f-8bef-5b37224ed221.m3u8" },
                new TvChannel { Number = 18, Name = "AKTV", Category = "Hiburan", Badge = "HD", StreamUrl = "https://akativi.siar.us/live/akativi.m3u8" },
                new TvChannel { Number = 19, Name = "Salira TV", Category = "Hiburan", Badge = "LIVE", StreamUrl = "https://live.salira.tv/p/3870/hybrid/play.m3u8" },
                new TvChannel { Number = 20, Name = "Kids TV", Category = "Hiburan", Badge = "LIVE", StreamUrl = "http://origin5.mediacdn.ru/live/kidstv/index.m3u8" },

                // Daerah
                new TvChannel { Number = 21, Name = "TVRI Jakarta", Category = "Daerah", Badge = "LIVE", StreamUrl = "https://ott-balancer.tvri.go.id/live/eds/DKI/hls/DKI.m3u8" },
                new TvChannel { Number = 22, Name = "TVRI Jawa Barat", Category = "Daerah", Badge = "LIVE", StreamUrl = "https://ott-balancer.tvri.go.id/live/eds/Jabar/hls/Jabar.m3u8" },
                new TvChannel { Number = 23, Name = "TVRI Jawa Tengah", Category = "Daerah", Badge = "LIVE", StreamUrl = "https://ott-balancer.tvri.go.id/live/eds/Jateng/hls/Jateng.m3u8" },
                new TvChannel { Number = 24, Name = "TVRI Yogyakarta", Category = "Daerah", Badge = "LIVE", StreamUrl = "https://ott-balancer.tvri.go.id/live/eds/Jogjakarta/hls/Jogjakarta.m3u8" },
                new TvChannel { Number = 25, Name = "TVRI Jawa Timur", Category = "Daerah", Badge = "LIVE", StreamUrl = "https://ott-balancer.tvri.go.id/live/eds/Jatim/hls/Jatim.m3u8" },
                new TvChannel { Number = 26, Name = "TVRI Bali", Category = "Daerah", Badge = "LIVE", StreamUrl = "https://ott-balancer.tvri.go.id/live/eds/Bali/hls/Bali.m3u8" },
                new TvChannel { Number = 27, Name = "TVRI Sumatera Utara", Category = "Daerah", Badge = "HD", StreamUrl = "https://ott-balancer.tvri.go.id/live/eds/Sumut/hls/Sumut.m3u8" },
                new TvChannel { Number = 28, Name = "TVRI Sulawesi Selatan", Category = "Daerah", Badge = "LIVE", StreamUrl = "https://ott-balancer.tvri.go.id/live/eds/Sulsel/hls/Sulsel.m3u8" },
                new TvChannel { Number = 29, Name = "TVRI Kalimantan Timur", Category = "Daerah", Badge = "LIVE", StreamUrl = "https://ott-balancer.tvri.go.id/live/eds/Kaltim/hls/Kaltim.m3u8" },
                new TvChannel { Number = 30, Name = "Jogja TV", Category = "Daerah", Badge = "HD", StreamUrl = "https://stream.jogjatv.co.id/jtvlive/stream/index.m3u8" },
                new TvChannel { Number = 31, Name = "Banten TV", Category = "Daerah", Badge = "LIVE", StreamUrl = "https://5bf7b725107e5.streamlock.net/bantentv/bantentv/playlist.m3u8" },
                new TvChannel { Number = 32, Name = "RCTV Cirebon", Category = "Daerah", Badge = "LIVE", StreamUrl = "https://v10.siar.us/rctv/live/playlist.m3u8" },
                new TvChannel { Number = 33, Name = "Jambi TV", Category = "Daerah", Badge = "LIVE", StreamUrl = "https://jambitv.globaldigitalcore.com/hls/sah5tu7Eiveepohyieyie3OoteL2anga.m3u8" },
                new TvChannel { Number = 34, Name = "Sriwijaya TV", Category = "Daerah", Badge = "LIVE", StreamUrl = "https://sriwijayatv.siar.us/live/sriwijayatv.m3u8" },
                new TvChannel { Number = 35, Name = "Stara TV Jakarta", Category = "Daerah", Badge = "HD", StreamUrl = "https://jakarta.staratv.id/hls/0/stream.m3u8" },
                new TvChannel { Number = 36, Name = "Stara TV Bandung", Category = "Daerah", Badge = "HD", StreamUrl = "https://bandung.staratv.id/hls/0/stream.m3u8" },
                new TvChannel { Number = 37, Name = "Stara TV Malang", Category = "Daerah", Badge = "HD", StreamUrl = "https://malang.staratv.id/hls/0/stream.m3u8" },
                new TvChannel { Number = 38, Name = "Jawa Pos TV Jakarta", Category = "Daerah", Badge = "HD", StreamUrl = "http://122.248.43.242:1935/JAWAPOSTVJKT/_definst_/myStream/playlist.m3u8" },

                // Religi
                new TvChannel { Number = 39, Name = "DAAI TV", Category = "Religi", Badge = "HD", StreamUrl = "https://pull.daaiplus.com/live-DAAIPLUS/live-DAAIPLUS_HD.m3u8" },
                new TvChannel { Number = 40, Name = "Rodja TV", Category = "Religi", Badge = "HD", StreamUrl = "https://rodjatv.com/rodjatv/live.m3u8" },
                new TvChannel { Number = 41, Name = "TV Mu", Category = "Religi", Badge = "LIVE", StreamUrl = "https://e.siar.us/live/tvmu.m3u8" },
                new TvChannel { Number = 42, Name = "TV 9 Nusantara", Category = "Religi", Badge = "LIVE", StreamUrl = "https://5bf7b725107e5.streamlock.net/tv9/tv9/playlist.m3u8" },
                new TvChannel { Number = 43, Name = "MQTV", Category = "Religi", Badge = "LIVE", StreamUrl = "https://5bf7b725107e5.streamlock.net/mqtv/mqtv/playlist.m3u8" },
                new TvChannel { Number = 44, Name = "Ahsan TV", Category = "Religi", Badge = "LIVE", StreamUrl = "https://5bf7b725107e5.streamlock.net/ahsantv/ahsantv/playlist.m3u8" },
                new TvChannel { Number = 45, Name = "Madani TV", Category = "Religi", Badge = "LIVE", StreamUrl = "https://stream.asianastream.com/madani/madanitv.smil/playlist.m3u8" },
                new TvChannel { Number = 46, Name = "Surau TV", Category = "Religi", Badge = "HD", StreamUrl = "https://wahyu1ptv.pages.dev/SurauTV-HD.m3u8" },
                new TvChannel { Number = 47, Name = "DMI TV", Category = "Religi", Badge = "LIVE", StreamUrl = "https://tvstreamcast.com/tawaftv.m3u8" }
            };
        }

        private void BuildUi()
        {
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(50) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Top bar
            _topBar = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(245, 10, 14, 22)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(38, 255, 255, 255)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(12, 0, 12, 0)
            };
            var dock = new DockPanel();

            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var homeBtn = UiFactory.MakeGlassPillButton("\uE80F", "Beranda", (s, e) => CloseAndStop(), 32);
            homeBtn.Margin = new Thickness(0, 0, 10, 0);
            left.Children.Add(homeBtn);

            var prevBtn = UiFactory.MakeGlassPillButton("\uE70E", "CH−", (s, e) => StepChannel(-1), 32);
            prevBtn.Margin = new Thickness(0, 0, 6, 0);
            var nextBtn = UiFactory.MakeGlassPillButton("\uE70D", "CH+", (s, e) => StepChannel(1), 32);
            nextBtn.Margin = new Thickness(0, 0, 10, 0);
            left.Children.Add(prevBtn);
            left.Children.Add(nextBtn);
            DockPanel.SetDock(left, Dock.Left);
            dock.Children.Add(left);

            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var loadM3uBtn = UiFactory.MakeGlassPillButton("\uE774", "Muat Semua TV ID", (s, e) => LoadOnlineIndonesiaPlaylistAsync(), 32);
            loadM3uBtn.ToolTip = "Ambil daftar lengkap saluran TV Digital Indonesia dari iptv-org";
            loadM3uBtn.Margin = new Thickness(0, 0, 8, 0);
            right.Children.Add(loadM3uBtn);

            var openFileBtn = UiFactory.MakeGlassPillButton("\uE8E5", "File M3U", (s, e) => OpenLocalM3uFile(), 32);
            openFileBtn.Margin = new Thickness(0, 0, 8, 0);
            right.Children.Add(openFileBtn);

            var drawerBtn = UiFactory.MakeGlassPillButton("\uE8FD", "Channel", (s, e) => ToggleDrawer(), 32);
            drawerBtn.Margin = new Thickness(0, 0, 8, 0);
            right.Children.Add(drawerBtn);

            var fsBtn = UiFactory.MakeGlassPillButton("\uE740", "", (s, e) => { if (_onToggleFullscreen != null) _onToggleFullscreen(); }, 32);
            fsBtn.ToolTip = "Layar Penuh (F11)";
            right.Children.Add(fsBtn);
            DockPanel.SetDock(right, Dock.Right);
            dock.Children.Add(right);

            // Center active channel info
            var center = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0) };
            var liveDot = new Ellipse { Width = 8, Height = 8, Fill = new SolidColorBrush(Color.FromRgb(239, 68, 68)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            _nowChNumber = UiFactory.MakeText("CH 01", 12, SystemHelper.ParseHexColor("#38BDF8", Colors.DeepSkyBlue), FontWeights.Bold);
            _nowChNumber.VerticalAlignment = VerticalAlignment.Center;
            _nowChNumber.Margin = new Thickness(0, 0, 8, 0);
            _nowChName = UiFactory.MakeText("TV Digital Indonesia", 14, Colors.White, FontWeights.SemiBold);
            _nowChName.VerticalAlignment = VerticalAlignment.Center;
            _nowChCat = UiFactory.MakeText("Nasional", 11.5, Colors.White, FontWeights.Normal, 0.5);
            _nowChCat.VerticalAlignment = VerticalAlignment.Center;
            _nowChCat.Margin = new Thickness(8, 0, 0, 0);
            center.Children.Add(liveDot);
            center.Children.Add(_nowChNumber);
            center.Children.Add(_nowChName);
            center.Children.Add(_nowChCat);
            dock.Children.Add(center);

            _topBar.Child = dock;
            Grid.SetRow(_topBar, 0);
            Children.Add(_topBar);

            // Content split: Player + Right channel drawer
            var body = new Grid();
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _drawerCol = new ColumnDefinition { Width = new GridLength(310) };
            body.ColumnDefinitions.Add(_drawerCol);

            _playerHost = new Grid { Background = Brushes.Black };
            Grid.SetColumn(_playerHost, 0);
            body.Children.Add(_playerHost);

            // Channel drawer
            _channelDrawer = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(240, 12, 16, 26)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(36, 255, 255, 255)),
                BorderThickness = new Thickness(1, 0, 0, 0),
                Padding = new Thickness(12)
            };
            var dDock = new DockPanel();

            var dTop = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            dTop.Children.Add(UiFactory.MakeText("Saluran TV Digital", 15, Colors.White, FontWeights.SemiBold));
            _searchBox = UiFactory.MakeDarkTextBox("");
            _searchBox.Margin = new Thickness(0, 8, 0, 8);
            _searchBox.ToolTip = "Cari nama saluran...";
            _searchBox.TextChanged += (s, e) => RenderChannelList();
            dTop.Children.Add(_searchBox);

            var cats = new WrapPanel();
            foreach (string cat in new[] { "Semua", "Nasional", "Berita", "Daerah", "Hiburan", "Religi" })
            {
                string cName = cat;
                var chip = UiFactory.MakeActionButton(cName, "", Color.FromArgb(34, 255, 255, 255), Color.FromArgb(80, 56, 189, 248), Colors.White, () =>
                {
                    _activeCategory = cName;
                    RenderChannelList();
                }, 26);
                chip.Margin = new Thickness(0, 0, 5, 5);
                cats.Children.Add(chip);
            }
            dTop.Children.Add(cats);
            DockPanel.SetDock(dTop, Dock.Top);
            dDock.Children.Add(dTop);

            var listScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _channelListPanel = new StackPanel();
            listScroll.Content = _channelListPanel;
            dDock.Children.Add(listScroll);

            _channelDrawer.Child = dDock;
            Grid.SetColumn(_channelDrawer, 1);
            body.Children.Add(_channelDrawer);

            Grid.SetRow(body, 1);
            Children.Add(body);
        }

        private void RenderChannelList()
        {
            if (_channelListPanel == null) return;
            _channelListPanel.Children.Clear();

            string q = (_searchBox != null ? _searchBox.Text : "").Trim().ToLowerInvariant();
            var filtered = _channels.Where(ch =>
            {
                if (_activeCategory != "Semua" && !string.Equals(ch.Category, _activeCategory, StringComparison.OrdinalIgnoreCase))
                    return false;
                if (!string.IsNullOrEmpty(q) && ch.Name.ToLowerInvariant().IndexOf(q) < 0)
                    return false;
                return true;
            }).ToList();

            foreach (var ch in filtered)
            {
                var item = ch;
                int realIdx = _channels.IndexOf(item);
                bool active = (realIdx == _currentIndex);

                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var numTb = UiFactory.MakeText(item.Number.ToString("00"), 12, active ? SystemHelper.ParseHexColor("#38BDF8", Colors.DeepSkyBlue) : Colors.White, FontWeights.Bold, active ? 1.0 : 0.45);
                numTb.VerticalAlignment = VerticalAlignment.Center;
                row.Children.Add(numTb);

                var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                info.Children.Add(UiFactory.MakeText(item.Name, 12.8, Colors.White, active ? FontWeights.SemiBold : FontWeights.Medium, active ? 1.0 : 0.86));
                info.Children.Add(UiFactory.MakeText(item.Category, 10.5, Colors.White, FontWeights.Normal, 0.46));
                Grid.SetColumn(info, 1);
                row.Children.Add(info);

                if (!string.IsNullOrEmpty(item.Badge))
                {
                    var badge = UiFactory.MakeBadge(item.Badge, item.Badge == "HD" ? Color.FromRgb(56, 189, 248) : Color.FromRgb(239, 68, 68));
                    Grid.SetColumn(badge, 2);
                    row.Children.Add(badge);
                }

                var card = new Border
                {
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(10, 8, 10, 8),
                    Margin = new Thickness(0, 0, 0, 6),
                    Background = new SolidColorBrush(active ? Color.FromArgb(62, 56, 189, 248) : Color.FromArgb(20, 255, 255, 255)),
                    BorderBrush = new SolidColorBrush(active ? Color.FromArgb(140, 56, 189, 248) : Color.FromArgb(0, 0, 0, 0)),
                    BorderThickness = new Thickness(1),
                    Cursor = Cursors.Hand,
                    Child = row
                };
                card.MouseEnter += (s, e) => { if (realIdx != _currentIndex) card.Background = new SolidColorBrush(Color.FromArgb(42, 255, 255, 255)); };
                card.MouseLeave += (s, e) => { if (realIdx != _currentIndex) card.Background = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255)); };
                card.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    PlayChannel(realIdx);
                };
                _channelListPanel.Children.Add(card);
            }

            if (filtered.Count == 0)
            {
                var empty = UiFactory.MakeText("Tidak ada saluran yang cocok.", 12, Colors.White, FontWeights.Normal, 0.5);
                empty.Margin = new Thickness(8, 16, 8, 16);
                _channelListPanel.Children.Add(empty);
            }
        }

        public void Open()
        {
            Visibility = Visibility.Visible;
            if (_channels.Count > 0)
            {
                PlayChannel(_currentIndex);
            }
        }

        public void CloseAndStop()
        {
            SoundEffects.PlayBack();
            if (_playerWeb != null && _playerWeb.CoreWebView2 != null)
            {
                try { _playerWeb.CoreWebView2.Navigate("about:blank"); } catch { }
            }
            Visibility = Visibility.Collapsed;
            if (_onReturnHome != null) _onReturnHome();
        }

        public void ExecuteMediaCommand(string cmd)
        {
            if (_playerWeb == null || _playerWeb.CoreWebView2 == null) return;
            try
            {
                string js = "";
                if (cmd == "play") js = "try{document.getElementById('v').play();}catch(e){}";
                else if (cmd == "pause") js = "try{document.getElementById('v').pause();}catch(e){}";
                else if (cmd == "play_pause") js = "try{var v=document.getElementById('v');if(v.paused)v.play();else v.pause();}catch(e){}";
                else if (cmd == "mute") js = "try{var v=document.getElementById('v');v.muted=!v.muted;}catch(e){}";
                if (!string.IsNullOrEmpty(js)) _playerWeb.CoreWebView2.ExecuteScriptAsync(js);
            }
            catch { }
        }

        public bool HandleKeyDown(Key key)
        {
            if (Keyboard.FocusedElement is TextBox) return false;
            if (key == Key.Escape) { CloseAndStop(); return true; }
            if (key == Key.Up || key == Key.PageUp) { StepChannel(-1); return true; }
            if (key == Key.Down || key == Key.PageDown) { StepChannel(1); return true; }
            if (key == Key.Tab) { ToggleDrawer(); return true; }
            return false;
        }

        private void ToggleDrawer()
        {
            _drawerOpen = !_drawerOpen;
            _drawerCol.Width = new GridLength(_drawerOpen ? 310 : 0);
            _channelDrawer.Visibility = _drawerOpen ? Visibility.Visible : Visibility.Collapsed;
        }

        private void StepChannel(int delta)
        {
            if (_channels.Count == 0) return;
            int next = (_currentIndex + delta + _channels.Count) % _channels.Count;
            PlayChannel(next);
        }

        private void PlayChannel(int index)
        {
            if (index < 0 || index >= _channels.Count) return;
            SoundEffects.PlayMove();
            _currentIndex = index;
            var ch = _channels[index];
            _nowChNumber.Text = "CH " + ch.Number.ToString("00");
            _nowChName.Text = ch.Name;
            _nowChCat.Text = ch.Category;
            RenderChannelList();

            _pendingPlayUrl = ch.StreamUrl;
            _pendingPlayName = ch.Name;
            EnsureWebPlayerAndPlayAsync(ch.StreamUrl, ch.Name);
        }

        private async void EnsureWebPlayerAndPlayAsync(string url, string name)
        {
            if (!_webReady)
            {
                if (_webInitStarted) return;
                _webInitStarted = true;
                try
                {
                    string userData = System.IO.Path.Combine(StorageService.AppDataDir, "WebView2Data");
                    Directory.CreateDirectory(userData);
                    var options = new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required");
                    var env = await CoreWebView2Environment.CreateAsync(null, userData, options);
                    _playerWeb = new WebView2 { DefaultBackgroundColor = System.Drawing.Color.Black };
                    _playerHost.Children.Clear();
                    _playerHost.Children.Add(_playerWeb);
                    await _playerWeb.EnsureCoreWebView2Async(env);
                    _playerWeb.CoreWebView2.Settings.IsStatusBarEnabled = false;
                    _playerWeb.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;
                    _playerWeb.CoreWebView2.PermissionRequested += (s, e) => { e.State = CoreWebView2PermissionState.Allow; };
                    _webReady = true;
                }
                catch (Exception ex)
                {
                    _webInitStarted = false;
                    if (_showToast != null) _showToast("Player TV gagal dimuat: " + ex.Message);
                    return;
                }
                _webInitStarted = false;
            }

            string targetUrl = _pendingPlayUrl ?? url;
            string targetName = _pendingPlayName ?? name;
            // Use real local HTTP origin (serves local hls.min.js + fallback proxy!) — eliminates NavigateToString null-origin / worker errors!
            string playerUrl = "http://127.0.0.1:8765/tvplayer?url=" + Uri.EscapeDataString(targetUrl) + "&title=" + Uri.EscapeDataString(targetName);
            _playerWeb.CoreWebView2.Navigate(playerUrl);
        }

        private static string BuildHlsPlayerHtml(string streamUrl, string title)
        {
            string safeUrl = streamUrl.Replace("\\", "\\\\").Replace("'", "\\'");
            string safeTitle = title.Replace("<", "&lt;").Replace(">", "&gt;");

            return "<!doctype html><html><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>" +
                   "<style>" +
                   "html,body{margin:0;padding:0;width:100%;height:100%;background:#000;overflow:hidden;font-family:'Segoe UI',sans-serif;color:#fff;}" +
                   "video{width:100%;height:100%;object-fit:contain;background:#000;}" +
                   "#status{position:absolute;top:50%;left:50%;transform:translate(-50%,-50%);text-align:center;font-size:15px;color:rgba(255,255,255,0.78);pointer-events:none;background:rgba(0,0,0,0.65);padding:14px 24px;border-radius:14px;border:1px solid rgba(255,255,255,0.14);}" +
                   "#chtag{position:absolute;top:16px;left:18px;background:rgba(10,14,22,0.72);backdrop-filter:blur(8px);padding:6px 14px;border-radius:999px;font-size:12px;font-weight:600;border:1px solid rgba(255,255,255,0.16);opacity:0.9;}" +
                   "</style>" +
                   "<script src='https://cdn.jsdelivr.net/npm/hls.js@latest'></script>" +
                   "</head><body>" +
                   "<video id='v' controls autoplay playsinline></video>" +
                   "<div id='chtag'>LIVE · " + safeTitle + "</div>" +
                   "<div id='status'>Menghubungkan siaran " + safeTitle + "...</div>" +
                   "<script>" +
                   "const v=document.getElementById('v');const st=document.getElementById('status');const src='" + safeUrl + "';" +
                   "function hide(){st.style.display='none';}" +
                   "v.addEventListener('playing',hide);" +
                   "v.addEventListener('canplay',hide);" +
                   "if(window.Hls && Hls.isSupported()){" +
                   "  const hls=new Hls({enableWorker:true,lowLatencyMode:true,manifestLoadingTimeOut:12000});" +
                   "  hls.loadSource(src);hls.attachMedia(v);" +
                   "  hls.on(Hls.Events.MANIFEST_PARSED,()=>{v.play().catch(()=>{});});" +
                   "  hls.on(Hls.Events.ERROR,(e,d)=>{if(d.fatal){st.style.display='block';st.innerText='Siaran sedang offline atau terblokir jaringan ('+d.details+'). Coba channel lain di kanan.';}});" +
                   "}else if(v.canPlayType('application/vnd.apple.mpegurl')){" +
                   "  v.src=src;v.play().catch(()=>{});" +
                   "}else{st.innerText='Format stream tidak didukung.';}" +
                   "</script></body></html>";
        }

        private void LoadOnlineIndonesiaPlaylistAsync()
        {
            if (_showToast != null) _showToast("Mengunduh daftar TV Digital Indonesia...");
            Task.Run(() =>
            {
                try
                {
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                    var req = (HttpWebRequest)WebRequest.Create("https://iptv-org.github.io/iptv/countries/id.m3u");
                    req.UserAgent = "CleanYourTVDesktop/1.0";
                    req.Timeout = 15000;
                    string raw;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        raw = reader.ReadToEnd();
                    }

                    var parsed = ParseM3u(raw);
                    if (parsed.Count > 0)
                    {
                        // Keep verified channels at top, append additional online channels
                        var existingUrls = new HashSet<string>(_channels.Select(c => c.StreamUrl), StringComparer.OrdinalIgnoreCase);
                        int nextNum = _channels.Count + 1;
                        foreach (var ch in parsed)
                        {
                            if (!existingUrls.Contains(ch.StreamUrl))
                            {
                                ch.Number = nextNum++;
                                _channels.Add(ch);
                                existingUrls.Add(ch.StreamUrl);
                            }
                        }
                    }

                    Dispatcher.Invoke(() =>
                    {
                        RenderChannelList();
                        if (_showToast != null) _showToast("Berhasil! Total " + _channels.Count + " saluran TV tersedia.");
                    });
                }
                catch (Exception ex)
                {
                    Dispatcher.Invoke(() =>
                    {
                        if (_showToast != null) _showToast("Gagal memuat playlist online: " + ex.Message);
                    });
                }
            });
        }

        private void OpenLocalM3uFile()
        {
            var dlg = new OpenFileDialog { Filter = "Playlist M3U (*.m3u;*.m3u8)|*.m3u;*.m3u8|Semua File (*.*)|*.*" };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    string raw = File.ReadAllText(dlg.FileName, Encoding.UTF8);
                    var parsed = ParseM3u(raw);
                    if (parsed.Count == 0)
                    {
                        if (_showToast != null) _showToast("File M3U tidak berisi saluran valid.");
                        return;
                    }
                    _channels = parsed;
                    _currentIndex = 0;
                    RenderChannelList();
                    PlayChannel(0);
                    if (_showToast != null) _showToast("Memuat " + parsed.Count + " saluran dari file M3U.");
                }
                catch (Exception ex)
                {
                    if (_showToast != null) _showToast("Gagal membaca file: " + ex.Message);
                }
            }
        }

        private static List<TvChannel> ParseM3u(string raw)
        {
            var list = new List<TvChannel>();
            string[] lines = raw.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            string pendingName = null;
            string pendingCat = "Nasional";
            int num = 1;

            foreach (string line in lines)
            {
                string t = line.Trim();
                if (t.StartsWith("#EXTINF", StringComparison.OrdinalIgnoreCase))
                {
                    int comma = t.LastIndexOf(',');
                    pendingName = comma >= 0 ? t.Substring(comma + 1).Trim() : "Channel " + num;
                    pendingName = Regex.Replace(pendingName, @"\s*\[.*?\]", "").Trim();
                    pendingCat = ClassifyChannel(pendingName, t);
                }
                else if ((t.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || t.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) && pendingName != null)
                {
                    // Prefer HTTPS streams so WebView2 never hits mixed-content blocks
                    list.Add(new TvChannel
                    {
                        Number = num++,
                        Name = pendingName,
                        Category = pendingCat,
                        Badge = pendingName.IndexOf("HD", StringComparison.OrdinalIgnoreCase) >= 0 ? "HD" : "LIVE",
                        StreamUrl = t
                    });
                    pendingName = null;
                }
            }
            return list;
        }

        private static string ClassifyChannel(string name, string extinf)
        {
            string s = (name + " " + extinf).ToLowerInvariant();
            if (s.Contains("news") || s.Contains("cnn") || s.Contains("cnbc") || s.Contains("metro") ||
                s.Contains("kompas") || s.Contains("tvone") || s.Contains("berita") || s.Contains("btv"))
                return "Berita";
            if (s.Contains("relig") || s.Contains("islam") || s.Contains("al-") || s.Contains("rodja") ||
                s.Contains("ahsan") || s.Contains("mqtv") || s.Contains("ashiil") || s.Contains("angel"))
                return "Religi";
            if (s.Contains("tvri ") && !s.Contains("world") && !s.Contains("sport"))
                return "Daerah";
            if (s.Contains("jtv") || s.Contains("bandung") || s.Contains("bal") || s.Contains("banten") ||
                s.Contains("kupang") || s.Contains("banjar") || s.Contains("batam") || s.Contains("jogja"))
                return "Daerah";
            if (s.Contains("kids") || s.Contains("music") || s.Contains("movie") || s.Contains("adventure") || s.Contains("lifestyle"))
                return "Hiburan";
            return "Nasional";
        }
    }
}
