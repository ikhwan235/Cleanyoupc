using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace CleanYourTVDesktop
{
    public static class UiFactory
    {
        public static readonly FontFamily UiFont = new FontFamily("Inter, Segoe UI");
        public static readonly FontFamily IconFont = new FontFamily("Segoe MDL2 Assets");

        public static TextBlock MakeText(string text, double size, Color color, FontWeight weight, double opacity = 1.0)
        {
            return new TextBlock
            {
                Text = text ?? "",
                FontFamily = UiFont,
                FontSize = size,
                FontWeight = weight,
                Foreground = new SolidColorBrush(SystemHelper.ColorWithAlpha(color, opacity)),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
        }

        public static TextBlock MakeIcon(string glyph, double size, Color color, double opacity = 1.0)
        {
            return new TextBlock
            {
                Text = glyph ?? "",
                FontFamily = IconFont,
                FontSize = size,
                Foreground = new SolidColorBrush(SystemHelper.ColorWithAlpha(color, opacity)),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
        }

        public static Border MakeGlassPillButton(string glyph, string label, RoutedEventHandler onClick, double height = 38, bool isPrimary = false, Color? accentColor = null)
        {
            Color accent = accentColor.HasValue ? accentColor.Value : SystemHelper.ParseHexColor("#38BDF8", Colors.DeepSkyBlue);
            Color baseBg = isPrimary ? SystemHelper.ColorWithAlpha(accent, 0.28) : Color.FromArgb(46, 255, 255, 255);
            Color hoverBg = isPrimary ? SystemHelper.ColorWithAlpha(accent, 0.44) : Color.FromArgb(84, 255, 255, 255);
            Color baseBorder = isPrimary ? SystemHelper.ColorWithAlpha(accent, 0.72) : Color.FromArgb(62, 255, 255, 255);
            Color hoverBorder = isPrimary ? SystemHelper.ColorWithAlpha(accent, 0.96) : Color.FromArgb(140, 255, 255, 255);

            var panel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(string.IsNullOrEmpty(label) ? 11 : 14, 0, string.IsNullOrEmpty(label) ? 11 : 15, 0)
            };

            if (!string.IsNullOrEmpty(glyph))
            {
                var ic = MakeIcon(glyph, 14, Colors.White, 0.94);
                if (!string.IsNullOrEmpty(label)) ic.Margin = new Thickness(0, 0, 8, 0);
                panel.Children.Add(ic);
            }
            if (!string.IsNullOrEmpty(label))
            {
                var tb = MakeText(label, 12.5, Colors.White, FontWeights.Medium, 0.95);
                tb.VerticalAlignment = VerticalAlignment.Center;
                panel.Children.Add(tb);
            }

            var border = new Border
            {
                Height = height,
                CornerRadius = new CornerRadius(height / 2.0),
                Background = new SolidColorBrush(baseBg),
                BorderBrush = new SolidColorBrush(baseBorder),
                BorderThickness = new Thickness(1),
                Child = panel,
                Cursor = Cursors.Hand,
                Focusable = true,
                FocusVisualStyle = null,
                SnapsToDevicePixels = true
            };

            border.MouseEnter += (s, e) =>
            {
                border.Background = new SolidColorBrush(hoverBg);
                border.BorderBrush = new SolidColorBrush(hoverBorder);
            };
            border.MouseLeave += (s, e) =>
            {
                if (!border.IsFocused)
                {
                    border.Background = new SolidColorBrush(baseBg);
                    border.BorderBrush = new SolidColorBrush(baseBorder);
                }
            };
            border.GotFocus += (s, e) =>
            {
                border.Background = new SolidColorBrush(hoverBg);
                border.BorderBrush = new SolidColorBrush(Colors.White);
            };
            border.LostFocus += (s, e) =>
            {
                border.Background = new SolidColorBrush(baseBg);
                border.BorderBrush = new SolidColorBrush(baseBorder);
            };
            border.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (onClick != null) onClick(border, new RoutedEventArgs());
            };
            border.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter || e.Key == Key.Space)
                {
                    e.Handled = true;
                    if (onClick != null) onClick(border, new RoutedEventArgs());
                }
            };
            return border;
        }

        public static Border MakeActionButton(string label, string glyph, Color bg, Color hoverBg, Color fg, Action onClick, double height = 36, bool outlined = false)
        {
            var sp = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(14, 0, 14, 0)
            };
            if (!string.IsNullOrEmpty(glyph))
            {
                var ic = MakeIcon(glyph, 13, fg, 0.95);
                ic.Margin = new Thickness(0, 0, 7, 0);
                sp.Children.Add(ic);
            }
            var tb = MakeText(label, 12.5, fg, FontWeights.SemiBold, 0.98);
            tb.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(tb);

            var border = new Border
            {
                Height = height,
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(outlined ? Color.FromArgb(24, 255, 255, 255) : bg),
                BorderBrush = new SolidColorBrush(outlined ? SystemHelper.ColorWithAlpha(bg, 0.7) : Color.FromArgb(35, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Child = sp,
                Cursor = Cursors.Hand,
                SnapsToDevicePixels = true
            };

            border.MouseEnter += (s, e) =>
            {
                border.Background = new SolidColorBrush(hoverBg);
            };
            border.MouseLeave += (s, e) =>
            {
                border.Background = new SolidColorBrush(outlined ? Color.FromArgb(24, 255, 255, 255) : bg);
            };
            border.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (onClick != null && border.IsEnabled) onClick();
            };
            return border;
        }

        public static TextBox MakeDarkTextBox(string text, double width = double.NaN)
        {
            var tb = new TextBox
            {
                Text = text ?? "",
                FontFamily = UiFont,
                FontSize = 13,
                Foreground = Brushes.White,
                CaretBrush = Brushes.White,
                Background = new SolidColorBrush(Color.FromArgb(210, 18, 22, 32)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(80, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(11, 8, 11, 8),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            if (!double.IsNaN(width)) tb.Width = width;
            return tb;
        }

        public static Border MakeBadge(string text, Color accent)
        {
            return new Border
            {
                CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(SystemHelper.ColorWithAlpha(accent, 0.20)),
                BorderBrush = new SolidColorBrush(SystemHelper.ColorWithAlpha(accent, 0.55)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(7, 2, 7, 2),
                VerticalAlignment = VerticalAlignment.Center,
                Child = MakeText(text, 10.5, accent, FontWeights.SemiBold, 0.98)
            };
        }

        public static void AnimateOpacity(UIElement el, double to, int durationMs)
        {
            var anim = new DoubleAnimation(to, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            el.BeginAnimation(UIElement.OpacityProperty, anim);
        }

        public static void AnimateScale(ScaleTransform st, double to, int durationMs)
        {
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var ax = new DoubleAnimation(to, TimeSpan.FromMilliseconds(durationMs)) { EasingFunction = ease };
            var ay = new DoubleAnimation(to, TimeSpan.FromMilliseconds(durationMs)) { EasingFunction = ease };
            st.BeginAnimation(ScaleTransform.ScaleXProperty, ax);
            st.BeginAnimation(ScaleTransform.ScaleYProperty, ay);
        }

        public static void AnimateTranslateY(TranslateTransform tt, double to, int durationMs)
        {
            var anim = new DoubleAnimation(to, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            tt.BeginAnimation(TranslateTransform.YProperty, anim);
        }

        public static void ApplyDarkWindowResources(Application app)
        {
            // Minimal dark scrollbar style via ResourceDictionary XAML string
            string xaml =
                "<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>" +
                "<Style TargetType='ScrollBar'>" +
                "  <Setter Property='Width' Value='7'/>" +
                "  <Setter Property='Background' Value='Transparent'/>" +
                "  <Setter Property='Template'>" +
                "    <Setter.Value>" +
                "      <ControlTemplate TargetType='ScrollBar'>" +
                "        <Grid Background='Transparent'>" +
                "          <Track Name='PART_Track' IsDirectionReversed='true'>" +
                "            <Track.Thumb>" +
                "              <Thumb>" +
                "                <Thumb.Template>" +
                "                  <ControlTemplate TargetType='Thumb'>" +
                "                    <Border CornerRadius='3.5' Background='#40FFFFFF' Margin='1'/>" +
                "                  </ControlTemplate>" +
                "                </Thumb.Template>" +
                "              </Thumb>" +
                "            </Track.Thumb>" +
                "          </Track>" +
                "        </Grid>" +
                "      </ControlTemplate>" +
                "    </Setter.Value>" +
                "  </Setter>" +
                "</Style>" +
                "</ResourceDictionary>";
            try
            {
                var rd = (ResourceDictionary)System.Windows.Markup.XamlReader.Parse(xaml);
                app.Resources.MergedDictionaries.Add(rd);
            }
            catch { }
        }
    }
}
