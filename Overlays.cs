using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace CleanYourTVDesktop
{
    public class ClockScreensaverOverlay : Grid
    {
        private readonly Action _onDismiss;
        private readonly TextBlock _clock;
        private readonly TextBlock _date;
        private readonly StackPanel _floatingGroup;
        private readonly Ellipse _glow;
        private readonly DispatcherTimer _tickTimer;
        private readonly Random _rng = new Random();
        private double _phase = 0;

        public ClockScreensaverOverlay(Action onDismiss)
        {
            _onDismiss = onDismiss;
            Background = Brushes.Black;
            Visibility = Visibility.Collapsed;
            Cursor = Cursors.None;

            var gBrush = new RadialGradientBrush();
            gBrush.GradientStops.Add(new GradientStop(Color.FromArgb(88, 56, 189, 248), 0));
            gBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 1));
            _glow = new Ellipse
            {
                Width = 900,
                Height = 600,
                Fill = gBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            Children.Add(_glow);

            _floatingGroup = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _clock = UiFactory.MakeText("00:00", 124, Colors.White, FontWeights.Thin, 0.94);
            _clock.HorizontalAlignment = HorizontalAlignment.Center;
            _date = UiFactory.MakeText("", 22, Colors.White, FontWeights.Light, 0.56);
            _date.HorizontalAlignment = HorizontalAlignment.Center;
            _date.Margin = new Thickness(0, -8, 0, 0);
            var hint = UiFactory.MakeText("Tekan tombol apa saja atau klik untuk kembali", 12, Colors.White, FontWeights.Normal, 0.24);
            hint.HorizontalAlignment = HorizontalAlignment.Center;
            hint.Margin = new Thickness(0, 26, 0, 0);

            _floatingGroup.Children.Add(_clock);
            _floatingGroup.Children.Add(_date);
            _floatingGroup.Children.Add(hint);
            Children.Add(_floatingGroup);

            MouseLeftButtonDown += (s, e) => Dismiss();
            MouseRightButtonDown += (s, e) => Dismiss();

            _tickTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _tickTimer.Tick += (s, e) => UpdateVisual();
        }

        public void Show()
        {
            UpdateVisual();
            Visibility = Visibility.Visible;
            _tickTimer.Start();
        }

        public void Dismiss()
        {
            _tickTimer.Stop();
            Visibility = Visibility.Collapsed;
            if (_onDismiss != null) _onDismiss();
        }

        private void UpdateVisual()
        {
            _clock.Text = DateTime.Now.ToString("HH:mm");
            _date.Text = SystemHelper.GetIndonesianDate();

            // Gentle anti burn-in drift
            _phase += 0.08;
            double dx = Math.Sin(_phase) * 90.0;
            double dy = Math.Cos(_phase * 0.7) * 55.0;
            _floatingGroup.RenderTransform = new TranslateTransform(dx, dy);
            _glow.RenderTransform = new TranslateTransform(-dx * 0.6, -dy * 0.6);
        }
    }

    public class SettingsOverlay : Border
    {
        private readonly AppConfig _config;
        private readonly Action _onChanged;
        private readonly Action _onClose;
        private readonly Action _onToggleFullscreen;
        private readonly Action _onOpenAdb;
        private readonly StackPanel _body;

        public SettingsOverlay(AppConfig config, Action onChanged, Action onClose, Action onToggleFullscreen, Action onOpenAdb)
        {
            _config = config;
            _onChanged = onChanged;
            _onClose = onClose;
            _onToggleFullscreen = onToggleFullscreen;
            _onOpenAdb = onOpenAdb;

            Background = new SolidColorBrush(Color.FromArgb(155, 0, 0, 0));
            Visibility = Visibility.Collapsed;
            MouseLeftButtonDown += (s, e) => { Hide(); };

            var card = new Border
            {
                Width = 720,
                MaxHeight = 620,
                CornerRadius = new CornerRadius(24),
                Background = new SolidColorBrush(Color.FromArgb(245, 14, 18, 28)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(72, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(28),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            card.MouseLeftButtonDown += (s, e) => { e.Handled = true; };

            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _body = new StackPanel();
            scroll.Content = _body;
            card.Child = scroll;
            Child = card;
        }

        public void Show()
        {
            Render();
            Visibility = Visibility.Visible;
        }

        public void Hide()
        {
            Visibility = Visibility.Collapsed;
            if (_onClose != null) _onClose();
        }

        private void Render()
        {
            _body.Children.Clear();

            var hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 18) };
            var closeBtn = UiFactory.MakeGlassPillButton("\uE711", "", (s, e) => Hide(), 34);
            DockPanel.SetDock(closeBtn, Dock.Right);
            hdr.Children.Add(closeBtn);
            var titles = new StackPanel();
            titles.Children.Add(UiFactory.MakeText("Pengaturan & Tema", 24, Colors.White, FontWeights.Light));
            titles.Children.Add(UiFactory.MakeText("Ubah tampilan instan tanpa build ulang — terinspirasi sistem tema CleanYourTV.", 12.5, Colors.White, FontWeights.Normal, 0.56));
            hdr.Children.Add(titles);
            _body.Children.Add(hdr);

            // Theme selector grid
            _body.Children.Add(UiFactory.MakeText("Pilih Tema Launcher", 14, Colors.White, FontWeights.SemiBold, 0.9));
            var themeGrid = new WrapPanel { Margin = new Thickness(0, 10, 0, 18) };
            foreach (var preset in StorageService.GetThemePresets())
            {
                var t = preset;
                bool active = (_config.ActiveThemeId == t.Id);
                var tile = new Border
                {
                    Width = 204,
                    CornerRadius = new CornerRadius(14),
                    Padding = new Thickness(12),
                    Margin = new Thickness(0, 0, 10, 10),
                    Background = new SolidColorBrush(active ? Color.FromArgb(62, 56, 189, 248) : Color.FromArgb(24, 255, 255, 255)),
                    BorderBrush = new SolidColorBrush(active ? Color.FromRgb(56, 189, 248) : Color.FromArgb(44, 255, 255, 255)),
                    BorderThickness = new Thickness(active ? 2 : 1),
                    Cursor = Cursors.Hand
                };
                var sp = new StackPanel();
                var swatch = new Border
                {
                    Height = 36,
                    CornerRadius = new CornerRadius(8),
                    Margin = new Thickness(0, 0, 0, 8),
                    Background = new LinearGradientBrush(
                        SystemHelper.ParseHexColor(t.GradientTopHex, Colors.Black),
                        SystemHelper.ParseHexColor(t.AccentHex, Colors.DeepSkyBlue),
                        new Point(0, 0), new Point(1, 1))
                };
                sp.Children.Add(swatch);
                sp.Children.Add(UiFactory.MakeText(t.Name + (active ? "  ✓" : ""), 13, Colors.White, FontWeights.SemiBold));
                sp.Children.Add(UiFactory.MakeText(t.Tagline, 10.8, Colors.White, FontWeights.Normal, 0.56));
                tile.Child = sp;
                tile.MouseLeftButtonUp += (s, e) =>
                {
                    _config.ActiveThemeId = t.Id;
                    _config.Columns = t.Columns;
                    StorageService.SaveConfig(_config);
                    if (_onChanged != null) _onChanged();
                    Render();
                };
                themeGrid.Children.Add(tile);
            }
            _body.Children.Add(themeGrid);

            // Layout options
            _body.Children.Add(UiFactory.MakeText("Tata Letak & Perilaku", 14, Colors.White, FontWeights.SemiBold, 0.9));
            var colRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 14) };
            var colLbl = UiFactory.MakeText("Jumlah Kolom Grid & Dock:", 13, Colors.White, FontWeights.Normal, 0.8);
            colLbl.VerticalAlignment = VerticalAlignment.Center;
            colLbl.Margin = new Thickness(0, 0, 14, 0);
            colRow.Children.Add(colLbl);

            foreach (int c in new[] { 3, 4, 5, 6 })
            {
                int cc = c;
                bool active = (_config.Columns == cc);
                var btn = UiFactory.MakeActionButton(cc + " Kolom", "", active ? Color.FromRgb(14, 165, 233) : Color.FromArgb(40, 255, 255, 255), Color.FromRgb(2, 132, 199), Colors.White, () =>
                {
                    _config.Columns = cc;
                    StorageService.SaveConfig(_config);
                    if (_onChanged != null) _onChanged();
                    Render();
                }, 32);
                btn.Margin = new Thickness(0, 0, 8, 0);
                colRow.Children.Add(btn);
            }
            _body.Children.Add(colRow);

            // Toggle switches
            AddToggleRow("Tampilkan Sapaan Waktu", "Menampilkan Selamat Pagi / Siang / Sore / Malam di atas jam", _config.ShowGreeting, v =>
            {
                _config.ShowGreeting = v; StorageService.SaveConfig(_config); if (_onChanged != null) _onChanged();
            });
            AddToggleRow("Tampilkan Statistik Komputer (CPU · RAM · Disk)", "Seperti opsi show_stats pada CleanYourTV", _config.ShowStats, v =>
            {
                _config.ShowStats = v; StorageService.SaveConfig(_config); if (_onChanged != null) _onChanged();
            });
            AddToggleRow("Buka Aplikasi Web di Dalam Jendela (WebView2 Terintegrasi)", "Netflix, YouTube TV, Spotify, dkk. tampil langsung di dalam aplikasi tanpa membuka tab browser luar", _config.UseEdgeAppMode, v =>
            {
                _config.UseEdgeAppMode = v; StorageService.SaveConfig(_config);
            });
            AddToggleRow("Suara Navigasi UI (Efek Audio Remote)", "Bunyi klik halus saat menggeser ubin, memilih aplikasi, atau kembali", _config.SoundEffectsEnabled, v =>
            {
                _config.SoundEffectsEnabled = v; SoundEffects.Enabled = v; StorageService.SaveConfig(_config);
                if (v) SoundEffects.PlaySelect();
            });
            AddToggleRow("Kurangi Animasi (Reduced Motion)", "Lebih ringan untuk komputer berspesifikasi rendah", _config.ReducedMotion, v =>
            {
                _config.ReducedMotion = v; StorageService.SaveConfig(_config); if (_onChanged != null) _onChanged();
            });
            AddToggleRow("Mulai Langsung Layar Penuh", "Otomatis masuk mode TV layar penuh saat aplikasi dibuka", _config.StartFullscreen, v =>
            {
                _config.StartFullscreen = v; StorageService.SaveConfig(_config);
            });

            var foot = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 18, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            var fsBtn = UiFactory.MakeActionButton("Toggle Layar Penuh (F11)", "\uE740", Color.FromArgb(55, 255, 255, 255), Color.FromArgb(95, 255, 255, 255), Colors.White, () =>
            {
                if (_onToggleFullscreen != null) _onToggleFullscreen();
            }, 36);
            fsBtn.Margin = new Thickness(0, 0, 10, 0);
            var adbBtn = UiFactory.MakeActionButton("Buka ADB Manager", "\uE950", Color.FromRgb(16, 185, 129), Color.FromRgb(5, 150, 105), Colors.White, () =>
            {
                Hide();
                if (_onOpenAdb != null) _onOpenAdb();
            }, 36);
            foot.Children.Add(fsBtn);
            foot.Children.Add(adbBtn);
            _body.Children.Add(foot);
        }

        private void AddToggleRow(string title, string desc, bool initial, Action<bool> onToggle)
        {
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            var cb = new CheckBox
            {
                IsChecked = initial,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 4, 0)
            };
            cb.Click += (s, e) => { if (onToggle != null) onToggle(cb.IsChecked == true); };
            DockPanel.SetDock(cb, Dock.Right);
            row.Children.Add(cb);

            var sp = new StackPanel();
            sp.Children.Add(UiFactory.MakeText(title, 13, Colors.White, FontWeights.Medium, 0.94));
            sp.Children.Add(UiFactory.MakeText(desc, 11.2, Colors.White, FontWeights.Normal, 0.5));
            row.Children.Add(sp);

            var wrap = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(Color.FromArgb(18, 255, 255, 255)),
                Padding = new Thickness(12, 9, 12, 9),
                Child = row,
                Cursor = Cursors.Hand
            };
            wrap.MouseLeftButtonUp += (s, e) =>
            {
                cb.IsChecked = !(cb.IsChecked == true);
                if (onToggle != null) onToggle(cb.IsChecked == true);
            };
            _body.Children.Add(wrap);
        }
    }

    public class AppLibraryOverlay : Border
    {
        private readonly AppConfig _config;
        private readonly Action _onChanged;
        private readonly Action _onClose;
        private readonly Action<string> _showToast;
        private readonly StackPanel _body;

        private TextBox _nameBox;
        private TextBox _targetBox;
        private TextBox _badgeBox;
        private ComboBox _typeBox;
        private string _pickedAccent = "#38BDF8";

        public AppLibraryOverlay(AppConfig config, Action onChanged, Action onClose, Action<string> showToast)
        {
            _config = config;
            _onChanged = onChanged;
            _onClose = onClose;
            _showToast = showToast;

            Background = new SolidColorBrush(Color.FromArgb(155, 0, 0, 0));
            Visibility = Visibility.Collapsed;
            MouseLeftButtonDown += (s, e) => { Hide(); };

            var card = new Border
            {
                Width = 660,
                MaxHeight = 620,
                CornerRadius = new CornerRadius(24),
                Background = new SolidColorBrush(Color.FromArgb(245, 14, 18, 28)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(72, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(28),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            card.MouseLeftButtonDown += (s, e) => { e.Handled = true; };

            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _body = new StackPanel();
            scroll.Content = _body;
            card.Child = scroll;
            Child = card;
        }

        public void Show()
        {
            Render();
            Visibility = Visibility.Visible;
        }

        public void Hide()
        {
            Visibility = Visibility.Collapsed;
            if (_onClose != null) _onClose();
        }

        private void Render()
        {
            _body.Children.Clear();

            var hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 18) };
            var closeBtn = UiFactory.MakeGlassPillButton("\uE711", "", (s, e) => Hide(), 34);
            DockPanel.SetDock(closeBtn, Dock.Right);
            hdr.Children.Add(closeBtn);
            var titles = new StackPanel();
            titles.Children.Add(UiFactory.MakeText("Perpustakaan Aplikasi", 24, Colors.White, FontWeights.Light));
            titles.Children.Add(UiFactory.MakeText("Tambahkan situs streaming, aplikasi .EXE, atau tampilkan kembali aplikasi tersembunyi.", 12.5, Colors.White, FontWeights.Normal, 0.56));
            hdr.Children.Add(titles);
            _body.Children.Add(hdr);

            // Add Custom App form
            var formCard = new Border
            {
                CornerRadius = new CornerRadius(14),
                Background = new SolidColorBrush(Color.FromArgb(24, 255, 255, 255)),
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 0, 18)
            };
            var f = new StackPanel();
            f.Children.Add(UiFactory.MakeText("Tambah Pintasan Baru", 14, Colors.White, FontWeights.SemiBold));

            var r1 = new Grid { Margin = new Thickness(0, 10, 0, 8) };
            r1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
            r1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            r1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.7, GridUnitType.Star) });
            r1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            r1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });

            var nameSp = new StackPanel();
            nameSp.Children.Add(UiFactory.MakeText("Nama Aplikasi", 11, Colors.White, FontWeights.Medium, 0.6));
            _nameBox = UiFactory.MakeDarkTextBox("");
            _nameBox.Margin = new Thickness(0, 4, 0, 0);
            nameSp.Children.Add(_nameBox);
            Grid.SetColumn(nameSp, 0);
            r1.Children.Add(nameSp);

            var badgeSp = new StackPanel();
            badgeSp.Children.Add(UiFactory.MakeText("Singkatan", 11, Colors.White, FontWeights.Medium, 0.6));
            _badgeBox = UiFactory.MakeDarkTextBox("TV");
            _badgeBox.MaxLength = 3;
            _badgeBox.Margin = new Thickness(0, 4, 0, 0);
            badgeSp.Children.Add(_badgeBox);
            Grid.SetColumn(badgeSp, 2);
            r1.Children.Add(badgeSp);

            var typeSp = new StackPanel();
            typeSp.Children.Add(UiFactory.MakeText("Tipe", 11, Colors.White, FontWeights.Medium, 0.6));
            _typeBox = new ComboBox
            {
                Height = 35,
                Margin = new Thickness(0, 4, 0, 0),
                FontFamily = UiFactory.UiFont,
                FontSize = 12.5
            };
            _typeBox.Items.Add("url");
            _typeBox.Items.Add("exe");
            _typeBox.Items.Add("folder");
            _typeBox.SelectedIndex = 0;
            typeSp.Children.Add(_typeBox);
            Grid.SetColumn(typeSp, 4);
            r1.Children.Add(typeSp);
            f.Children.Add(r1);

            var targetRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            targetRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            targetRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var tSp = new StackPanel();
            tSp.Children.Add(UiFactory.MakeText("URL Situs (https://...) atau Path File .EXE / Folder", 11, Colors.White, FontWeights.Medium, 0.6));
            _targetBox = UiFactory.MakeDarkTextBox("https://");
            _targetBox.Margin = new Thickness(0, 4, 0, 0);
            tSp.Children.Add(_targetBox);
            Grid.SetColumn(tSp, 0);
            targetRow.Children.Add(tSp);

            var browseBtn = UiFactory.MakeActionButton("Pilih .EXE", "\uE8E5", Color.FromArgb(65, 255, 255, 255), Color.FromArgb(100, 255, 255, 255), Colors.White, () =>
            {
                var dlg = new OpenFileDialog { Filter = "Aplikasi (*.exe)|*.exe|Semua File (*.*)|*.*" };
                if (dlg.ShowDialog() == true)
                {
                    _targetBox.Text = dlg.FileName;
                    _typeBox.SelectedItem = "exe";
                    if (string.IsNullOrWhiteSpace(_nameBox.Text))
                        _nameBox.Text = System.IO.Path.GetFileNameWithoutExtension(dlg.FileName);
                }
            }, 35);
            browseBtn.VerticalAlignment = VerticalAlignment.Bottom;
            browseBtn.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(browseBtn, 1);
            targetRow.Children.Add(browseBtn);
            f.Children.Add(targetRow);

            // Accent color picker swatches
            var colorRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            var cLbl = UiFactory.MakeText("Warna Aksen:", 11.5, Colors.White, FontWeights.Medium, 0.65);
            cLbl.VerticalAlignment = VerticalAlignment.Center;
            cLbl.Margin = new Thickness(0, 0, 10, 0);
            colorRow.Children.Add(cLbl);

            string[] swatches = { "#E50914", "#38BDF8", "#10B981", "#8B5CF6", "#F59E0B", "#EC4899", "#64748B" };
            foreach (string hex in swatches)
            {
                string hx = hex;
                var sw = new Border
                {
                    Width = 26,
                    Height = 26,
                    CornerRadius = new CornerRadius(13),
                    Margin = new Thickness(0, 0, 8, 0),
                    Background = SystemHelper.BrushFromHex(hx, 1.0),
                    BorderBrush = new SolidColorBrush(_pickedAccent == hx ? Colors.White : Color.FromArgb(60, 255, 255, 255)),
                    BorderThickness = new Thickness(_pickedAccent == hx ? 2.5 : 1),
                    Cursor = Cursors.Hand
                };
                sw.MouseLeftButtonUp += (s, e) => { _pickedAccent = hx; Render(); };
                colorRow.Children.Add(sw);
            }
            f.Children.Add(colorRow);

            var addBtn = UiFactory.MakeActionButton("Tambahkan ke Home", "\uE710", Color.FromRgb(16, 185, 129), Color.FromRgb(5, 150, 105), Colors.White, () =>
            {
                string name = _nameBox.Text.Trim();
                string target = _targetBox.Text.Trim();
                if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(target))
                {
                    if (_showToast != null) _showToast("Nama dan target aplikasi wajib diisi.");
                    return;
                }
                int maxOrder = _config.Apps.Count > 0 ? _config.Apps.Max(a => a.SortOrder) : 0;
                _config.Apps.Add(new AppTile
                {
                    Name = name,
                    Subtitle = Convert.ToString(_typeBox.SelectedItem) == "url" ? "Aplikasi Web" : "Aplikasi PC",
                    Category = "Kustom",
                    Description = "Pintasan kustom ke " + target,
                    BadgeText = string.IsNullOrWhiteSpace(_badgeBox.Text) ? name.Substring(0, Math.Min(2, name.Length)).ToUpperInvariant() : _badgeBox.Text.Trim().ToUpperInvariant(),
                    AccentHex = _pickedAccent,
                    AccentSecondaryHex = "#111827",
                    Glyph = Convert.ToString(_typeBox.SelectedItem) == "url" ? "\uE774" : "\uE71D",
                    TargetType = Convert.ToString(_typeBox.SelectedItem),
                    Target = target,
                    IsDock = false,
                    IsHidden = false,
                    SortOrder = maxOrder + 1
                });
                StorageService.SaveConfig(_config);
                if (_onChanged != null) _onChanged();
                if (_showToast != null) _showToast(name + " ditambahkan ke Home!");
                Render();
            }, 38);
            f.Children.Add(addBtn);
            formCard.Child = f;
            _body.Children.Add(formCard);

            // Hidden apps restore section
            var hidden = _config.Apps.Where(a => a.IsHidden).ToList();
            _body.Children.Add(UiFactory.MakeText("Aplikasi Tersembunyi (" + hidden.Count + ")", 14, Colors.White, FontWeights.SemiBold, 0.9));
            if (hidden.Count == 0)
            {
                var empty = UiFactory.MakeText("Semua aplikasi sedang tampil di layar Home.", 12, Colors.White, FontWeights.Normal, 0.5);
                empty.Margin = new Thickness(0, 6, 0, 0);
                _body.Children.Add(empty);
            }
            else
            {
                foreach (var app in hidden)
                {
                    var a = app;
                    var row = new DockPanel();
                    var showBtn = UiFactory.MakeActionButton("Tampilkan Kembali", "\uE7B3", Color.FromRgb(14, 165, 233), Color.FromRgb(2, 132, 199), Colors.White, () =>
                    {
                        a.IsHidden = false;
                        StorageService.SaveConfig(_config);
                        if (_onChanged != null) _onChanged();
                        Render();
                    }, 30);
                    DockPanel.SetDock(showBtn, Dock.Right);
                    row.Children.Add(showBtn);
                    row.Children.Add(UiFactory.MakeText(a.Name + " (" + a.Category + ")", 13, Colors.White, FontWeights.Medium));

                    var item = new Border
                    {
                        CornerRadius = new CornerRadius(10),
                        Background = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255)),
                        Padding = new Thickness(12, 8, 12, 8),
                        Margin = new Thickness(0, 8, 0, 0),
                        Child = row
                    };
                    _body.Children.Add(item);
                }
            }
        }
    }
}
