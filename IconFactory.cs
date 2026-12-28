using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace CleanYourTVDesktop
{
    public static class IconFactory
    {
        public static UIElement BuildTileEmblem(AppTile tile, bool isAddButton, bool compact)
        {
            double size = compact ? 52 : 68;
            if (isAddButton)
            {
                return BuildAddIcon(size * 0.88);
            }

            string key = ((tile.Name ?? "") + " " + (tile.Target ?? "")).ToLowerInvariant();
            UIElement art = null;

            if (key.Contains("netflix")) art = BuildNetflixIcon(size);
            else if (key.Contains("tv digital") || key.Contains("digital-tv")) art = BuildDigitalTvIcon(size);
            else if (key.Contains("youtube")) art = BuildYouTubeTvIcon(size);
            else if (key.Contains("prime")) art = BuildPrimeVideoIcon(size);
            else if (key.Contains("disney") || key.Contains("hotstar")) art = BuildDisneyPlusIcon(size);
            else if (key.Contains("vidio")) art = BuildVidioIcon(size);
            else if (key.Contains("spotify")) art = BuildSpotifyIcon(size);
            else if (key.Contains("bstation") || key.Contains("bilibili")) art = BuildBstationIcon(size);
            else if (key.Contains("apple tv")) art = BuildAppleTvIcon(size);
            else if (key.Contains("iqiyi") || key.Contains("iq.com")) art = BuildIqiyiIcon(size);
            else if (key.Contains("twitch")) art = BuildTwitchIcon(size);
            else if (key.Contains("plex")) art = BuildPlexIcon(size);
            else if (key.Contains("adb") || key.Contains("cleanyourtv")) art = BuildAdbIcon(size);
            else if (key.Contains("explorer") || key.Contains("file")) art = BuildFolderIcon(size);
            else if (key.Contains("pengaturan") || key.Contains("settings")) art = BuildSettingsIcon(size);
            else art = BuildGenericIcon(tile, size);

            var wrap = new Grid
            {
                Width = size * 1.45,
                Height = size * 1.05,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 12,
                    ShadowDepth = 2,
                    Opacity = 0.35
                }
            };
            wrap.Children.Add(art);
            return wrap;
        }

        private static Canvas MakeCanvas(double viewW, double viewH, double targetH)
        {
            var vb = new Viewbox
            {
                Height = targetH,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            return new Canvas { Width = viewW, Height = viewH };
        }

        private static Viewbox WrapCanvas(Canvas c, double height)
        {
            return new Viewbox
            {
                Height = height,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = c
            };
        }

        // TV Digital icon: crisp TV frame with broadcast signal waves and live dot
        private static UIElement BuildDigitalTvIcon(double size)
        {
            var c = new Canvas { Width = 112, Height = 100 };
            // Broadcast arcs above TV
            c.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 42,20 Q 56,8 70,20"),
                Stroke = Brushes.White, StrokeThickness = 4.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Opacity = 0.9
            });
            c.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 32,12 Q 56,-4 80,12"),
                Stroke = new SolidColorBrush(Color.FromRgb(186, 230, 253)), StrokeThickness = 4.0, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Opacity = 0.72
            });

            var tv = new Rectangle
            {
                Width = 84,
                Height = 56,
                RadiusX = 12,
                RadiusY = 12,
                Stroke = Brushes.White,
                StrokeThickness = 5.5,
                Fill = new SolidColorBrush(Color.FromArgb(46, 0, 0, 0))
            };
            Canvas.SetLeft(tv, 14);
            Canvas.SetTop(tv, 26);
            c.Children.Add(tv);

            var liveDot = new Ellipse { Width = 11, Height = 11, Fill = new SolidColorBrush(Color.FromRgb(255, 77, 79)) };
            Canvas.SetLeft(liveDot, 26);
            Canvas.SetTop(liveDot, 38);
            c.Children.Add(liveDot);

            var lbl = new TextBlock
            {
                Text = "TV",
                FontFamily = UiFactory.UiFont,
                FontSize = 26,
                FontWeight = FontWeights.ExtraBold,
                Foreground = Brushes.White
            };
            Canvas.SetLeft(lbl, 46);
            Canvas.SetTop(lbl, 37);
            c.Children.Add(lbl);

            var stand = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 38,88 L 74,88"),
                Stroke = Brushes.White, StrokeThickness = 5.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            };
            c.Children.Add(stand);
            return WrapCanvas(c, size * 0.92);
        }

        // Authentic folded Netflix "N" ribbon inside dark obsidian app plate for crisp contrast
        private static UIElement BuildNetflixIcon(double size)
        {
            var c = new Canvas { Width = 100, Height = 100 };
            var plate = new Rectangle
            {
                Width = 86,
                Height = 86,
                RadiusX = 22,
                RadiusY = 22,
                Fill = new SolidColorBrush(Color.FromRgb(12, 12, 16)),
                Stroke = new SolidColorBrush(Color.FromArgb(85, 255, 255, 255)),
                StrokeThickness = 2
            };
            Canvas.SetLeft(plate, 7);
            Canvas.SetTop(plate, 7);
            c.Children.Add(plate);

            // Left vertical bar
            var left = new Polygon
            {
                Points = new PointCollection { new Point(28, 19), new Point(43, 19), new Point(43, 81), new Point(28, 78) },
                Fill = new SolidColorBrush(Color.FromRgb(196, 12, 22))
            };
            // Right vertical bar
            var right = new Polygon
            {
                Points = new PointCollection { new Point(57, 19), new Point(72, 19), new Point(72, 78), new Point(57, 81) },
                Fill = new SolidColorBrush(Color.FromRgb(196, 12, 22))
            };
            // Diagonal ribbon
            var diag = new Polygon
            {
                Points = new PointCollection { new Point(28, 19), new Point(43, 19), new Point(72, 78), new Point(57, 81) },
                Fill = new LinearGradientBrush(
                    Color.FromRgb(255, 38, 46),
                    Color.FromRgb(229, 9, 20),
                    new Point(0, 0), new Point(1, 1))
            };
            // Subtle inner dark fold shadow
            var shadow = new Polygon
            {
                Points = new PointCollection { new Point(43, 46), new Point(43, 81), new Point(52, 62) },
                Fill = new SolidColorBrush(Color.FromArgb(120, 0, 0, 0))
            };
            c.Children.Add(left);
            c.Children.Add(right);
            c.Children.Add(shadow);
            c.Children.Add(diag);
            return WrapCanvas(c, size * 0.94);
        }

        // YouTube TV rounded red play pill + TV label
        private static UIElement BuildYouTubeTvIcon(double size)
        {
            var c = new Canvas { Width = 148, Height = 90 };
            var pill = new Rectangle
            {
                Width = 96,
                Height = 68,
                RadiusX = 18,
                RadiusY = 18,
                Fill = Brushes.White
            };
            Canvas.SetLeft(pill, 4);
            Canvas.SetTop(pill, 11);
            c.Children.Add(pill);

            var tri = new Polygon
            {
                Points = new PointCollection { new Point(42, 29), new Point(42, 61), new Point(70, 45) },
                Fill = new SolidColorBrush(Color.FromRgb(239, 35, 60))
            };
            c.Children.Add(tri);

            var tvTxt = new TextBlock
            {
                Text = "TV",
                FontFamily = UiFactory.UiFont,
                FontSize = 36,
                FontWeight = FontWeights.ExtraBold,
                Foreground = Brushes.White
            };
            Canvas.SetLeft(tvTxt, 104);
            Canvas.SetTop(tvTxt, 21);
            c.Children.Add(tvTxt);

            return WrapCanvas(c, size * 0.78);
        }

        // Prime Video wordmark + curved smile arrow
        private static UIElement BuildPrimeVideoIcon(double size)
        {
            var c = new Canvas { Width = 140, Height = 84 };
            var txt = new TextBlock
            {
                Text = "prime",
                FontFamily = UiFactory.UiFont,
                FontSize = 36,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            };
            Canvas.SetLeft(txt, 22);
            Canvas.SetTop(txt, 8);
            c.Children.Add(txt);

            var smile = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 18,54 C 52,78 96,76 122,52"),
                Stroke = Brushes.White,
                StrokeThickness = 6.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            c.Children.Add(smile);

            var arrow = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 109,50 L 124,50 L 120,65"),
                Stroke = Brushes.White,
                StrokeThickness = 5.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round
            };
            c.Children.Add(arrow);

            return WrapCanvas(c, size * 0.80);
        }

        // Disney+ Hotstar orbital arc + sparkle plus (balanced spacing)
        private static UIElement BuildDisneyPlusIcon(double size)
        {
            var c = new Canvas { Width = 160, Height = 88 };
            var arc = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 10,56 C 30,10 108,8 128,44"),
                Stroke = Brushes.White,
                StrokeThickness = 4.2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Opacity = 0.85
            };
            c.Children.Add(arc);

            var txt = new TextBlock
            {
                Text = "Disney",
                FontFamily = new FontFamily("Georgia, Inter, Segoe UI"),
                FontSize = 27,
                FontWeight = FontWeights.Bold,
                FontStyle = FontStyles.Italic,
                Foreground = Brushes.White
            };
            Canvas.SetLeft(txt, 14);
            Canvas.SetTop(txt, 33);
            c.Children.Add(txt);

            var plus = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 134,27 L 134,59 M 118,43 L 150,43"),
                Stroke = new SolidColorBrush(Color.FromRgb(147, 197, 253)),
                StrokeThickness = 6.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            c.Children.Add(plus);

            return WrapCanvas(c, size * 0.82);
        }

        // Vidio vibrant circle ring + play triangle
        private static UIElement BuildVidioIcon(double size)
        {
            var c = new Canvas { Width = 100, Height = 100 };
            var ring = new Ellipse
            {
                Width = 76,
                Height = 76,
                Fill = Brushes.White
            };
            Canvas.SetLeft(ring, 12);
            Canvas.SetTop(ring, 12);
            c.Children.Add(ring);

            var hole = new Ellipse
            {
                Width = 44,
                Height = 44,
                Fill = new SolidColorBrush(Color.FromRgb(237, 28, 36))
            };
            Canvas.SetLeft(hole, 28);
            Canvas.SetTop(hole, 28);
            c.Children.Add(hole);

            var tri = new Polygon
            {
                Points = new PointCollection { new Point(44, 38), new Point(44, 62), new Point(63, 50) },
                Fill = Brushes.White
            };
            c.Children.Add(tri);
            return WrapCanvas(c, size * 0.86);
        }

        // Spotify iconic circle + 3 curved arcs
        private static UIElement BuildSpotifyIcon(double size)
        {
            var c = new Canvas { Width = 100, Height = 100 };
            var circle = new Ellipse
            {
                Width = 84,
                Height = 84,
                Fill = Brushes.White
            };
            Canvas.SetLeft(circle, 8);
            Canvas.SetTop(circle, 8);
            c.Children.Add(circle);

            var green = new SolidColorBrush(Color.FromRgb(29, 185, 84));
            c.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 26,38 C 44,30 62,32 76,41"),
                Stroke = green, StrokeThickness = 7.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            });
            c.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 30,52 C 45,46 60,48 72,55"),
                Stroke = green, StrokeThickness = 6.2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            });
            c.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 34,65 C 46,60 58,62 67,67"),
                Stroke = green, StrokeThickness = 5.0, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            });

            return WrapCanvas(c, size * 0.88);
        }

        // Bstation / Bilibili TV with antennas & eyes
        private static UIElement BuildBstationIcon(double size)
        {
            var c = new Canvas { Width = 104, Height = 100 };
            var ant = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 32,12 L 46,27 M 72,12 L 58,27"),
                Stroke = Brushes.White,
                StrokeThickness = 6,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            c.Children.Add(ant);

            var tv = new Rectangle
            {
                Width = 80,
                Height = 58,
                RadiusX = 14,
                RadiusY = 14,
                Stroke = Brushes.White,
                StrokeThickness = 6,
                Fill = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255))
            };
            Canvas.SetLeft(tv, 12);
            Canvas.SetTop(tv, 26);
            c.Children.Add(tv);

            var eyeL = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 30,49 L 42,53"),
                Stroke = Brushes.White, StrokeThickness = 6, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            };
            var eyeR = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 74,49 L 62,53"),
                Stroke = Brushes.White, StrokeThickness = 6, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            };
            var smile = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 42,67 Q 52,75 62,67"),
                Stroke = Brushes.White, StrokeThickness = 4.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            };
            c.Children.Add(eyeL);
            c.Children.Add(eyeR);
            c.Children.Add(smile);
            return WrapCanvas(c, size * 0.88);
        }

        // Apple TV+ sleek minimal mark
        private static UIElement BuildAppleTvIcon(double size)
        {
            var c = new Canvas { Width = 132, Height = 82 };
            var frame = new Rectangle
            {
                Width = 114,
                Height = 68,
                RadiusX = 16,
                RadiusY = 16,
                Stroke = new SolidColorBrush(Color.FromArgb(190, 255, 255, 255)),
                StrokeThickness = 3.5,
                Fill = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255))
            };
            Canvas.SetLeft(frame, 9);
            Canvas.SetTop(frame, 7);
            c.Children.Add(frame);

            var txt = new TextBlock
            {
                Text = "tv+",
                FontFamily = UiFactory.UiFont,
                FontSize = 38,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White
            };
            Canvas.SetLeft(txt, 34);
            Canvas.SetTop(txt, 14);
            c.Children.Add(txt);
            return WrapCanvas(c, size * 0.80);
        }

        // iQIYI rounded pill + tilted play dot
        private static UIElement BuildIqiyiIcon(double size)
        {
            var c = new Canvas { Width = 128, Height = 76 };
            var pill = new Rectangle
            {
                Width = 116,
                Height = 60,
                RadiusX = 18,
                RadiusY = 18,
                Fill = Brushes.White
            };
            Canvas.SetLeft(pill, 6);
            Canvas.SetTop(pill, 8);
            c.Children.Add(pill);

            var txt = new TextBlock
            {
                Text = "iQIYI",
                FontFamily = UiFactory.UiFont,
                FontSize = 31,
                FontWeight = FontWeights.Black,
                Foreground = new SolidColorBrush(Color.FromRgb(0, 178, 48))
            };
            Canvas.SetLeft(txt, 22);
            Canvas.SetTop(txt, 16);
            c.Children.Add(txt);
            return WrapCanvas(c, size * 0.72);
        }

        // Twitch jagged purple chat bubble
        private static UIElement BuildTwitchIcon(double size)
        {
            var c = new Canvas { Width = 100, Height = 100 };
            var bubble = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 20,12 L 86,12 L 86,58 L 66,78 L 50,78 L 36,92 L 36,78 L 16,78 L 16,22 Z"),
                Fill = Brushes.White
            };
            c.Children.Add(bubble);

            var purple = new SolidColorBrush(Color.FromRgb(145, 70, 255));
            var inner = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 28,20 L 78,20 L 78,54 L 62,70 L 44,70 L 34,80 L 34,70 L 24,70 L 24,24 Z"),
                Fill = purple
            };
            c.Children.Add(inner);

            var e1 = new Rectangle { Width = 8, Height = 22, RadiusX = 2, RadiusY = 2, Fill = Brushes.White };
            Canvas.SetLeft(e1, 44); Canvas.SetTop(e1, 32);
            var e2 = new Rectangle { Width = 8, Height = 22, RadiusX = 2, RadiusY = 2, Fill = Brushes.White };
            Canvas.SetLeft(e2, 62); Canvas.SetTop(e2, 32);
            c.Children.Add(e1);
            c.Children.Add(e2);
            return WrapCanvas(c, size * 0.88);
        }

        // Plex golden chevron mark
        private static UIElement BuildPlexIcon(double size)
        {
            var c = new Canvas { Width = 100, Height = 100 };
            var chev = new Polygon
            {
                Points = new PointCollection
                {
                    new Point(32, 14),
                    new Point(54, 14),
                    new Point(78, 50),
                    new Point(54, 86),
                    new Point(32, 86),
                    new Point(56, 50)
                },
                Fill = Brushes.White
            };
            c.Children.Add(chev);
            return WrapCanvas(c, size * 0.86);
        }

        // CleanYourTV ADB chip/TV shield icon
        private static UIElement BuildAdbIcon(double size)
        {
            var c = new Canvas { Width = 104, Height = 100 };
            var tv = new Rectangle
            {
                Width = 76,
                Height = 52,
                RadiusX = 11,
                RadiusY = 11,
                Stroke = Brushes.White,
                StrokeThickness = 5.5,
                Fill = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255))
            };
            Canvas.SetLeft(tv, 14); Canvas.SetTop(tv, 18);
            c.Children.Add(tv);

            var stand = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 52,70 L 52,82 M 34,82 L 70,82"),
                Stroke = Brushes.White, StrokeThickness = 5.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            };
            c.Children.Add(stand);

            // Spark / broom clean glyph inside TV
            var check = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 36,44 L 47,55 L 68,33"),
                Stroke = new SolidColorBrush(Color.FromRgb(167, 243, 208)),
                StrokeThickness = 6.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round
            };
            c.Children.Add(check);
            return WrapCanvas(c, size * 0.90);
        }

        // Crisp Folder vector icon
        private static UIElement BuildFolderIcon(double size)
        {
            var c = new Canvas { Width = 104, Height = 92 };
            var back = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 10,24 Q 10,14 20,14 L 42,14 L 50,24 L 84,24 Q 94,24 94,34 L 94,72 Q 94,82 84,82 L 20,82 Q 10,82 10,72 Z"),
                Fill = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255))
            };
            var front = new Rectangle
            {
                Width = 84,
                Height = 46,
                RadiusX = 10,
                RadiusY = 10,
                Fill = Brushes.White
            };
            Canvas.SetLeft(front, 10);
            Canvas.SetTop(front, 36);
            c.Children.Add(back);
            c.Children.Add(front);
            return WrapCanvas(c, size * 0.80);
        }

        // Crisp Gear Settings icon
        private static UIElement BuildSettingsIcon(double size)
        {
            var ic = UiFactory.MakeIcon("\uE713", size * 0.86, Colors.White, 0.96);
            return ic;
        }

        // Add button circle + plus
        private static UIElement BuildAddIcon(double size)
        {
            var c = new Canvas { Width = 80, Height = 80 };
            var ring = new Ellipse
            {
                Width = 66,
                Height = 66,
                Stroke = new SolidColorBrush(Color.FromArgb(145, 255, 255, 255)),
                StrokeThickness = 2.8,
                Fill = new SolidColorBrush(Color.FromArgb(22, 255, 255, 255))
            };
            Canvas.SetLeft(ring, 7); Canvas.SetTop(ring, 7);
            c.Children.Add(ring);

            var plus = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 40,24 L 40,56 M 24,40 L 56,40"),
                Stroke = Brushes.White,
                StrokeThickness = 4.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            c.Children.Add(plus);
            return WrapCanvas(c, size);
        }

        // Fallback custom app badge
        private static UIElement BuildGenericIcon(AppTile tile, double size)
        {
            string code = string.IsNullOrWhiteSpace(tile.BadgeText)
                ? (tile.Name ?? "AP").Substring(0, Math.Min(2, (tile.Name ?? "AP").Length)).ToUpperInvariant()
                : tile.BadgeText.ToUpperInvariant();

            var box = new Border
            {
                MinWidth = size * 0.95,
                Height = size * 0.90,
                CornerRadius = new CornerRadius(18),
                Background = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(95, 255, 255, 255)),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(14, 4, 14, 4),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = UiFactory.MakeText(code, size * 0.44, Colors.White, FontWeights.Bold, 0.98)
            };
            ((TextBlock)box.Child).HorizontalAlignment = HorizontalAlignment.Center;
            ((TextBlock)box.Child).VerticalAlignment = VerticalAlignment.Center;
            return box;
        }
    }
}
