using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace MitCue.UI.Kit;

/// <summary>
/// An outline icon as the spec draws them: a 24-unit grid, 1.75 strokes, round ends, in the colour of its text. Written
/// as SVG path data, turned into line segments once.
/// </summary>
internal sealed class Icon
{
    /// <summary>A check: done, selected, success.</summary>
    public static readonly Icon Check = new("m5 12.5 4.5 4.5L19 7.5");

    /// <summary>A clock: waiting, not ready yet.</summary>
    public static readonly Icon Clock = new("M3.5 12a8.5 8.5 0 1 0 17 0a8.5 8.5 0 1 0-17 0zM12 7.5V12l3 2");

    /// <summary>An exclamation mark in a circle: an error, a missed call.</summary>
    public static readonly Icon Alert = new("M3.5 12a8.5 8.5 0 1 0 17 0a8.5 8.5 0 1 0-17 0zM12 7.5V13M12 16.2h.01");

    /// <summary>An i in a circle: information, About.</summary>
    public static readonly Icon Info = new("M3.5 12a8.5 8.5 0 1 0 17 0a8.5 8.5 0 1 0-17 0zM12 11v5.5M12 7.8h.01");

    /// <summary>A triangle: a warning.</summary>
    public static readonly Icon Warning = new("M12 4 2.8 19.5h18.4zM12 10v4.5M12 17h.01");

    /// <summary>Opens a menu.</summary>
    public static readonly Icon ChevronDown = new("m6 9.5 6 6 6-6");

    /// <summary>Between the steps of a path.</summary>
    public static readonly Icon ChevronRight = new("m9.5 6 6 6-6 6");

    /// <summary>A gear: General.</summary>
    public static readonly Icon Gear = new("M9 12a3 3 0 1 0 6 0a3 3 0 1 0-6 0zM12 3v3M12 18v3M3 12h3M18 12h3M5.6 5.6l2.1 2.1M16.3 16.3l2.1 2.1M5.6 18.4l2.1-2.1M16.3 7.7l2.1-2.1");

    /// <summary>Lines with bullets: Plans.</summary>
    public static readonly Icon List = new("M9 6h11M9 12h11M9 18h11M4.5 6h.01M4.5 12h.01M4.5 18h.01");

    /// <summary>A small window in a screen: Overlay.</summary>
    public static readonly Icon Overlay = new("M5 5h14a1.5 1.5 0 0 1 1.5 1.5v11a1.5 1.5 0 0 1-1.5 1.5H5a1.5 1.5 0 0 1-1.5-1.5v-11A1.5 1.5 0 0 1 5 5zM7.5 9h6M7.5 12.5h6");

    /// <summary>A pulse line: Debug.</summary>
    public static readonly Icon Pulse = new("M3 12h4l3-7 4.5 14 2.5-7h4");

    /// <summary>A cross: close, dismiss.</summary>
    public static readonly Icon Close = new("M6.5 6.5l11 11M17.5 6.5l-11 11");

    /// <summary>A bar: skipped, passed.</summary>
    public static readonly Icon Dash = new("M6 12h12");

    /// <summary>A bin: delete.</summary>
    public static readonly Icon Bin = new("M4.5 7h15M9.5 7V4.5h5V7M6.5 7l.8 12.5h9.4L17.5 7M10.2 10.5v5.5M13.8 10.5v5.5");

    private readonly List<Stroke> strokes;

    private Icon(string path) => this.strokes = Parse(path);

    /// <summary>One continuous line of the icon, in grid units.</summary>
    internal readonly record struct Stroke(Vector2[] Points, bool Closed);

    /// <summary>The icon's lines (for tests).</summary>
    internal IReadOnlyList<Stroke> Strokes => this.strokes;

    /// <summary>Draws the icon in the square at <paramref name="min"/>.</summary>
    public void Draw(ImDrawListPtr list, Vector2 min, float size, Vector4 color)
    {
        var unit = size / 24f;
        var thickness = 1.75f * unit;
        var ink = ImGui.GetColorU32(color);
        foreach (var stroke in this.strokes)
        {
            var points = stroke.Points;
            if (points.Length > 2 || stroke.Closed || Vector2.Distance(points[0], points[^1]) > 0.1f)
            {
                foreach (var p in points)
                    list.PathLineTo(min + (p * unit));
                list.PathStroke(ink, stroke.Closed ? ImDrawFlags.Closed : ImDrawFlags.None, thickness);
            }

            if (stroke.Closed)
                continue;

            // Round ends; a line of no length is a dot.
            list.AddCircleFilled(min + (points[0] * unit), thickness / 2f, ink);
            list.AddCircleFilled(min + (points[^1] * unit), thickness / 2f, ink);
        }
    }

