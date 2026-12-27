using System.Globalization;

namespace LearnForge.Core;

// Follows the SVG path data of a block picture as a browser does, to be sure it draws inside its own box.
// It reads the strict SVG grammar: where a browser would guess or stop halfway, the path is refused.
internal sealed class PicturePath
{
    private const double Width = 96;
    private const double Height = 48;

    /// <summary>How far a point may lie outside the box, for the width of a stroke.</summary>
    private const double Slack = 2;

    private readonly string data;
    private int next;
    private (double X, double Y) here;
    private (double X, double Y) start;
    private (double X, double Y) control;
    private char previous;
    private string? outside;

    private PicturePath(string data) => this.data = data;

    /// <summary>What is wrong with a path, or null when it can be drawn.</summary>
    public static string? Problem(string data)
    {
        var path = new PicturePath(data);
        return path.Follow() ? path.outside : "A picture holds SVG path data only. It starts with M, and every command has all its values.";
    }

    private bool Follow()
    {
        Spaces();
        if (next == data.Length || data[next] is not ('M' or 'm')) return false;
        while (next < data.Length)
        {
            var command = data[next++];
            Spaces();
            if (command is 'Z' or 'z')
            {
                (here, previous) = (start, 'Z');
                continue;
            }
            do
            {
                if (!Step(command)) return false;
                // More points after a move are lines.
                command = command switch { 'M' => 'L', 'm' => 'l', _ => command };
            } while (More());
        }
        return true;
    }

    private bool Step(char command)
    {
        var kind = char.ToUpperInvariant(command);
        var v = new double[kind switch { 'H' or 'V' => 1, 'M' or 'L' or 'T' => 2, 'S' or 'Q' => 4, 'C' => 6, 'A' => 7, _ => 0 }];
        if (v.Length == 0) return false;
        for (var i = 0; i < v.Length; i++)
        {
            if (i > 0) Separator();
            if (!(kind == 'A' && i is 3 or 4 ? Flag(out v[i]) : Number(out v[i]))) return false;
        }
        var from = command == kind ? default : here;
        (double X, double Y) Point(int i) => (from.X + v[i], from.Y + v[i + 1]);
        // S and T begin with the control point of the curve before them, mirrored.
        (double X, double Y) Mirrored(char curve) => previous == curve ? (2 * here.X - control.X, 2 * here.Y - control.Y) : here;
        switch (kind)
        {
            case 'M': start = here = Point(0); break;
            case 'L': here = Point(0); break;
            case 'H': here.X = from.X + v[0]; break;
            case 'V': here.Y = from.Y + v[0]; break;
            case 'C': Visit(Point(0)); control = Point(2); here = Point(4); break;
            case 'S': Visit(Mirrored('C')); control = Point(0); here = Point(2); break;
            case 'Q': control = Point(0); here = Point(2); break;
            case 'T': control = Mirrored('Q'); here = Point(0); break;
            default:
                if (v[0] < 0 || v[1] < 0) return false;
                Arc(v[0], v[1], v[2], v[3] == 1, v[4] == 1, Point(5));
                here = Point(5);
                break;
        }
        previous = kind switch { 'S' => 'C', 'T' => 'Q', _ => kind };
        if (previous is 'C' or 'Q') Visit(control);
        Visit(here);
        return true;
    }

    // Written so that infinity and NaN are outside too.
    private void Visit((double X, double Y) p)
    {
        if (p.X >= -Slack && p.X <= Width + Slack && p.Y >= -Slack && p.Y <= Height + Slack) return;
        outside ??= string.Create(CultureInfo.InvariantCulture, $"A picture stays in its box of {Width} by {Height}. This path goes to {p.X:G6},{p.Y:G6}.");
    }

    // Visits the points where an arc is furthest left, right, up and down. The steps are those of the SVG
    // specification, "Conversion from endpoint to center parameterization".
    private void Arc(double rx, double ry, double degrees, bool large, bool clockwise, (double X, double Y) end)
    {
        // Browsers count with less precision, so values far beyond the box could be drawn somewhere else.
        if (rx > Width || ry > Width || Math.Abs(degrees) > 360)
        {
            outside ??= $"A picture stays in its box of {Width} by {Height}. An arc has radii of at most {Width} and turns by at most 360 degrees.";
            return;
        }
        if (rx == 0 || ry == 0 || here == end) return;
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
        var (dx, dy) = ((here.X - end.X) / 2, (here.Y - end.Y) / 2);
        // Half the way between the end points, on a circle of radius 1.
        var (x, y) = ((cos * dx + sin * dy) / rx, (cos * dy - sin * dx) / ry);
        var length = x * x + y * y;
        if (length > 1)
        {
            // Radii too small to reach the end grow until they do.
            var grow = Math.Sqrt(length);
            (rx, ry, x, y, length) = (rx * grow, ry * grow, x / grow, y / grow, 1);
        }
        var away = Math.Sqrt(1 / length - 1) * (large == clockwise ? -1 : 1);
        var (cx, cy) = (away * y, -away * x);
        var first = Math.Atan2(y - cy, x - cx);
        var sweep = Math.Atan2(-y - cy, -x - cx) - first;
        if (clockwise && sweep < 0) sweep += 2 * Math.PI;
        if (!clockwise && sweep > 0) sweep -= 2 * Math.PI;
        var middle = (X: cos * rx * cx - sin * ry * cy + (here.X + end.X) / 2, Y: sin * rx * cx + cos * ry * cy + (here.Y + end.Y) / 2);
        var (across, down) = (Math.Atan2(-ry * sin, rx * cos), Math.Atan2(ry * cos, rx * sin));
        foreach (var angle in new[] { across, across + Math.PI, down, down + Math.PI })
        {
            var turn = Math.IEEERemainder(angle - first, 2 * Math.PI);
            if (clockwise && turn < 0) turn += 2 * Math.PI;
            if (!clockwise && turn > 0) turn -= 2 * Math.PI;
            if (Math.Abs(turn) > Math.Abs(sweep)) continue;
            var (s, c) = Math.SinCos(angle);
            Visit((middle.X + rx * cos * c - ry * sin * s, middle.Y + rx * sin * c + ry * cos * s));
        }
    }

    // The letter is left out when the same command follows. After a comma there has to be a number.
    private bool More()
    {
        Spaces();
        if (next == data.Length || char.IsAsciiLetter(data[next])) return false;
        Separator();
        return true;
    }

    private void Spaces()
    {
        while (next < data.Length && data[next] == ' ') next++;
    }

    private void Separator()
    {
        Spaces();
        if (next < data.Length && data[next] == ',') next++;
        Spaces();
    }

    private bool Number(out double value)
    {
        var begin = next;
        if (next < data.Length && data[next] == '-') next++;
        var digits = Digits();
        if (next < data.Length && data[next] == '.')
        {
            next++;
            digits = Digits();
        }
        value = 0;
        return digits > 0 && double.TryParse(data.AsSpan(begin, next - begin), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
    }

    private int Digits()
    {
        var begin = next;
        while (next < data.Length && char.IsAsciiDigit(data[next])) next++;
        return next - begin;
    }

    // A flag is a single character, so 01200 is the flags 0 and 1 and the number 200.
    private bool Flag(out double value)
    {
        value = next < data.Length && data[next] == '1' ? 1 : 0;
        return next < data.Length && data[next++] is '0' or '1';
    }
}
