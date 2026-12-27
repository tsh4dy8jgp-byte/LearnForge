using System.Text.RegularExpressions;

namespace LearnForge.Core;

// The blocks view: a map of the whole course, and a screen of large cards for each subject in the tree.
public static partial class DesignEngine
{
    private const int MapColumns = 8;
    private const int ScreenColumns = 4;

    [GeneratedRegex(@"\A[MmLlHhVvCcSsQqTtAaZz0-9 ,.\-]{1,1500}\z")]
    private static partial Regex PathData();

    /// <summary>What a block is called in <c>after</c> and <c>lines</c>.</summary>
    private static string? Key(DesignBlock block) => block.ObjectiveId ?? block.BlueprintId;

    private static void Stages(DesignStage[] stages, Action<string, string> error)
    {
        if (stages.Length is < 1 or > 12) error("blocks", "A block map has 1–12 parts.");
        if (stages.Select(s => s.Id).Distinct().Count() != stages.Length) error("blocks", "Every part needs its own ID.");
        var all = stages.SelectMany(s => s.Blocks).Select(Key).Where(k => k is not null).ToArray();
        if (all.GroupBy(k => k).FirstOrDefault(g => g.Count() > 1) is { } twice) error("blocks", $"'{twice.Key}' is on the map more than once.");
        foreach (var stage in stages)
        {
            var path = "blocks/" + stage.Id;
            if (!Regex.IsMatch(stage.Id, @"\A[a-z][a-z0-9-]{0,40}\z")) error(path, "A part's ID has small letters, digits and hyphens.");
            Text(path + "/short", stage.Short, 30, error);
            Text(path + "/title", stage.Title, 60, error);
            Text(path + "/rule", stage.Rule, 160, error);
            if (!Enum.IsDefined(stage.Ground)) error(path, "Use paper, surface, deep, ink or primary.");
            if (stage.Blocks.Length is < 1 or > 60) { error(path, "A part has 1–60 blocks."); continue; }
            var here = stage.Blocks.Select(Key).ToHashSet();
            foreach (var block in stage.Blocks)
            {
                var at = path + "/" + (Key(block) ?? "?");
                if (block.ObjectiveId is null == block.BlueprintId is null) error(at, "A block names either an objective or a blueprint.");
                if (block.Title is { } title) Text(at, title, 60, error);
                if (block.After is not null && block.ObjectiveId is not null) error(at, "Only an exam has 'after'. A topic takes it from the pack.");
                if (block.After?.FirstOrDefault(id => !all.Contains(id)) is { } unknown) error(at, $"'{unknown}' is not on the map.");
                if (block.Lines?.FirstOrDefault(id => !here.Contains(id) || id == Key(block)) is { } far) error(at, $"A line cannot come from '{far}'. It joins two blocks of the same part.");
                foreach (var data in new[] { block.Picture?.Line, block.Picture?.Fill, block.Picture?.AccentLine, block.Picture?.AccentFill })
                {
                    if (data is null) continue;
                    if (!PathData().IsMatch(data)) error(at, "A picture holds SVG path data only.");
                    else if (PicturePath.Problem(data) is { } problem) error(at, problem);
                }
            }
            Grid(path, stage.Blocks.Select(b => (b.Column, b.Row, b.Width)), MapColumns, error);
            if (stage.InOneRow != 0 && (stage.InOneRow is < 2 or > MapColumns || stage.InOneRow > stage.Blocks.Length
                || stage.Blocks.Take(stage.InOneRow).Where((b, i) => b.Column != i || b.Row != 0 || b.Width > 1).Any()))
                error(path, "inOneRow joins the first 2–8 blocks, which stand next to each other from the first column of the first row.");
        }
    }

    // On the way from the top of the tree to each group there is exactly one screen.
    private static void Screens(DesignTopic[] topics, string path, bool wanted, Action<string, string> error)
    {
        for (var i = 0; i < topics.Length; i++)
        {
            var (topic, here) = (topics[i], $"{path}/{i}");
            if (topic.Screen is not { } screen)
            {
                if (topic.Topics is { } inner) Screens(inner, here, wanted, error);
                else if (wanted) error(here, $"'{topic.Title}' has no screen.");
                continue;
            }
            if (topic.Topics is { } below) Screens(below, here, false, error);
            if (Nested(topic)) error(here, $"'{topic.Title}' has a screen and so has an entry below it.");
            Screen(screen, here + "/screen", error);
        }
    }

    private static bool Nested(DesignTopic topic) => (topic.Topics ?? []).Any(t => t.Screen is not null || Nested(t));

    private static void Screen(DesignScreen screen, string path, Action<string, string> error)
    {
        Text(path + "/title", screen.Title, 60, error);
        Text(path + "/summary", screen.Summary, 160, error);
        if (!Enum.IsDefined(screen.Ground)) error(path, "Use paper, surface, deep, ink or primary.");
        if (screen.Cards.Length is < 1 or > 24) error(path, "A screen has 1–24 cards.");
        foreach (var card in screen.Cards)
        {
            string?[] names = [card.ObjectiveId, card.CrossCheckId, card.BlueprintId];
            var at = path + "/" + (names.FirstOrDefault(n => n is not null) ?? "?");
            if (names.Count(n => n is not null) != 1) error(at, "A card names an objective, a cross-check or a blueprint.");
            if (card.Title is { } title) Text(at, title, 60, error);
            if (card.Summary is { } summary) Text(at, summary, 200, error);
            if (card.Code is { } code) Text(at, code, 200, error);
        }
        if (screen.Cards.GroupBy(c => (c.ObjectiveId, c.CrossCheckId, c.BlueprintId)).Any(g => g.Count() > 1)) error(path, "A card is on this screen more than once.");
        Grid(path, screen.Cards.Select(c => (c.Column, c.Row, c.Width)), ScreenColumns, error);
        if (screen.Opening is { } opening) Opening(opening, path + "/opening", error);
    }

