namespace LearnForge.Core;

// Compares drawn strokes with the author's, one by one: order, direction and position. It judges placement on the square,
// not handwriting quality.
public static class StrokeJudge
{
    public const int Size = 1000;
    public const int MaxStrokes = 40;
    public const int MaxPoints = 200;
    // The average distance a stroke may be off, as a share of the square: about one eighth.
    public const double Tolerance = 130;
    private const int Samples = 16;

    public static string? Validate(StrokePoint[][] strokes)
    {
        if (strokes.Length > MaxStrokes) return $"Use at most {MaxStrokes} strokes.";
        if (strokes.Any(s => s is null || s.Length is < 2 or > MaxPoints || s.Any(p => p is null || p.X is < 0 or > Size || p.Y is < 0 or > Size)))
            return $"A stroke needs 2–{MaxPoints} points inside the square.";
        return null;
    }

    public static GradeDetail[] Judge(StrokePoint[][] expected, StrokePoint[][] drawn)
    {
        var keys = expected.Select(Resample).ToArray();
        return Enumerable.Range(0, Math.Max(expected.Length, drawn.Length)).Select(i =>
        {
            var title = $"Stroke {i + 1}";
            if (i >= drawn.Length) return new GradeDetail(title, false, "This stroke is missing.");
            var stroke = Resample(drawn[i]);
            var reversed = stroke.Reverse().ToArray();
            double Either((double, double)[] key) => Math.Min(Distance(stroke, key), Distance(reversed, key));
            // The stroke this drawing resembles most. A tie keeps the expected position.
            var nearest = Enumerable.Range(0, keys.Length).OrderBy(j => Either(keys[j])).ThenBy(j => Math.Abs(j - i)).First();
            var close = Either(keys[nearest]) <= Tolerance;
            if (i >= expected.Length) return new GradeDetail(title, false, close ? $"This repeats stroke {nearest + 1}." : "The character has no such stroke.");
            if (Either(keys[i]) > Tolerance || (nearest != i && Either(keys[nearest]) < Either(keys[i]) / 2))
                return new GradeDetail(title, false, close && nearest != i
                    ? $"Order: this is where stroke {nearest + 1} goes."
                    : "Position: this stroke is not where it belongs.");
            return Distance(stroke, keys[i]) <= Distance(reversed, keys[i])
                ? new GradeDetail(title, true, "Order, direction and position are right.")
                : new GradeDetail(title, false, "Direction: draw this stroke the other way.");
        }).ToArray();
    }

    private static double Distance((double X, double Y)[] a, (double X, double Y)[] b) =>
        a.Zip(b, (p, q) => Math.Sqrt((p.X - q.X) * (p.X - q.X) + (p.Y - q.Y) * (p.Y - q.Y))).Average();

    // Evenly spaced points along the stroke, so drawing speed and the number of recorded points don't matter.
    private static (double X, double Y)[] Resample(StrokePoint[] stroke)
    {
        var lengths = stroke.Zip(stroke.Skip(1), (p, q) => Math.Sqrt(Math.Pow(p.X - q.X, 2) + Math.Pow(p.Y - q.Y, 2))).ToArray();
        var total = lengths.Sum();
        var points = new (double X, double Y)[Samples];
        var segment = 0;
        var before = 0.0;
        for (var i = 0; i < Samples; i++)
        {
            var at = total * i / (Samples - 1);
            while (segment < lengths.Length - 1 && before + lengths[segment] < at) before += lengths[segment++];
            var share = lengths[segment] == 0 ? 0 : Math.Min(1, (at - before) / lengths[segment]);
            points[i] = (stroke[segment].X + (stroke[segment + 1].X - stroke[segment].X) * share,
                stroke[segment].Y + (stroke[segment + 1].Y - stroke[segment].Y) * share);
        }
        return points;
    }
}
