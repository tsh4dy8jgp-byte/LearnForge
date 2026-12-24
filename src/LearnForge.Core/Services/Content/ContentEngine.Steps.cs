namespace LearnForge.Core;

public static partial class ContentEngine
{
    private const int MaxSourceLines = 200;

    // The step-by-step blocks. Each kind carries its own contents and no other.
    private static void ValidateSteps(Lesson lesson, ContentBlock block, Action<string, string> report)
    {
        void Error(string message) => report(lesson.Id, message);
        void Owns(object? contents, ContentBlockKind kind, string name)
        {
            if (contents is null == (block.Kind == kind)) Error($"A {name} block, and only a {name} block, has {name} contents.");
        }
        Owns(block.Walk, ContentBlockKind.Walk, "walk");
        Owns(block.Flow, ContentBlockKind.Flow, "flow");
        Owns(block.Beside, ContentBlockKind.Beside, "beside");
        Owns(block.Timeline, ContentBlockKind.Timeline, "timeline");
        Owns(block.Levels, ContentBlockKind.Levels, "levels");
        if (block.Kind is ContentBlockKind.Walk or ContentBlockKind.Flow or ContentBlockKind.Timeline or ContentBlockKind.Stages && Blank(block.Title)) Error($"A {block.Kind.ToString().ToLowerInvariant()} block needs a title.");
        if (block.Kind == ContentBlockKind.Key && (block.Text.Length > 240 || block.Title?.Length > 60)) Error("A key sentence has at most 240 characters and its label at most 60.");
        if (block.Kind == ContentBlockKind.Stages && block.Rows is { } stages && (stages.Length is < 3 or > 6 || stages[0].Length is < 2 or > 3)) Error("Stages have a header row and 2–5 body rows of 2–3 columns.");
        if (block.Plain is { } plain)
        {
            if (block.Kind != ContentBlockKind.Code) Error("Only code blocks have a plain view.");
            if (Blank(plain.Text) && plain.Bars is not { Length: > 0 }) Error("A plain view needs text or bars.");
            if (plain.Bars is { } bars && (bars.Length > 12 || bars.Any(b => Blank(b.Title) || b.Percent is < 0 or > 100))) Error("A plain view has at most 12 named bars from 0 to 100 percent.");
        }
        if (block.Walk is { } walk) Walk(walk, Error);
        if (block.Flow is { } flow) Flow(flow, Error);
        if (block.Beside is { } beside)
        {
            Source(beside.Code, Error);
            if (beside.Parts.Length is < 1 or > 60 || beside.Parts.Any(p => p.Lines < 1 || Blank(p.Text))) Error("Beside parts have text and cover at least one line each.");
            else if (beside.Parts.Sum(p => p.Lines) != Lines(beside.Code.Source)) Error($"The beside parts cover {beside.Parts.Sum(p => p.Lines)} lines, but the program has {Lines(beside.Code.Source)}.");
        }
        if (block.Timeline is { } timeline)
        {
            if (timeline.Spans.Length is < 1 or > 40 || timeline.Spans.Any(s => Blank(s.Title) || s.Start < 0 || s.Seconds <= 0)) Error("A timeline has 1–40 named spans with a start and a positive duration.");
            if (timeline.Asks.Length > 8 || timeline.Asks.Any(a => Blank(a.Title) || Blank(a.Answer) || a.Spans.Any(i => i < 0 || i >= timeline.Spans.Length))) Error("A timeline has at most 8 asks, each with an answer and known spans.");
        }
        if (block.Levels is { } levels && (Blank(levels.Label) || levels.Options.Length is < 2 or > 6
            || levels.Options.Any(o => Blank(o.Title) || o.Cells.Length is < 1 or > 6 || !o.Cells.Select(c => c.Title).SequenceEqual(levels.Options[0].Cells.Select(c => c.Title)) || o.Cells.Any(c => Blank(c.Title) || Blank(c.Text)))))
            Error("Levels have a label and 2–6 options, each with the same 1–6 named cells.");
    }

    private static void Walk(LessonWalk walk, Action<string> error)
    {
        Source(walk.Code, error);
        Cases(walk.Parts, walk.Cases.Select(c => (c.Title, c.Steps.Select(s => (s.Part, s.Title, s.Text)).ToArray())).ToArray(), error);
        foreach (var run in walk.Cases)
        {
            if (run.Source is { } source) Source(walk.Code with { Source = source }, error);
            var lines = Lines(run.Source ?? walk.Code.Source);
            foreach (var step in run.Steps)
            {
                if (step.Line < 1 || step.Line > lines || (step.Skipped ?? []).Any(n => n < 1 || n > lines || n == step.Line)) error($"'{step.Title}' points at a line that the program does not have.");
                if ((step.Values ?? []).Length > 12 || (step.Values ?? []).Any(v => Blank(v.Name))) error("A step shows at most 12 named values.");
            }
        }
    }

    private static void Flow(LessonFlow flow, Action<string> error)
    {
        if (flow.Actors.Length is < 2 or > 6 || flow.Actors.Any(Blank) || flow.Actors.Distinct().Count() != flow.Actors.Length) error("A flow has 2–6 distinct actors.");
        Cases(flow.Parts, flow.Cases.Select(c => (c.Title, c.Steps.Select(s => (s.Part, s.Title, s.Text)).ToArray())).ToArray(), error);
        foreach (var step in flow.Cases.SelectMany(c => c.Steps))
        {
            if (step.From < 0 || step.To < 0 || step.From >= flow.Actors.Length || step.To >= flow.Actors.Length) error($"'{step.Title}' names an unknown actor.");
            if (Blank(step.Message) || step.Message.Length > 60) error("A message has 1–60 characters.");
            if (step.Card is { } card && (Blank(card.Title) || Blank(card.Text) || Blank(card.Status))) error("A card needs a title, text and a status.");
        }
    }

    private static void Cases(string[] parts, (string Title, (int Part, string Title, string Text)[] Steps)[] cases, Action<string> error)
    {
        if (parts.Length is < 1 or > 8 || parts.Any(Blank)) error("Name 1–8 parts.");
        if (cases.Length is < 1 or > 6 || cases.Any(c => Blank(c.Title)) || cases.Select(c => c.Title).Distinct().Count() != cases.Length) error("Use 1–6 cases with distinct titles.");
        foreach (var (_, steps) in cases)
        {
            if (steps.Length is < 2 or > 60) error("A case has 2–60 steps.");
            if (steps.Any(s => Blank(s.Title) || Blank(s.Text) || s.Title.Length > 40 || s.Text.Length > 400)) error("A step has a title of at most 40 characters and a text of at most 400.");
            if (steps.Any(s => s.Part < 0 || s.Part >= parts.Length) || steps.Zip(steps.Skip(1)).Any(p => p.Second.Part < p.First.Part)) error("Steps go through the parts in order.");
        }
    }

    private static void Source(CodeSample code, Action<string> error)
    {
        if (!Identifier().IsMatch(code.Language) || Blank(code.Source) || code.Source.Length > 20_000 || Lines(code.Source) > MaxSourceLines)
            error($"A program has a lowercase language ID and at most {MaxSourceLines} lines.");
    }

    private static int Lines(string source) => source.Split('\n').Length;
    private static bool Blank(string? text) => string.IsNullOrWhiteSpace(text);
}
