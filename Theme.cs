namespace Chrono;

sealed record Theme(string Name, Rgb A, Rgb B)
{
    public static readonly Theme Stopwatch = new("stopwatch", Rgb.Hex("#59E3E3"), Rgb.Hex("#7AA2FF"));
    public static readonly Theme Timer = new("timer", Rgb.Hex("#FAB795"), Rgb.Hex("#E95678"));
    public static readonly Theme TimesUp = new("time's up", Rgb.Hex("#FFC857"), Rgb.Hex("#FF2E63"));

    public Rgb At(double t) => Rgb.Lerp(A, B, t);
}

static class Palette
{
    public static readonly Rgb Bright = Rgb.Hex("#F0F6FC");
    public static readonly Rgb Text = Rgb.Hex("#C9D1D9");
    public static readonly Rgb Dim = Rgb.Hex("#7D8590");
    public static readonly Rgb Muted = Rgb.Hex("#484F58");
    public static readonly Rgb Faint = Rgb.Hex("#2A2F37");
    public static readonly Rgb Border = Rgb.Hex("#3D444D");
    public static readonly Rgb Amber = Rgb.Hex("#FFC857");
    public static readonly Rgb Green = Rgb.Hex("#29D398");
    public static readonly Rgb Rose = Rgb.Hex("#E95678");
}

static class Format
{
    // The big clock: MM:SS, or H:MM:SS from an hour up. The timer rounds up so it shows 00:00 only when it's done.
    public static string Clock(TimeSpan span, bool roundUp = false)
    {
        var total = (long)(roundUp ? Math.Ceiling(span.TotalSeconds) : Math.Floor(span.TotalSeconds));
        var (h, m, s) = (total / 3600, total / 60 % 60, total % 60);
        return h > 0 ? $"{h}:{m:00}:{s:00}" : $"{m:00}:{s:00}";
    }

    public static string Hundredths(TimeSpan span) => $".{span.Milliseconds / 10:00}";

    public static string Precise(TimeSpan span) => Clock(span) + Hundredths(span);

    public static string Short(TimeSpan span)
    {
        if (span.TotalSeconds < 60)
        {
            return $"{(int)Math.Round(span.TotalSeconds)}s";
        }

        if (span.TotalHours >= 1)
        {
            return span.Minutes == 0 ? $"{(int)span.TotalHours}h" : $"{(int)span.TotalHours}h {span.Minutes}m";
        }

        return span.Seconds == 0 ? $"{(int)span.TotalMinutes}m" : $"{(int)span.TotalMinutes}m {span.Seconds}s";
    }
}
