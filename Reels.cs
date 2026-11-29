namespace Chrono;

// The big clock's digits roll like slot-machine reels: when one changes, the old digit slides down
// out of its slot while the new one drops in from above, overshoots a touch and settles.
sealed class Reels
{
    public const double Duration = 0.45;
    const double Stagger = 0.07;   // digits that change together start one after another, left to right

    Reel[] reels = [];

    public int Width => reels.Sum(r => BigFont.Glyph(r.Target)[0].Length) + Math.Max(0, reels.Length - 1);

    public void Update(string text, double now)
    {
        // A different layout (the stopwatch passing an hour, switching modes): no animation.
        if (reels.Length != text.Length || reels.Where((r, i) => (r.Target == ':') != (text[i] == ':')).Any())
        {
            reels = text.Select(ch => new Reel(ch)).ToArray();
            return;
        }

        var order = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (reels[i].Target != text[i])
            {
                reels[i].Roll(text[i], now + Stagger * order++);
            }
        }
    }

    // color(row, column) gives the color of a cell, column counted across the whole clock.
    public void Draw(Canvas c, int x, int y, double now, Func<int, int, Rgb> color)
    {
        var cx = 0;
        foreach (var reel in reels)
        {
            var (rows, moving) = reel.Rows(now);
            for (var r = 0; r < BigFont.Height; r++)
            {
                for (var i = 0; i < rows[r].Length; i++)
                {
                    var ch = rows[r][i];
                    if (ch == ' ')
                    {
                        continue;
                    }

                    var cell = color(r, cx + i).Scale(moving ? 0.8 : 1);
                    c.Put(x + cx + i, y + r, ch, BigFont.IsShadow(ch) ? cell.Scale(0.38) : cell);
                }
            }

            cx += rows[0].Length + 1;
        }
    }

    sealed class Reel(char target)
    {
        char from = target;
        double start = double.NegativeInfinity;

        public char Target { get; private set; } = target;

        public void Roll(char to, double at)
        {
            from = Target;
            Target = to;
            start = at;
        }

        // The rows showing in the slot right now, and whether the reel is spinning.
        public (string[] Rows, bool Moving) Rows(double now)
        {
            var to = BigFont.Glyph(Target);
            var p = (now - start) / Duration;
            if (p >= 1)
            {
                return (to, false);
            }

            const int h = BigFont.Height;
            var old = BigFont.Glyph(from);
            var blank = new string(' ', to[0].Length);

            // A strip of the new digit, a gap, then the old digit, scrolled down past the slot.
            var offset = p <= 0 ? h + 1 : (int)Math.Round((h + 1) * (1 - EaseOutBack(p)));
            var rows = new string[h];
            for (var r = 0; r < h; r++)
            {
                var k = r + offset;
                rows[r] = k is >= 0 and < h ? to[k] : k is > h and <= 2 * h ? old[k - h - 1] : blank;
            }

            return (rows, p > 0);
        }

        static double EaseOutBack(double t)
        {
            const double c1 = 1.70158;
            const double c3 = c1 + 1;
            return 1 + c3 * Math.Pow(t - 1, 3) + c1 * Math.Pow(t - 1, 2);
        }
    }
}
