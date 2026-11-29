namespace Chrono;

static class Ui
{
    const int BlockHeight = 11;
    const int MaxLapRows = 6;

    public static void Draw(Canvas c, App app, double now)
    {
        var theme = ThemeOf(app);
        app.Reels.Update(ClockText(app), now);

        if (c.Width < 48 || c.Height < 14)
        {
            DrawCompact(c, app, theme, now);
            return;
        }

        var laps = app.Mode == Mode.Stopwatch ? app.Stopwatch.Laps.Count : 0;
        var lapRows = laps == 0 ? 0 : Math.Min(laps, MaxLapRows) + 3;
        if (c.Height - lapRows < 15)
        {
            lapRows = 0;
        }

        var height = c.Height - lapRows;
        DrawMain(c, app, theme, now, height);
        if (lapRows > 0)
        {
            DrawLaps(c, app, height, lapRows);
        }
    }

    public static string Title(App app)
    {
        if (app.Mode == Mode.Stopwatch)
        {
            var sw = app.Stopwatch;
            var paused = !sw.Running && sw.Elapsed > TimeSpan.Zero;
            return $"⏱ {Format.Clock(sw.Elapsed)} · stopwatch{(paused ? " (paused)" : "")}";
        }

        var timer = app.Timer;
        return timer.Done
            ? "⏰ time's up"
            : $"⏳ {Format.Clock(timer.Remaining, true)} · timer{(timer.Paused ? " (paused)" : "")}";
    }

    static Theme ThemeOf(App app) =>
        app.Mode == Mode.Stopwatch ? Theme.Stopwatch : app.Timer.Done ? Theme.TimesUp : Theme.Timer;

    static string ClockText(App app) =>
        app.Mode == Mode.Stopwatch ? Format.Clock(app.Stopwatch.Elapsed) : Format.Clock(app.Timer.Remaining, true);

    static void DrawMain(Canvas c, App app, Theme theme, double now, int height)
    {
        var border = Accent(app, theme, now);
        c.Box(0, 0, c.Width, height, border);
        var x = c.Tab(2, 0, true, border, ("chrono", Palette.Bright, true));

        var (sw, timer) = app.Mode == Mode.Stopwatch ? (theme.A, Palette.Dim) : (Palette.Dim, theme.A);
        x = c.Tab(x + 1, 0, true, border,
            ("stopwatch", sw, app.Mode == Mode.Stopwatch), (" · ", Palette.Muted, false), ("timer", timer, app.Mode == Mode.Timer));

        var time = DateTime.Now.ToString("HH:mm:ss");
        var timeStart = c.Width - 3 - (time.Length + 2);
        if (timeStart > x + 1)
        {
            c.Tab(timeStart, 0, true, border, (time, Palette.Text, false));
        }

        var top = 1 + (height - 2 - BlockHeight) / 2;
        DrawLabel(c, app, theme, now, top);
        DrawClock(c, app, theme, now, top + 2);
        if (app.Mode == Mode.Timer)
        {
            DrawMeter(c, app.Timer, theme, top + 2 + BigFont.Height + 1);
            DrawTimerInfo(c, app, theme, top + 2 + BigFont.Height + 2);
        }
        else
        {
            DrawStopwatchInfo(c, app, theme, top + 2 + BigFont.Height + 1);
        }

        DrawKeys(c, app, height - 1, border);
    }

    static void DrawLabel(Canvas c, App app, Theme theme, double now, int y)
    {
        const string separator = "  ·  ";
        var name = string.Join("   ", theme.Name.ToUpperInvariant().Split(' ').Select(word => string.Join(' ', word.AsEnumerable())));
        var (status, statusColor) = Status(app, theme);
        var x = (c.Width - (3 + name.Length + separator.Length + status.Length)) / 2;

        if (Paused(app))
        {
            c.Put(x, y, '‖', Palette.Amber.Scale(0.6 + 0.4 * Wave(now, 1.6)), true);
        }
        else if (app.AlarmStart is not null)
        {
            c.Put(x, y, '◆', (int)(now * 4) % 2 == 0 ? theme.A : theme.B, true);
        }
        else
        {
            c.Put(x, y, '●', Running(app) ? theme.A.Scale(0.45 + 0.55 * Wave(now, 2.4)) : Palette.Muted);
        }

        x += 3;
        for (var i = 0; i < name.Length; i++)
        {
            c.Put(x + i, y, name[i], theme.At(i / Math.Max(1.0, name.Length - 1)), true);
        }

        x += name.Length;
        c.Text(x, y, separator, Palette.Muted);
        c.Text(x + separator.Length, y, status, statusColor, Paused(app));
    }

