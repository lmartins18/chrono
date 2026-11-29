using System.Text;
using Chrono;

Settings? settings;
try
{
    settings = Settings.Parse(args);
}
catch (ArgumentException e)
{
    Console.Error.WriteLine($"chrono: {e.Message}\n");
    Console.Error.WriteLine(Settings.Help);
    return 1;
}

if (settings is null)
{
    Console.WriteLine(Settings.Help);
    return 0;
}

var app = new App(settings);

if (settings.Frame is { } frame)
{
    void Set(double seconds)
    {
        if (app.Mode == Mode.Timer)
        {
            app.Timer.Set(TimeSpan.FromSeconds(seconds));
        }
        else
        {
            app.Stopwatch.Set(TimeSpan.FromSeconds(seconds));
        }
    }

    // A frame shows the clock running at --at seconds; --roll catches the digits partway into a change.
    var total = 0.0;
    foreach (var lap in settings.Laps)
    {
        app.Stopwatch.Laps.Add(TimeSpan.FromSeconds(total += lap));
    }

    var preview = new Canvas(frame.W, frame.H);
    if (settings.At is { } at)
    {
        Set(settings.Roll is null ? at : app.Mode == Mode.Timer ? at + 1 : Math.Max(0, at - 1));
        if (app.Mode == Mode.Timer)
        {
            app.Timer.Toggle();
        }
        else
        {
            app.Stopwatch.Toggle();
        }

        if (settings.Roll is { } roll)
        {
            Ui.Draw(new Canvas(frame.W, frame.H), app, 0);
            Set(at);
            Ui.Draw(new Canvas(frame.W, frame.H), app, 1);
            Ui.Draw(preview, app, 1 + roll);
        }
        else
        {
            Ui.Draw(preview, app, 0);
        }
    }
    else
    {
        Ui.Draw(preview, app, 0);
    }

    Console.OutputEncoding = Encoding.UTF8;
    Console.Write(settings.Color is null && Console.IsOutputRedirected ? preview.ToPlainText() : preview.ToAnsi(settings.Color ?? Colors.Detect()));
    return 0;
}

if (settings.Timer is not null)
{
    app.Timer.Toggle();
}
else if (settings.Start)
{
    app.Stopwatch.Toggle();
}

using var terminal = new Terminal();
var colors = settings.Color ?? Colors.Detect();
Canvas? previous = null;
var title = "";
var rings = 0;

while (true)
{
    var now = Clock.Now;
    while (Console.KeyAvailable)
    {
        var key = Console.ReadKey(intercept: true);
        if (key.Key is ConsoleKey.Q or ConsoleKey.Escape
            || (key.Key == ConsoleKey.C && key.Modifiers.HasFlag(ConsoleModifiers.Control)))
        {
            return 0;
        }

        // While the alarm rings, the first key only silences it.
        if (app.AlarmStart is not null)
        {
            app.AlarmStart = null;
            continue;
        }

        switch (key.Key)
        {
            case ConsoleKey.Tab:
                app.Mode = app.Mode == Mode.Stopwatch ? Mode.Timer : Mode.Stopwatch;
                break;
            case ConsoleKey.Spacebar or ConsoleKey.P:
                if (app.Mode == Mode.Stopwatch)
                {
                    app.Stopwatch.Toggle();
                }
                else
                {
                    app.Timer.Toggle();
                }

                break;
            case ConsoleKey.L or ConsoleKey.Enter when app.Mode == Mode.Stopwatch:
                app.Stopwatch.Lap();
                break;
            case ConsoleKey.R:
                if (app.Mode == Mode.Stopwatch)
                {
                    app.Stopwatch.Reset();
                }
                else
                {
                    app.Timer.Reset();
                }

                break;
            case ConsoleKey.OemPlus or ConsoleKey.Add or ConsoleKey.UpArrow when app.Mode == Mode.Timer:
                app.Timer.Adjust(TimeSpan.FromMinutes(1));
                break;
            case ConsoleKey.OemMinus or ConsoleKey.Subtract or ConsoleKey.DownArrow when app.Mode == Mode.Timer:
                app.Timer.Adjust(TimeSpan.FromMinutes(-1));
                break;
            case ConsoleKey.RightArrow when app.Mode == Mode.Timer:
                app.Timer.Adjust(TimeSpan.FromSeconds(10));
                break;
            case ConsoleKey.LeftArrow when app.Mode == Mode.Timer:
                app.Timer.Adjust(TimeSpan.FromSeconds(-10));
                break;
            case ConsoleKey.M:
                app.Muted = !app.Muted;
                break;
        }
    }

    if (app.Timer.Tick())
    {
        // Bring the timer to the front if it went off while you were on the stopwatch.
        app.Mode = Mode.Timer;
        app.AlarmStart = now;
        rings = 0;
        Sound.Notify(terminal, $"chrono: {Format.Short(app.Timer.Duration)} timer is done");
    }

    var shake = (X: 0, Y: 0);
    if (app.AlarmStart is { } alarm)
    {
        var since = now - alarm;
        if (since >= Alarm.Length)
        {
            app.AlarmStart = null;
        }
        else
        {
            if (since >= Alarm.Every * rings)
            {
                rings++;
                if (!app.Muted)
                {
                    Sound.Alarm(terminal);
                }
            }

            shake = Alarm.Shake(since);
        }
    }

    var (width, height) = (Console.WindowWidth, Console.WindowHeight);
    if (width > 0 && height > 0)
    {
        var canvas = new Canvas(width, height) { OffsetX = shake.X, OffsetY = shake.Y };
        Ui.Draw(canvas, app, now);
        terminal.Write(canvas.Render(previous, colors));
        previous = canvas;
    }

    var nextTitle = Ui.Title(app);
    if (nextTitle != title)
    {
        terminal.Write($"\e]0;{nextTitle}\a");
        title = nextTitle;
    }

    Thread.Sleep(30);
}
