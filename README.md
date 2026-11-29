# chrono

A stopwatch and a timer for the terminal. Big digits that roll like a slot machine, laps, and an alarm you won't miss.

![chrono running a stopwatch with laps](docs/screenshot.png)

It's the pomodoro timer's sibling: one console app, plain ANSI escapes, no TUI library.

> **Disclaimer:** this was 100% vibecoded with Claude Opus 5.5.

---

## What it does

- **Stopwatch** with laps. The laps panel lists each lap and the running total, with the best lap in green and the slowest in rose.
- **Timer** with a progress bar and the time it ends. When it hits zero the window shakes, it rings three times five seconds apart, and the border flashes until you press a key. It keeps counting how long it's been over.
- **Rolling digits.** When a digit changes, the old one slides down out of its slot and the new one drops in from above, overshoots a little and settles. When several change at once (09:59 → 10:00) they go one after another, left to right.

  ![the timer's digits rolling from 10:00 to 09:59](docs/roll.gif)

- `tab` switches between the two, and both keep going in the background. If the timer goes off while you're on the stopwatch, it jumps over to the timer.
- The tab title shows the time (`⏱ 01:23 · stopwatch`, `⏳ 04:59 · timer`).
- In kitty you also get a desktop notification when the timer is done, handy when the window is hidden.
- Small window? It drops to a compact view with just the time.

## Keys

| Key | |
|---|---|
| `space` | start / stop |
| `l` or `enter` | lap (stopwatch) |
| `r` | reset |
| `+` / `-` | a minute more or less (timer) |
| `←` / `→` | 10 seconds less or more (timer) |
| `tab` | switch between stopwatch and timer |
| `m` | mute |
| `q` / `Esc` | quit |

While the alarm rings, the first key just stops it.

## Options

```
chrono                 # stopwatch, space starts it
chrono -s              # stopwatch, already running
chrono 25m             # 25 minute timer, starts right away
chrono 90s             # also 1h30m, 10:00, 1:30:00, or a bare number of minutes like 7.5
```

`-m` starts it muted, `-c 256` / `-c 16` forces a color mode, `-h` for the rest.

## Run it

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download) or newer.

```
cd chrono
dotnet run -c Release
```

Pass options after `--`, like `dotnet run -c Release -- 25m`.

For a single exe that runs without .NET installed:

```
dotnet publish -c Release -r osx-arm64 --self-contained -p:PublishSingleFile=true
```

Swap `osx-arm64` for `win-x64`, `linux-x64` and so on.

## Where it works

I built it on macOS in kitty. It draws the same way as the pomodoro timer, so Windows Terminal should be fine too, but I haven't tried it there yet.

- **Sound:** the Glass sound on macOS, a little melody on Windows, the terminal bell everywhere else.
- **Shake:** everything inside the window jolts and settles. Most terminals don't let a program move the window itself, so this is the next best thing.
- **Colors:** 24-bit, 256 or 16, same detection as the pomodoro timer.