    static (string Text, Rgb Color) Status(App app, Theme theme)
    {
        if (app.Mode == Mode.Stopwatch)
        {
            var sw = app.Stopwatch;
            return sw.Running ? ("running", Palette.Dim) : sw.Elapsed > TimeSpan.Zero ? ("paused", Palette.Amber) : ("ready", Palette.Dim);
        }

        var timer = app.Timer;
        return timer.Done ? ("done", theme.A) : timer.Running ? ("running", Palette.Dim) : timer.Paused ? ("paused", Palette.Amber) : ("ready", Palette.Dim);
    }

    static void DrawClock(Canvas c, App app, Theme theme, double now, int y)
    {
        var reels = app.Reels;
        var fraction = app.Mode == Mode.Stopwatch ? Format.Hundredths(app.Stopwatch.Elapsed) : "";
        var x = (c.Width - reels.Width - (fraction.Length > 0 ? fraction.Length + 1 : 0)) / 2;
        var level = Level(app, now);
        var width = Math.Max(1, reels.Width - 1);

        reels.Draw(c, x, y, now, (r, i) => theme.At(0.65 * r / (BigFont.Height - 1) + 0.35 * i / width).Scale(level));
        if (fraction.Length > 0)
        {
            c.Text(x + reels.Width + 1, y + BigFont.Height - 2, fraction, theme.B.Scale(level), true);
        }
    }

    static void DrawMeter(Canvas c, TimerMode timer, Theme theme, int y)
    {
        var width = Math.Clamp(c.Width - 26, 20, 60);
        var percent = $"{(int)(timer.Progress * 100),3}%";
        var x = (c.Width - width - 1 - percent.Length) / 2;
        DrawMeterBar(c, timer, theme, x, y, width);
        c.Text(x + width + 1, y, percent, Palette.Text);
    }

    static void DrawMeterBar(Canvas c, TimerMode timer, Theme theme, int x, int y, int width)
    {
        var filled = timer.Progress * width;
        for (var i = 0; i < width; i++)
        {
            var lit = Math.Clamp(filled - i, 0, 1);
            c.Put(x + i, y, '■', Rgb.Lerp(Palette.Faint, theme.At(i / Math.Max(1.0, width - 1)), lit));
        }
    }

    static void DrawTimerInfo(Canvas c, App app, Theme theme, int y)
    {
        var timer = app.Timer;
        var length = Format.Short(timer.Duration);
        if (timer.Done)
        {
            Centered(c, y,
                ($"+{Format.Clock(timer.Overtime)}", theme.A),
                (" over", Palette.Dim),
                (app.AlarmStart is null ? "  ·  r to reset" : "  ·  any key stops the alarm", Palette.Dim));
        }
        else if (timer.Running)
        {
            Centered(c, y, ("ends ", Palette.Dim), ((DateTime.Now + timer.Remaining).ToString("HH:mm"), Palette.Text), ($"  ·  {length} timer", Palette.Dim));
        }
        else if (timer.Paused)
        {
            Centered(c, y, (Format.Short(timer.Remaining), Palette.Text), ($" left of {length}  ·  space to resume", Palette.Dim));
        }
        else
        {
            Centered(c, y, ($"{length} timer", Palette.Text), ("  ·  space to start  ·  +/- to change", Palette.Dim));
        }
    }

    static void DrawStopwatchInfo(Canvas c, App app, Theme theme, int y)
    {
        var sw = app.Stopwatch;
        var lengths = sw.LapLengths.ToList();
        if (lengths.Count > 0)
        {
            Centered(c, y,
                ($"lap {lengths.Count + 1}", theme.A),
                ("  ·  last ", Palette.Dim), (Format.Precise(lengths[^1]), Palette.Text),
                ("  ·  best ", Palette.Dim), (Format.Precise(lengths.Min()), Palette.Green));
        }
        else if (sw.Elapsed == TimeSpan.Zero)
        {
            Centered(c, y, ("space to start  ·  l for a lap", Palette.Dim));
        }
        else if (sw.Running)
        {
            Centered(c, y, ("l for a lap", Palette.Dim));
        }
    }

