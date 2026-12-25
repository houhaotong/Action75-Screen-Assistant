using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

// Each key press owns a set of paths. Time is measured from the key event,
// so a slow frame never changes the shape or the speed of an explosion.
internal sealed class Firework
{
    internal enum Pattern { Willow, Heart, Saturn, Peony, Palm, Dahlia, Rings, Pinwheel, Bouquet, Prism }
    internal const int DurationMs = 1550;
    const double Turn = Math.PI * 2;
    const double Size = 350;

    struct Path
    {
        public double X, Y, Bend, Fall;
        public int Start, End, Tail;
        public Color Hue;
    }

    readonly List<Path> paths = new List<Path>(160);
    readonly Random rng;
    readonly double rotation;
    readonly Pattern pattern;

    internal Firework(Pattern pattern, Random rng)
    {
        this.rng = rng;
        this.pattern = pattern;
        rotation = rng.NextDouble() * Turn;
        switch (pattern)
        {
            case Pattern.Willow:
                for (int i = 0; i < 64; i++)
                {
                    double a = rotation + Turn * i / 64;
                    double length = .55 + .48 * rng.NextDouble();
                    Ray(a, length, Color.Goldenrod, 0, 0, 126, 185);
                    Ray(a + .022, length * .88, Color.PeachPuff, 45, 0, 145, 130);
                }
                break;
            case Pattern.Heart:
                Heart();
                break;
            case Pattern.Saturn:
                Circle(46, 0, 0, .49, Color.Orchid, 0);
                Circle(30, 0, 0, .31, Color.MediumPurple, 40);
                for (int i = 0; i < 76; i++)
                {
                    double a = Turn * i / 76;
                    double x = 1.04 * Math.Cos(a), y = .26 * Math.Sin(a);
                    Add(x * .92 + y * .39, y * .92 - x * .39, Color.Gold, 50, 0, 24, 90);
                }
                break;
            case Pattern.Peony:
                for (int i = 0; i < 145; i++)
                {
                    double a = Turn * (i + rng.NextDouble()) / 145;
                    Ray(a, .24 + .78 * Math.Sqrt(rng.NextDouble()),
                        Math.Cos(a - rotation) > 0 ? Color.DeepPink : Color.DeepSkyBlue);
                }
                break;
            case Pattern.Palm:
                for (int j = 0; j < 11; j++)
                    for (int k = 0; k < 12; k++)
                        Ray(rotation + Turn * j / 11 + (rng.NextDouble() - .5) * .12,
                            .43 + .05 * k, k % 3 == 0 ? Color.AliceBlue : Color.DodgerBlue,
                            k * 5, .18, 68, 150);
                break;
            case Pattern.Dahlia:
                for (int j = 0; j < 10; j++)
                    for (int k = 0; k < 14; k++)
                    {
                        double a = Turn * k / 14;
                        Ray(rotation + Turn * j / 10 + .15 * Math.Sin(a),
                            .66 + .34 * Math.Cos(a), j % 2 == 0 ? Color.Violet : Color.Salmon);
                    }
                break;
            case Pattern.Rings:
                Circle(72, 0, 0, 1, Color.RoyalBlue, 0);
                Circle(48, 0, 0, .67, Color.HotPink, 80);
                Circle(24, 0, 0, .33, Color.LemonChiffon, 160);
                break;
            case Pattern.Pinwheel:
                for (int j = 0; j < 7; j++)
                    for (int k = 0; k < 20; k++)
                        Ray(rotation + j * Turn / 7 + k * .044, .2 + k * .043,
                            k < 13 ? Color.Orange : Color.Khaki, 4 * k, 1.45, 20, 128);
                break;
            case Pattern.Bouquet:
                for (int j = 0; j < 8; j++)
                {
                    double a = rotation + Turn * j / 8;
                    Circle(16, .73 * Math.Cos(a), .73 * Math.Sin(a), .215,
                        j % 2 == 0 ? Color.SpringGreen : Color.Coral, 18 * j);
                }
                Circle(18, 0, 0, .23, Color.LightYellow, 125);
                break;
            case Pattern.Prism:
                Color[] spectrum = { Color.Crimson, Color.Orange, Color.LimeGreen,
                                     Color.Cyan, Color.RoyalBlue, Color.Magenta };
                for (int j = 0; j < 12; j++)
                    for (int k = 0; k < 12; k++)
                        Ray(rotation + Turn * (j + k / 12.0) / 12,
                            .51 + .08 * Math.Abs(6 - k), spectrum[j % spectrum.Length], 0, -.46);
                break;
        }
        // Random prefix sampling preserves all lobes when several keys fire together.
        for (int i = paths.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            Path swap = paths[j]; paths[j] = paths[i]; paths[i] = swap;
        }
    }

