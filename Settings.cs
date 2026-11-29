using System.Globalization;
using System.Text.RegularExpressions;

namespace Chrono;

sealed record Settings(TimeSpan? Timer, bool Start, bool Mute, ColorMode? Color, (int W, int H)? Frame, double? At, double? Roll, double[] Laps)
{
    public const string Help = """
        chrono - stopwatch and timer for the terminal

        usage: chrono [duration] [options]

          chrono               stopwatch, space starts it
          chrono 25m           25 minute timer, starts right away
          chrono 90s · 1h30m · 10:00 · 1:30:00 · 7.5   (a bare number is minutes)

          -s, --start          start the stopwatch right away
          -m, --mute           start with sound off
          -c, --color <mode>   truecolor, 256 or 16    (default: detected)
              --frame <WxH>    print one frame and exit
              --at <seconds>   with --frame: the time on the clock
              --roll <seconds> with --frame: catch the digits that long into a roll
              --laps <s,s,...> with --frame: lap lengths to show
          -h, --help           show this help

        keys  space start/stop · l lap · r reset · +/- 1 min · ←/→ 10 s · tab switch · m mute · q quit
        """;

    public static Settings? Parse(string[] args)
    {
        TimeSpan? timer = null;
        var start = false;
        var mute = false;
        ColorMode? color = null;
        (int, int)? frame = null;
        double? at = null;
        double? roll = null;
        double[] laps = [];

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            string Value() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{arg} needs a value");

            switch (arg)
            {
                case "-h" or "--help":
                    return null;
                case "-s" or "--start":
                    start = true;
                    break;
                case "-m" or "--mute":
                    mute = true;
                    break;
                case "-c" or "--color":
                    color = Colors.Parse(Value()) ?? throw new ArgumentException("color must be truecolor, 256 or 16");
                    break;
                case "--frame":
                    frame = ParseSize(Value());
                    break;
                case "--at":
                    at = ParseNumber(Value(), arg);
                    break;
                case "--roll":
                    roll = ParseNumber(Value(), arg);
                    break;
                case "--laps":
                    laps = Value().Split(',').Select(lap => ParseNumber(lap, arg)).ToArray();
                    break;
                default:
                    if (timer is not null || arg.StartsWith('-'))
                    {
                        throw new ArgumentException($"unknown option {arg}");
                    }

                    timer = ParseDuration(arg) ?? throw new ArgumentException($"can't read \"{arg}\" as a duration");
                    break;
            }
        }

        if (timer is { } t && (t < TimeSpan.FromSeconds(1) || t > TimeSpan.FromHours(99)))
        {
            throw new ArgumentException("the timer has to be between 1 second and 99 hours");
        }

        return new Settings(timer, start, mute, color, frame, at, roll, laps);
    }

    static TimeSpan? ParseDuration(string text)
    {
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var minutes))
        {
            return TimeSpan.FromMinutes(minutes);
        }

        var parts = text.Split(':');
        if (parts.Length is 2 or 3 && parts.All(p => int.TryParse(p, CultureInfo.InvariantCulture, out _)))
        {
            var n = parts.Select(p => int.Parse(p, CultureInfo.InvariantCulture)).ToArray();
            return n.Length == 2 ? new TimeSpan(0, n[0], n[1]) : new TimeSpan(n[0], n[1], n[2]);
        }

        var match = Regex.Match(text, @"^(?:(\d+(?:\.\d+)?)h)?(?:(\d+(?:\.\d+)?)m)?(?:(\d+(?:\.\d+)?)s)?$");
        if (!match.Success || text.Length == 0)
        {
            return null;
        }

        double Part(int group) => match.Groups[group].Success ? double.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture) : 0;
        return TimeSpan.FromHours(Part(1)) + TimeSpan.FromMinutes(Part(2)) + TimeSpan.FromSeconds(Part(3));
    }

    static (int, int) ParseSize(string text)
    {
        var parts = text.ToLowerInvariant().Split('x');
        if (parts.Length == 2 && int.TryParse(parts[0], out var w) && int.TryParse(parts[1], out var h) && w > 0 && h > 0)
        {
            return (w, h);
        }

        throw new ArgumentException("--frame takes a size like 100x30");
    }

    static double ParseNumber(string text, string option) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && value >= 0
            ? value
            : throw new ArgumentException($"{option} takes seconds");
}
