namespace OpnCodex;

public partial class Main
{
    readonly Brush originalBackground;
    static readonly Dictionary<string, SolidColorBrush> colors = new();
    static bool daylight;
    double uiScale = 1;
    static Color Tone(string hex)
    {
        Color c = (Color)ColorConverter.ConvertFromString(hex);
        if (!daylight)
            return c;
        int light = (c.R * 3 + c.G * 6 + c.B) / 10;
        int chroma = Math.Max(Math.Max(c.R, c.G), c.B) - Math.Min(Math.Min(c.R, c.G), c.B);
        if (chroma > 45)
        {
            if (light < 135 || hex == "#316AC4")
                return c;
            return Color.FromArgb(c.A, (byte)(c.R * .61), (byte)(c.G * .61), (byte)(c.B * .61));
        }
        int level = light <= 100 ? Math.Clamp(276 - light, 172, 255) : Math.Clamp(250 - light, 28, 102);
        return Color.FromArgb(c.A, (byte)level, (byte)level, (byte)level);
    }
    static SolidColorBrush ColorOf(string hex)
    {
        if (!colors.TryGetValue(hex, out var brush) || brush.IsFrozen && brush.Color != Tone(hex))
            colors[hex] = brush = new SolidColorBrush(Tone(hex));
        return brush;
    }
    void ApplyPalette()
    {
        var theme = Pref("theme");
        daylight = theme == "Light" || theme == "System" && Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 1;
        foreach (var pair in colors.ToArray())
            if (!pair.Value.IsFrozen)
                pair.Value.Color = Tone(pair.Key);
        foreach (var code in "F3F3F3 CECDCD 494747 61A19D9B 2C2B2B 353030 454444 939292 A5A4A4 999 363434 FFFFFF 86B6F9 645486 A39F9F 969292 D9D8D8 181818 222 262626 969393 353434 AAA7A7 F6F5F5 316AC4 A6A3A3 BDBBBB FF8234 2D2C2C C3BFBF 434141 969494 464646 A1A1A1 9D9D9D 8EC7FF BAB7B7 464444 0089FF".Split(' '))
            Resources["opn" + code] = ColorOf("#" + code);
        Background = daylight ? new SolidColorBrush(Color.FromRgb(245, 245, 245)) : originalBackground;
        uiScale = Pref("zoom") switch
        {
            "125%" => 1.25,
            "110%" => 1.1,
            "90%" => .9,
            _ => 1
        };
        shell.LayoutTransform = new ScaleTransform(uiScale, uiScale);
        fly.PopupAnimation = tune.PopupAnimation = Enabled("reduceMotion") ? System.Windows.Controls.Primitives.PopupAnimation.None : System.Windows.Controls.Primitives.PopupAnimation.Fade;
    }
}