    void Heart()
    {
        // Mirror two cubic Bezier segments about the vertical axis.
        using (var outline = new GraphicsPath())
        {
            outline.AddBezier(0, -.48f, .32f, -1.18f, 1.08f, -.91f, .94f, -.24f);
            outline.AddBezier(.94f, -.24f, .86f, .18f, .29f, .59f, 0, .95f);
            outline.Flatten(null, .001f);
            // Even spacing along the outline keeps the bottom point visible.
            PointF[] points = outline.PathPoints;
            double remaining = 0;
            for (int i = 1; i < points.Length; i++)
            {
                PointF a = points[i - 1], b = points[i];
                double dx = b.X - a.X, dy = b.Y - a.Y;
                double length = Math.Sqrt(dx * dx + dy * dy);
                while (remaining < length)
                {
                    double x = a.X + dx * remaining / length;
                    double y = a.Y + dy * remaining / length;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Add(side * x, y, Color.DeepPink, 0, 0, 8, 105);
                        Add(.83 * side * x, .83 * y, Color.Crimson, 72, 0, 8, 85);
                    }
                    remaining += .071;
                }
                remaining -= length;
            }
        }
    }

    void Circle(int count, double cx, double cy, double radius, Color hue, int delay)
    {
        for (int i = 0; i < count; i++)
        {
            double angle = rotation + Turn * i / count;
            Add(cx + radius * Math.Cos(angle), cy + radius * Math.Sin(angle), hue, delay, 0, 28, 96);
        }
    }

    void Ray(double angle, double length, Color hue, int delay = 0, double bend = 0,
             double fall = 37, int tail = 110)
    {
        Add(Math.Cos(angle) * length, Math.Sin(angle) * length, hue, delay, bend, fall, tail);
    }

    void Add(double x, double y, Color hue, int delay, double bend, double fall, int tail)
    {
        paths.Add(new Path { X = Size * x, Y = Size * y, Hue = hue, Start = delay,
            End = DurationMs - rng.Next(320), Bend = bend, Fall = fall, Tail = tail });
    }

    static PointF At(Path p, int ms)
    {
        double t = Math.Max(0, ms - p.Start) / 1000.0;
        double u = Math.Min(1, t / 1.22);
        double scale = 1 - Math.Pow(1 - u, 5);
        double turn = p.Bend * u;
        double c = scale * Math.Cos(turn), s = scale * Math.Sin(turn);
        return new PointF((float)(p.X * c - p.Y * s), (float)(p.X * s + p.Y * c + p.Fall * t * t));
    }

    internal void Paint(Graphics g, float x, float y, int age, int simultaneous)
    {
        if (age < 0 || age >= DurationMs) return;
        var saved = g.Save();
        g.TranslateTransform(x, y);
        using (var bloom = new Pen(Color.White, 11))
        using (var streak = new Pen(Color.White, 3.6f))
        using (var dot = new SolidBrush(Color.White))
        {
            bloom.EndCap = streak.EndCap = LineCap.Round;
            if (age < 140)
            {
                float radius = 8 + age * .46f;
                dot.Color = Color.FromArgb(210 - age * 3 / 2, Color.FloralWhite);
                g.FillEllipse(dot, -radius, -radius, radius * 2, radius * 2);
            }
            int count = Math.Min(paths.Count, 550 / Math.Max(1, simultaneous));
            for (int i = 0; i < count; i++)
            {
                Path p = paths[i];
                if (age < p.Start || age >= p.End) continue;
                PointF tip = At(p, age), tail = At(p, age - p.Tail);
                int alpha = Math.Min(255, (p.End - age) * 255 / 440);
                Color hue = pattern == Pattern.Rings && age > 520 + p.Start
                    ? Color.FromArgb(p.Hue.B, p.Hue.R, p.Hue.G) : p.Hue;
                bloom.Color = Color.FromArgb(alpha / 3, hue);
                streak.Color = Color.FromArgb(alpha, hue);
                dot.Color = Color.FromArgb(alpha, Color.White);
                g.DrawLine(bloom, tail, tip);
                g.DrawLine(streak, tail, tip);
                g.FillEllipse(dot, tip.X - 2, tip.Y - 2, 4, 4);
            }
        }
        g.Restore(saved);
    }
}