    static void DrawLaps(Canvas c, App app, int y, int h)
    {
        var sw = app.Stopwatch;
        var lengths = sw.LapLengths.ToList();
        TimeSpan? best = lengths.Count > 1 ? lengths.Min() : null;
        TimeSpan? slowest = lengths.Count > 1 ? lengths.Max() : null;

        c.Box(0, y, c.Width, h, Palette.Border);
        c.Tab(2, y, true, Palette.Border, ("laps", Palette.Bright, true), ($" {lengths.Count}", Palette.Dim, false));
        const int x = 3;
        c.Text(x, y + 1, "lap", Palette.Dim);
        c.Text(x + 8, y + 1, "time", Palette.Dim);
        c.Text(x + 22, y + 1, "total", Palette.Dim);

        for (var row = 0; row < h - 3 && row < lengths.Count; row++)
        {
            var n = lengths.Count - 1 - row;
            var (tag, color) = lengths[n] == best ? ("best", Palette.Green) : lengths[n] == slowest ? ("slowest", Palette.Rose) : ("", Palette.Text);
            c.Text(x, y + 2 + row, $"#{n + 1}", Palette.Dim);
            c.Text(x + 8, y + 2 + row, Format.Precise(lengths[n]), color);
            c.Text(x + 22, y + 2 + row, Format.Precise(sw.Laps[n]), Palette.Dim);
            c.Text(x + 36, y + 2 + row, tag, color);
        }
    }

    static void DrawKeys(Canvas c, App app, int y, Rgb border)
    {
        var muted = app.Muted ? "unmute" : "mute";
        (string Key, string Label)[] keys = app.AlarmStart is not null
            ? [("any key", "stop the alarm"), ("q", "quit")]
            : app.Mode == Mode.Stopwatch
                ? [("space", app.Stopwatch.Running ? "stop" : "start"), ("l", "lap"), ("r", "reset"), ("tab", "timer"), ("m", muted), ("q", "quit")]
                : [("space", app.Timer.Running ? "pause" : "start"), ("+/-", "1 min"), ("←/→", "10 s"), ("r", "reset"), ("tab", "stopwatch"), ("m", muted), ("q", "quit")];

        var x = 2;
        foreach (var (key, label) in keys)
        {
            if (x + key.Length + label.Length + 3 > c.Width - 2)
            {
                break;
            }

            x = c.Tab(x, y, false, border, (key, Palette.Bright, true), (" " + label, Palette.Dim, false)) + 1;
        }
    }

    static void DrawCompact(Canvas c, App app, Theme theme, double now)
    {
        var mid = c.Height / 2;
        c.Box(0, 0, c.Width, c.Height, Accent(app, theme, now));
        var (status, statusColor) = Status(app, theme);
        Centered(c, mid - 1, (theme.Name.ToUpperInvariant(), theme.A), (" · " + status, statusColor));
        var clock = ClockText(app) + (app.Mode == Mode.Stopwatch ? Format.Hundredths(app.Stopwatch.Elapsed) : "");
        Centered(c, mid, (clock, Palette.Bright.Scale(Level(app, now))));
        if (app.Mode == Mode.Timer && c.Width > 8)
        {
            DrawMeterBar(c, app.Timer, theme, 3, mid + 1, c.Width - 6);
        }
    }

    static bool Running(App app) => app.Mode == Mode.Stopwatch ? app.Stopwatch.Running : app.Timer.Running;

    static bool Paused(App app) =>
        app.Mode == Mode.Stopwatch ? !app.Stopwatch.Running && app.Stopwatch.Elapsed > TimeSpan.Zero : app.Timer.Paused;

    // Paused dims the clock and makes it pulse; the alarm makes it flash.
    static double Level(App app, double now) =>
        app.AlarmStart is not null && app.Mode == Mode.Timer ? ((int)(now * 4) % 2 == 0 ? 1 : 0.35)
        : Paused(app) ? 0.45 + 0.3 * Wave(now, 2.2)
        : 1;

    static Rgb Accent(App app, Theme theme, double now) =>
        app.AlarmStart is not null ? ((int)(now * 5) % 2 == 0 ? theme.A : theme.B) : Rgb.Lerp(Palette.Border, theme.A, 0.45);

    static void Centered(Canvas c, int y, params (string Text, Rgb Color)[] parts)
    {
        var x = (c.Width - parts.Sum(p => p.Text.Length)) / 2;
        foreach (var (text, color) in parts)
        {
            c.Text(x, y, text, color);
            x += text.Length;
        }
    }

    static double Wave(double t, double period) => 0.5 + 0.5 * Math.Sin(t * Math.Tau / period);
}