    /// <summary>Turns SVG path data (M, L, H, V, A, Z; absolute and relative) into lines.</summary>
    /// <exception cref="FormatException">The data uses anything else.</exception>
    internal static List<Stroke> Parse(string path)
    {
        var strokes = new List<Stroke>();
        var points = new List<Vector2>();
        var at = Vector2.Zero;
        var start = Vector2.Zero;
        var i = 0;
        var command = ' ';

        void Finish(bool closed)
        {
            if (points.Count > 1)
                strokes.Add(new Stroke([.. points], closed));
            points.Clear();
        }

        float Number()
        {
            while (i < path.Length && (path[i] is ' ' or ','))
                i++;
            var from = i;
            if (i < path.Length && path[i] is '-' or '+')
                i++;
            var dot = false;
            while (i < path.Length && (char.IsAsciiDigit(path[i]) || (path[i] == '.' && !dot)))
            {
                dot |= path[i] == '.';
                i++;
            }

            return float.Parse(path.AsSpan(from, i - from), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        void To(Vector2 p)
        {
            if (points.Count == 0)
                points.Add(at);
            points.Add(p);
            at = p;
        }

        while (true)
        {
            while (i < path.Length && (path[i] is ' ' or ','))
                i++;
            if (i >= path.Length)
                break;
            if (char.IsAsciiLetter(path[i]))
            {
                command = path[i++];
            }
            else if (command is 'M')
            {
                command = 'L'; // more points after a move are lines
            }
            else if (command is 'm')
            {
                command = 'l';
            }

            var origin = char.IsAsciiLetterLower(command) ? at : Vector2.Zero;
            switch (char.ToUpperInvariant(command))
            {
                case 'M':
                    Finish(false);
                    at = start = origin + new Vector2(Number(), Number());
                    break;
                case 'L':
                    To(origin + new Vector2(Number(), Number()));
                    break;
                case 'H':
                    To(new Vector2(origin.X + Number(), at.Y));
                    break;
                case 'V':
                    To(new Vector2(at.X, origin.Y + Number()));
                    break;
                case 'A':
                    var radius = Number();
                    if (Math.Abs(Number() - radius) > 1e-4f)
                        throw new FormatException("Only circular arcs are supported.");
                    Number(); // rotation, which a circle does not show
                    var large = Number() != 0;
                    var sweep = Number() != 0;
                    var end = origin + new Vector2(Number(), Number());
                    foreach (var p in Arc(at, end, radius, large, sweep))
                        To(p);
                    break;
                case 'Z':
                    if (points.Count > 1 && Vector2.Distance(points[0], points[^1]) < 1e-3f)
                        points.RemoveAt(points.Count - 1);
                    Finish(true);
                    at = start;
                    break;
                default:
                    throw new FormatException($"Unknown path command '{command}'.");
            }
        }

        Finish(false);
        return strokes;
    }

    /// <summary>Points along a circular arc, without its first (SVG 1.1, appendix F.6.5).</summary>
    private static IEnumerable<Vector2> Arc(Vector2 from, Vector2 to, float radius, bool large, bool sweep)
    {
        var half = (from - to) / 2f;
        var distance = half.Length();
        if (distance < 1e-6f)
            yield break;
        radius = Math.Max(radius, distance);
        var offset = MathF.Sqrt(Math.Max(0, (radius * radius) - (distance * distance))) / distance;
        var side = large == sweep ? -1f : 1f;
        var center = ((from + to) / 2f) + (side * offset * new Vector2(half.Y, -half.X));
        var a0 = MathF.Atan2(from.Y - center.Y, from.X - center.X);
        var a1 = MathF.Atan2(to.Y - center.Y, to.X - center.X);
        var turn = a1 - a0;
        if (sweep && turn < 0)
            turn += MathF.Tau;
        else if (!sweep && turn > 0)
            turn -= MathF.Tau;
        var steps = Math.Max(2, (int)MathF.Ceiling(Math.Abs(turn) / (MathF.PI / 12f)));
        for (var k = 1; k < steps; k++)
        {
            var (sin, cos) = MathF.SinCos(a0 + (turn * k / steps));
            yield return center + (radius * new Vector2(cos, sin));
        }

        yield return to;
    }
}
