using System.Diagnostics;

namespace Chrono;

enum Mode { Stopwatch, Timer }

static class Clock
{
    // Monotonic seconds; doesn't jump when the wall clock does.
    public static double Now => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
}

sealed class App(Settings settings)
{
    public Mode Mode { get; set; } = settings.Timer is null ? Mode.Stopwatch : Mode.Timer;
    public StopwatchMode Stopwatch { get; } = new();
    public TimerMode Timer { get; } = new(settings.Timer ?? TimeSpan.FromMinutes(5));
    public Reels Reels { get; } = new();
    public bool Muted { get; set; } = settings.Mute;

    // When the timer went off, while the alarm is still ringing.
    public double? AlarmStart { get; set; }
}

sealed class StopwatchMode
{
    double startedAt;
    TimeSpan banked;

    public bool Running { get; private set; }

    // Total time at each lap press, oldest first.
    public List<TimeSpan> Laps { get; } = [];

    public TimeSpan Elapsed => banked + (Running ? TimeSpan.FromSeconds(Clock.Now - startedAt) : TimeSpan.Zero);

    public IEnumerable<TimeSpan> LapLengths => Laps.Select((total, i) => i == 0 ? total : total - Laps[i - 1]);

    public void Toggle()
    {
        if (Running)
        {
            banked = Elapsed;
        }
        else
        {
            startedAt = Clock.Now;
        }

        Running = !Running;
    }

    public void Lap()
    {
        if (Running)
        {
            Laps.Add(Elapsed);
        }
    }

    public void Reset()
    {
        Running = false;
        banked = TimeSpan.Zero;
        Laps.Clear();
    }

    public void Set(TimeSpan elapsed) => banked = elapsed;
}

sealed class TimerMode(TimeSpan duration)
{
    double? endsAt;
    double finishedAt;
    TimeSpan left = duration;

    public TimeSpan Duration { get; private set; } = duration;
    public bool Running => endsAt is not null;
    public bool Done { get; private set; }
    public bool Paused => !Running && !Done && left < Duration;

    public TimeSpan Remaining => endsAt is { } end ? TimeSpan.FromSeconds(Math.Max(0, end - Clock.Now)) : left;
    public TimeSpan Overtime => Done ? TimeSpan.FromSeconds(Clock.Now - finishedAt) : TimeSpan.Zero;
    public double Progress => Math.Clamp(1 - Remaining.TotalSeconds / Duration.TotalSeconds, 0, 1);

    public void Toggle()
    {
        if (Done)
        {
            Reset();
        }

        if (endsAt is not null)
        {
            left = Remaining;
            endsAt = null;
        }
        else
        {
            endsAt = Clock.Now + left.TotalSeconds;
        }
    }

    public void Reset()
    {
        endsAt = null;
        Done = false;
        left = Duration;
    }

    public void Adjust(TimeSpan delta)
    {
        if (Done)
        {
            Reset();
        }

        var next = Duration + delta;
        if (next < TimeSpan.FromSeconds(10) || next > TimeSpan.FromHours(99))
        {
            return;
        }

        Duration = next;
        if (endsAt is { } end)
        {
            endsAt = Math.Max(Clock.Now, end + delta.TotalSeconds);
        }
        else
        {
            left = left + delta < TimeSpan.Zero ? TimeSpan.Zero : left + delta;
        }
    }

    // True on the tick the countdown reaches zero.
    public bool Tick()
    {
        if (endsAt is not { } end || Clock.Now < end)
        {
            return false;
        }

        endsAt = null;
        left = TimeSpan.Zero;
        finishedAt = end;
        Done = true;
        return true;
    }

    public void Set(TimeSpan remaining)
    {
        left = remaining;
        if (endsAt is not null)
        {
            endsAt = Clock.Now + remaining.TotalSeconds;
        }
    }
}

static class Alarm
{
    public const double Every = 5;   // seconds between rings
    public const int Rings = 3;
    public const double Length = Every * Rings;

    // How far the window is knocked sideways and up/down: a sharp jolt that dies off within a second.
    public static (int X, int Y) Shake(double since)
    {
        var t = since % Every;
        if (since >= Length || t > 0.9)
        {
            return (0, 0);
        }

        var decay = Math.Exp(-3.5 * t);
        return ((int)Math.Round(4 * decay * Math.Sin(Math.Tau * 11 * t)), (int)Math.Round(decay * Math.Sin(Math.Tau * 7 * t + 1.1)));
    }
}
