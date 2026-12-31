using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Sill;

sealed class NodBubble : ClearWindow
{
    readonly TextBlock text = new();
    readonly Border box = new();
    string raw = "";
    static readonly FontFamily Face = new("Microsoft YaHei UI, Yu Gothic UI, Segoe UI");
    static readonly Typeface Type = new(Face, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    public double WidthDip { get; private set; } = 120;
    public double HeightDip { get; private set; } = 60;
    public double FontDip { get; private set; }
    public string TextValue => raw;

    public NodBubble() : base(Native.WS_EX_TRANSPARENT)
    {
        IsHitTestVisible = false;
        text.TextWrapping = TextWrapping.Wrap;
        text.TextAlignment = TextAlignment.Left;
        text.Foreground = new SolidColorBrush(Color.FromRgb(0x4A, 0x2A, 0x22));
        text.FontWeight = FontWeights.Normal;
        text.FontFamily = Face;
        box.Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xFD, 0xF8));
        box.BorderBrush = new SolidColorBrush(Color.FromRgb(0x4A, 0x2A, 0x22));
        box.BorderThickness = new Thickness(2);
        box.CornerRadius = new CornerRadius(12);
        box.Padding = new Thickness(12, 8, 12, 8);
        box.Child = text;
        box.HorizontalAlignment = HorizontalAlignment.Stretch;
        box.VerticalAlignment = VerticalAlignment.Stretch;
        Content = box;
    }

    public void SetText(string s, double fontDip, double maxTextDip)
    {
        raw = s;
        var shown = Regex.Replace(s, @"[A-Za-z0-9_./\\:\-+=?&%#@~]{13,}", m =>
        {
            var v = m.Value;
            var sb = new StringBuilder(v.Length + v.Length / 10 + 1);
            for (int i = 0; i < v.Length; i++)
            {
                if (i > 0 && i % 10 == 0) sb.Append('\u200B');
                sb.Append(v[i]);
            }
            return sb.ToString();
        });
        text.Text = shown;
        text.FontSize = fontDip;
        FontDip = fontDip;
        text.LineHeight = Math.Round(fontDip * 1.36);
        text.MaxWidth = Math.Max(80, maxTextDip);
        var ft = new FormattedText(shown, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Type, fontDip, Brushes.Black, 1.0)
        {
            MaxTextWidth = text.MaxWidth,
            LineHeight = Math.Round(fontDip * 1.36),
        };
        WidthDip = Math.Max(96, Math.Ceiling(Math.Min(text.MaxWidth, ft.WidthIncludingTrailingWhitespace) + 24 + 4));
        HeightDip = Math.Max(fontDip * 2.0, Math.Ceiling(ft.Height + 16 + 4));
    }

    public void ShowAt(Rc r)
    {
        bool was = IsVisible;
        if (!was) Show();
        SetFrame(r);
        if (!was) Order(Native.HWND_TOPMOST);
    }

    public void HideBubble()
    {
        if (IsVisible) Hide();
    }
}
