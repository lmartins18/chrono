using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Chrono;

sealed class Terminal : IDisposable
{
    readonly Stream stdout = Console.OpenStandardOutput();
    readonly Encoding originalEncoding = Console.OutputEncoding;

    public Terminal()
    {
        EnableVirtualTerminal();
        Console.OutputEncoding = Encoding.UTF8;
        Console.TreatControlCAsInput = true;
        Write("\e[?1049h\e[?25l\e[2J");
    }

    public void Write(string text)
    {
        if (text.Length == 0)
        {
            return;
        }

        stdout.Write(Encoding.UTF8.GetBytes(text));
        stdout.Flush();
    }

    public void Dispose()
    {
        Write("\e[0m\e[?25h\e[?1049l");
        Console.OutputEncoding = originalEncoding;
    }

    static void EnableVirtualTerminal()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var handle = GetStdHandle(-11);
        if (GetConsoleMode(handle, out var mode))
        {
            SetConsoleMode(handle, mode | 0x0004);
        }
    }

    [DllImport("kernel32.dll")]
    static extern nint GetStdHandle(int handle);

    [DllImport("kernel32.dll")]
    static extern bool GetConsoleMode(nint handle, out uint mode);

    [DllImport("kernel32.dll")]
    static extern bool SetConsoleMode(nint handle, uint mode);
}

static class Sound
{
    const string MacSound = "/System/Library/Sounds/Glass.aiff";

    // A short melody on Windows, a system sound on macOS, the terminal bell everywhere else.
    public static void Alarm(Terminal terminal)
    {
        if (OperatingSystem.IsWindows())
        {
            Task.Run(() =>
            {
                if (!OperatingSystem.IsWindows())
                {
                    return;
                }

                foreach (var note in (int[])[1319, 988, 1319, 988, 1568])
                {
                    Console.Beep(note, 120);
                }
            });
            return;
        }

        if (OperatingSystem.IsMacOS() && File.Exists(MacSound))
        {
            try
            {
                Process.Start(new ProcessStartInfo("afplay", MacSound) { UseShellExecute = false })?.Dispose();
                return;
            }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
            }
        }

        terminal.Write("\a");
    }

    // kitty shows OSC 99 as a desktop notification, handy when the window is hidden; other terminals ignore it.
    public static void Notify(Terminal terminal, string text)
    {
        if (Environment.GetEnvironmentVariable("KITTY_WINDOW_ID") is not null)
        {
            terminal.Write($"\e]99;;{text}\e\\");
        }
    }
}
