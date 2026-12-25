using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LearnForge.Core;

// Compiles design/1 files. Problems are LF120 and concern only the design; they never block the pack it belongs to.
public static partial class DesignEngine
{
    public const string Format = "design/1";
    public const int MaxSourceBytes = 200_000;
    private const string Code = "LF120";

    public static DesignCompilation Compile(string source)
    {
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(source)));
        try
        {
            if (Encoding.UTF8.GetByteCount(source) > MaxSourceBytes) return new(null, [new(Code, "$", "A design exceeds 200 KB.")], hash);
            var design = Json.Read<CourseDesign>(source);
            return new(design, Validate(design), hash);
        }
        catch (JsonException e) { return new(null, [new(Code, "$", e.Message)], hash); }
    }

    public static Diagnostic[] Validate(CourseDesign design)
    {
        var errors = new List<Diagnostic>();
        void Error(string path, string message) => errors.Add(new(Code, path, message));
        if (design.Format != Format) Error("format", $"Unknown design format. Supported: {Format}.");
        if (string.IsNullOrWhiteSpace(design.PackId) || design.PackId.Length > 100) Error("packId", "Name the pack this design belongs to.");
        if (design.Revision < 1) Error("revision", "Revisions start at 1.");
        if (!Enum.IsDefined(design.View)) Error("view", "Use path, network, workbook, cards, tree or blocks.");
        if (!Enum.IsDefined(design.Type)) Error("type", "Use system, serif, signage, condensed, rounded or grotesque.");
        if (!Enum.IsDefined(design.Corners)) Error("corners", "Use square, soft or round.");
        if (design.Lessons is { } lessons && !Enum.IsDefined(lessons)) Error("lessons", "Use standard or steps.");
        Colors(design.Palette.Light, "palette.light", Error);
        if (design.Palette.Dark is { } dark) Colors(dark, "palette.dark", Error);
        Cover(design, Error);
        if (design.View == DesignView.Network && design.Map is null) Error("map", "The network view needs a map.");
        if (design.Map is { } map) Map(map, Error);
        if (design.View == DesignView.Tree && design.Tree is null) Error("tree", "The tree view needs a tree.");
        if (design.Tree is { } tree)
        {
            Topics(tree, "tree", 1, Error);
            if (Groups(tree).SelectMany(ids => ids).GroupBy(id => id).FirstOrDefault(g => g.Count() > 1) is { } twice) Error("tree", $"'{twice.Key}' is in the tree more than once.");
        }
        if (design.View == DesignView.Blocks && (design.Blocks is null || design.Tree is null)) Error("blocks", "The blocks view needs blocks and a tree.");
        if (design.Blocks is { } stages) Stages(stages, Error);
        if (design.Tree is { } outline) Screens(outline, "tree", design.Blocks is not null, Error);
        return errors.ToArray();
    }

    // Checks the names a design uses against the pack it is drawn for. Run it again whenever the pack changes.
    public static Diagnostic[] ValidateFor(CourseDesign design, Pack pack)
    {
        var errors = new List<Diagnostic>();
        void Error(string path, string message) => errors.Add(new(Code, path, message));
        if (design.PackId != pack.Id) Error("packId", $"This design is for '{design.PackId}', not '{pack.Id}'.");
        if (design.View == DesignView.Network && pack.Network is null) Error("view", "This pack has no network.");
        if (design.View is DesignView.Tree or DesignView.Blocks && pack.Network is null) Error("view", "This view needs a pack with a network, because its lines decide which topics are open.");
        if (design.Tree is { } tree && !Groups(tree).SelectMany(ids => ids).ToHashSet().SetEquals(pack.Objectives.Select(o => o.Id))) Error("tree", "Put every objective of the pack in the tree, and no others.");
        if (design.Blocks is { } stages) BlocksFor(stages, design.Tree ?? [], pack, Error);
        if (design.Map is { } map)
        {
            if (pack.Network is not { } network) Error("map", "This pack has no network to draw.");
            else
            {
                if (!map.Lines.Select(l => l.LineId).ToHashSet().SetEquals(network.Lines.Select(l => l.Id))) Error("map", "Draw every line of the pack exactly once.");
                foreach (var line in map.Lines)
                    if (network.Lines.FirstOrDefault(l => l.Id == line.LineId) is { } known
                        && !known.ObjectiveIds.SequenceEqual(line.Path.Where(p => p.ObjectiveId is not null).Select(p => p.ObjectiveId!)))
                        Error("map/" + line.LineId, "The stops on this path must match the pack's line, in the same order.");
                foreach (var id in (map.Labels ?? []).Keys.Where(id => !pack.Objectives.Any(o => o.Id == id))) Error("map/labels", $"Unknown objective '{id}'.");
            }
        }
        return errors.ToArray();
    }

    private static void Topics(DesignTopic[] topics, string path, int depth, Action<string, string> error)
    {
        if (topics.Length is < 1 or > 20) error(path, "A branch has 1–20 entries.");
        if (depth > 4) { error(path, "A tree is at most four levels deep."); return; }
        if (topics.Select(t => t.Title).Distinct().Count() != topics.Length) error(path, "Entries next to each other need different titles.");
        for (var i = 0; i < topics.Length; i++)
        {
            var (topic, here) = (topics[i], $"{path}/{i}");
            if (string.IsNullOrWhiteSpace(topic.Title) || topic.Title.Length > 60) error(here, "A title has 1–60 characters.");
            if (topic.Topics is null == topic.ObjectiveIds is null) { error(here, "An entry has either topics or objectiveIds."); continue; }
            if (topic.Topics is { } inner) Topics(inner, here, depth + 1, error);
            else if (topic.ObjectiveIds!.Length is < 1 or > 12) error(here, "A group has 1–12 objectives.");
        }
    }

    private static IEnumerable<string[]> Groups(DesignTopic[] topics) =>
        topics.SelectMany(t => t.Topics is { } inner ? Groups(inner) : [t.ObjectiveIds ?? []]);

    private static void Colors(DesignColors c, string path, Action<string, string> error)
    {
        var all = new[] { c.Paper, c.Surface, c.Ink, c.Muted, c.Line, c.Primary, c.OnPrimary, c.Accent, c.OnAccent };
        if (!all.Append(c.Deep ?? c.Paper).All(ColorContrast.IsHex)) { error(path, "Every colour is a six-digit hex value such as #1A2B3C."); return; }
        void Need(string name, string first, string second, double minimum)
        {
            var ratio = ColorContrast.Ratio(first, second);
            // Rounded down, so a failing 4.496 is never reported as 4.50.
            if (ratio < minimum) error(path, string.Create(CultureInfo.InvariantCulture, $"{name} is {Math.Floor(ratio * 100) / 100:0.00}:1 and needs {minimum:0.0}:1."));
        }
        Need("Ink on paper", c.Ink, c.Paper, 4.5);
        Need("Ink on surface", c.Ink, c.Surface, 4.5);
        Need("Muted on paper", c.Muted, c.Paper, 4.5);
        Need("Muted on surface", c.Muted, c.Surface, 4.5);
        Need("Text on primary", c.OnPrimary, c.Primary, 4.5);
        Need("Primary on paper", c.Primary, c.Paper, 3);
        Need("Text on accent", c.OnAccent, c.Accent, 4.5);
        if (c.Deep is { } deep) { Need("Ink on deep", c.Ink, deep, 4.5); Need("Muted on deep", c.Muted, deep, 4.5); }
    }

    private static void Cover(CourseDesign design, Action<string, string> error)
    {
        var cover = design.Cover;
        var mark = new StringInfo(cover.Mark ?? "").LengthInTextElements;
        if (string.IsNullOrWhiteSpace(cover.Mark) || mark > 3 || cover.Mark.Length > 24 || cover.Mark.Any(char.IsControl)) error("cover.mark", "The mark has one to three characters.");
        if (!Enum.IsDefined(cover.Background) || !Enum.IsDefined(cover.Foreground)) { error("cover", "Use two palette names."); return; }
        foreach (var (name, colors) in new[] { ("light", design.Palette.Light), ("dark", design.Palette.Dark) })
        {
            if (colors is null) continue;
            var (back, front) = (Pick(colors, cover.Background), Pick(colors, cover.Foreground));
            // Cover marks are large bold text.
            if (ColorContrast.IsHex(back) && ColorContrast.IsHex(front) && ColorContrast.Ratio(back, front) < 3) error("cover", $"The {name} cover colours need 3.0:1.");
        }
    }

    private static string Pick(DesignColors c, PaletteColor name) => name switch
    {
        PaletteColor.Paper => c.Paper,
        PaletteColor.Surface => c.Surface,
        PaletteColor.Ink => c.Ink,
        PaletteColor.Muted => c.Muted,
        PaletteColor.Line => c.Line,
        PaletteColor.Primary => c.Primary,
        PaletteColor.OnPrimary => c.OnPrimary,
        PaletteColor.Accent => c.Accent,
        _ => c.OnAccent,
    };

    private static void Map(DesignMap map, Action<string, string> error)
    {
        if (map.Width is < 200 or > 4000 || map.Height is < 100 or > 4000) error("map", "A map is 200–4000 wide and 100–4000 high.");
        if (map.Lines.Length is < 2 or > 14 || map.Lines.Select(l => l.LineId).Distinct().Count() != map.Lines.Length) error("map", "Draw 2–14 distinct lines.");
        foreach (var line in map.Lines)
        {
            var path = "map/" + line.LineId;
            // Line codes are white text on the line colour.
            if (!ColorContrast.IsHex(line.Color)) error(path, "A line colour is a six-digit hex value.");
            else if (ColorContrast.Ratio(line.Color, "#ffffff") < 4.5) error(path, "A line colour needs 4.5:1 against white, because its code is white text.");
            if (line.Path.Length is < 2 or > 100) { error(path, "A path has 2–100 points."); continue; }
            if (line.Path.Any(p => p.X < 0 || p.Y < 0 || p.X > map.Width || p.Y > map.Height)) error(path, "Every point must be inside the map.");
            foreach (var (a, b) in line.Path.Zip(line.Path.Skip(1)))
            {
                var (dx, dy) = (Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
                if ((dx == 0 && dy == 0) || (dx != 0 && dy != 0 && dx != dy)) { error(path, $"The segment at {a.X},{a.Y} must be horizontal, vertical or 45°."); break; }
            }
        }
        foreach (var stop in map.Lines.SelectMany(l => l.Path).Where(p => p.ObjectiveId is not null).GroupBy(p => p.ObjectiveId!))
            if (stop.Select(p => p.X).Distinct().Count() > 1) error("map/" + stop.Key, "An interchange has the same x on every line.");
        if ((map.Labels ?? []).Values.Any(l => !Enum.IsDefined(l.Side))) error("map/labels", "Use above, below, left or right.");
    }
}