    private static void Opening(DesignOpening o, string path, Action<string, string> error)
    {
        object?[] kinds = [o.Answer, o.Requests, o.Source, o.Comparison, o.Curves, o.Terminal, o.Form, o.Network];
        if (kinds.Count(k => k is not null) != 1) { error(path, "An opening picture is of exactly one kind."); return; }
        string?[] words = o switch
        {
            { Answer: { } a } => [a.Question, a.Outer, a.Inner, a.Reply, a.Note],
            { Requests: { } r } => r.SelectMany(x => new[] { x.Title, x.Text }).ToArray(),
            { Source: { } s } => [s.Title, s.Before, s.Marked, s.After, s.Question, s.Reply, s.Reference],
            { Comparison: { } c } => [c.Note, .. c.Versions.Select(v => v.Title)],
            { Curves: { } c } => [c.Stop, c.Rising, c.Falling, c.Description],
            { Terminal: { } t } => t.Select(x => x.Command ?? x.Marked ?? x.Text).ToArray(),
            { Form: { } f } => [f.Before, f.Marked, f.After, .. f.Fields.SelectMany(x => new[] { x.Name, x.Value, x.Result })],
            _ => [o.Network!.Title, o.Network.Door, o.Network.DoorNote, o.Network.Resource, .. o.Network.Teams, .. o.Network.Parts],
        };
        if (words.Length is < 1 or > 40 || words.Any(w => w is null || w.Length > 200)) error(path, "Fill in every text, with at most 200 characters each.");
        if (o.Requests?.Any(r => !Enum.IsDefined(r.Tone)) == true) error(path, "Use soft, accent or ink.");
        if (o.Comparison is { } comparison && (comparison.Versions.Length is < 2 or > 3
            || comparison.Versions.Any(v => v.Results.Length is < 5 or > 60 || v.Results.Length != comparison.Versions[0].Results.Length || v.Results.Any(r => r is not ('0' or '1')))))
            error(path, "Compare 2 or 3 versions on the same 5–60 cases. Results are written with 0 and 1.");
    }

    private static void BlocksFor(DesignStage[] stages, DesignTopic[] tree, Pack pack, Action<string, string> error)
    {
        var objectives = pack.Objectives.Select(o => o.Id).ToHashSet();
        var blueprints = pack.Blueprints.Select(b => b.Id).ToHashSet();
        var checks = pack.CrossCheckObjectives();
        var blocks = stages.SelectMany(s => s.Blocks).ToArray();
        if (!blocks.Where(b => b.ObjectiveId is not null).Select(b => b.ObjectiveId!).ToHashSet().SetEquals(objectives)) error("blocks", "Put every objective of the pack on the map, and no others.");
        if (blocks.FirstOrDefault(b => b.BlueprintId is { } id && !blueprints.Contains(id)) is { } exam) error("blocks", $"Unknown blueprint '{exam.BlueprintId}'.");
        if (objectives.FirstOrDefault(blueprints.Contains) is { } both && blocks.Any(b => b.BlueprintId == both)) error("blocks", $"'{both}' is both an objective and a blueprint.");
        void Visit(DesignTopic[] topics, string path)
        {
            for (var i = 0; i < topics.Length; i++)
            {
                var (topic, here) = (topics[i], $"{path}/{i}");
                if (topic.Topics is { } inner) Visit(inner, here);
                if (topic.Screen is not { } screen) continue;
                var cards = screen.Cards.Where(c => c.ObjectiveId is not null).Select(c => c.ObjectiveId!).ToHashSet();
                if (Groups([topic]).SelectMany(ids => ids).FirstOrDefault(id => !cards.Contains(id)) is { } missing) error(here, $"The screen has no card for '{missing}'.");
                foreach (var card in screen.Cards)
                    if (card.ObjectiveId is { } o && !objectives.Contains(o) || card.BlueprintId is { } b && !blueprints.Contains(b) || card.CrossCheckId is { } c && !checks.Contains(c))
                        error(here, $"Unknown objective, cross-check or blueprint '{card.ObjectiveId ?? card.CrossCheckId ?? card.BlueprintId}'.");
            }
        }
        Visit(tree, "tree");
    }

    private static void Grid(string path, IEnumerable<(int Column, int Row, int Width)> places, int columns, Action<string, string> error)
    {
        var taken = new HashSet<(int, int)>();
        foreach (var (column, row, width) in places)
        {
            var wide = Math.Max(1, width);
            if (column < 0 || row is < 0 or > 20 || width < 0 || column + wide > columns) { error(path, $"Column {column}, row {row}, width {wide} is outside the {columns} columns."); continue; }
            if (Enumerable.Range(column, wide).Any(c => !taken.Add((c, row)))) error(path, $"Two entries share column {column} of row {row}.");
        }
    }

    private static void Text(string path, string text, int most, Action<string, string> error)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > most) error(path, $"A text here has 1–{most} characters.");
    }
}
