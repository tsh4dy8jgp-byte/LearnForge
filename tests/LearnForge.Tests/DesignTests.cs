using LearnForge.Core;
using Xunit;

namespace LearnForge.Tests;

public class DesignTests
{
    private static readonly string Source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "packs", "data-engineering.design.json"));
    private static readonly CourseDesign Design = DesignEngine.Compile(Source).Design!;
    private static readonly Pack Data = TestApi.LoadPack("data-engineering");

    private static void Has(string text, CourseDesign design) =>
        Assert.Contains(DesignEngine.Validate(design), d => d.Code == "LF120" && d.Message.Contains(text));
    private static CourseDesign Light(Func<DesignColors, DesignColors> change) => Design with { Palette = new(change(Design.Palette.Light)) };
    private static CourseDesign Line(Func<MapLine, MapLine> change) => Design with { Map = Design.Map! with { Lines = Design.Map.Lines.Select(change).ToArray() } };

    [Fact] public void The_bundled_design_fits_its_pack()
    {
        Assert.Empty(DesignEngine.Validate(Design));
        Assert.Empty(DesignEngine.ValidateFor(Design, Data));
    }

    [Fact] public void Low_contrast_is_refused()
    {
        // #797979 is 4.35:1 on white.
        Has("4.35:1 and needs 4.5:1", Light(c => c with { Ink = "#797979", Surface = "#ffffff" }));
        Has("Text on accent", Light(c => c with { OnAccent = "#ffffff" }));
        Has("Primary on paper", Light(c => c with { Primary = "#eeeeee", OnPrimary = "#000000" }));
        Has("because its code is white text", Line(l => l with { Color = "#FFC21A" }));
        Assert.Contains(DesignEngine.Validate(Design with { Palette = new(Design.Palette.Light, Design.Palette.Light with { Ink = "#eeeeee" }) }), d => d.Path == "palette.dark");
    }

    [Fact] public void Only_plain_choices_are_accepted()
    {
        Has("six-digit hex", Light(c => c with { Paper = "url(x)" }));
        Has("six-digit hex", Light(c => c with { Paper = "#ffffff\n" }));
        Has("one to three characters", Design with { Cover = Design.Cover with { Mark = "LONG" } });
        Has("needs a map", Design with { Map = null });
        Assert.False(DesignEngine.Compile(Source.Replace("\"view\"", "\"css\": \"x\", \"view\"")).Success);
        Assert.False(DesignEngine.Compile("[]").Success);
        Assert.False(DesignEngine.Compile("not json").Success);
    }

    [Fact] public void Map_geometry_and_names_are_checked()
    {
        Has("45°", Line(l => l.LineId == "sql" ? l with { Path = [new(0, 0), new(10, 7)] } : l));
        Has("inside the map", Line(l => l with { Path = [new(0, 0), new(9999, 0)] }));
        Has("same x on every line", Line(l => l.LineId == "sql" ? l with { Path = l.Path.Select(p => p with { X = p.X + 1 }).ToArray() } : l));
        Assert.Contains(DesignEngine.ValidateFor(Line(l => l.LineId == "sql" ? l with { Path = [.. l.Path.Reverse()] } : l), Data), d => d.Message.Contains("same order"));
        Assert.Contains(DesignEngine.ValidateFor(Design, TestApi.LoadPack("evidence-lab")), d => d.Path == "packId");
    }

    [Fact] public void A_topic_tree_holds_every_objective_once()
    {
        var ids = Data.Objectives.Select(o => o.Id).ToArray();
        CourseDesign Tree(params DesignTopic[] topics) => Design with { View = DesignView.Tree, Map = null, Tree = topics };
        var groups = ids.Chunk(6).Select((chunk, i) => new DesignTopic("Group " + i, ObjectiveIds: chunk)).ToArray();
        var good = Tree([new DesignTopic("Branch", groups[..1]), .. groups[1..]]);
        Assert.Empty(DesignEngine.Validate(good));
        Assert.Empty(DesignEngine.ValidateFor(good, Data));
        // The tree survives a round trip, and designs without one do not mention it.
        Assert.Equal(6, DesignEngine.Compile(Json.Write(good)).Design!.Tree![0].Topics![0].ObjectiveIds!.Length);
        Assert.DoesNotContain("\"tree\"", Json.Write(Design));

        Has("needs a tree", Design with { View = DesignView.Tree });
        Has("more than once", Tree([.. groups, new DesignTopic("Again", ObjectiveIds: [ids[0]])]));
        Has("either topics or objectiveIds", Tree(new DesignTopic("Empty")));
        Has("different titles", Tree(new DesignTopic("Same", ObjectiveIds: [ids[0]]), new DesignTopic("Same", ObjectiveIds: [ids[1]])));
        Has("1–60 characters", Tree(new DesignTopic(" ", ObjectiveIds: ids[..1])));
        Has("1–12 objectives", Tree(new DesignTopic("Wide", ObjectiveIds: ids[..13])));
        Has("four levels", Tree(new DesignTopic("1", [new("2", [new("3", [new("4", [new("5", ObjectiveIds: ids[..1])])])])])));
        Assert.Contains(DesignEngine.ValidateFor(Tree(groups[1..]), Data), d => d.Message.Contains("every objective"));
        Assert.Contains(DesignEngine.ValidateFor(good, TestApi.LoadPack("evidence-lab")), d => d.Path == "view");
    }

    private static CourseDesign Foundry => DesignEngine.Compile(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "packs", "microsoft-foundry.design.json"))).Design!;
    private static CourseDesign Blocks(CourseDesign design, int stage, int block, Func<DesignBlock, DesignBlock> change) => design with
    {
        Blocks = design.Blocks!.Select((s, i) => i != stage ? s : s with { Blocks = s.Blocks.Select((b, j) => j == block ? change(b) : b).ToArray() }).ToArray(),
    };

    [Fact] public void A_block_map_shows_every_objective_once_on_a_grid()
    {
        var design = Foundry;
        var pack = TestApi.LoadPack("microsoft-foundry");
        var stage = design.Blocks![0];
        Has("needs blocks", design with { Blocks = null });
        Has("needs its own ID", design with { Blocks = [stage, stage] });
        Has("on the map more than once", Blocks(design, 0, 1, b => b with { ObjectiveId = stage.Blocks[0].ObjectiveId }));
        Has("either an objective or a blueprint", Blocks(design, 0, 0, b => b with { BlueprintId = "build" }));
        Has("share column 0", Blocks(design, 0, 1, b => b with { Column = 0 }));
        Has("outside the 8 columns", Blocks(design, 0, 7, b => b with { Width = 2 }));
        Has("stand next to each other", Blocks(design, 0, 7, b => b with { Row = 1 }));
        Has("is not on the map", Blocks(design, 1, design.Blocks[1].Blocks.Length - 1, b => b with { After = ["nowhere"] }));
        Has("joins two blocks of the same part", Blocks(design, 1, 0, b => b with { Lines = [stage.Blocks[0].ObjectiveId!] }));
        Assert.Contains(DesignEngine.ValidateFor(design with { Blocks = design.Blocks[1..] }, pack), d => d.Message.Contains("every objective"));
        Assert.Contains(DesignEngine.ValidateFor(Blocks(design, 1, design.Blocks[1].Blocks.Length - 1, b => b with { BlueprintId = "gone" }), pack), d => d.Message.Contains("Unknown blueprint"));
        Assert.DoesNotContain("\"blocks\"", Json.Write(Design));
        Assert.DoesNotContain("\"deep\"", Json.Write(Design));
    }

    [Theory]
    [InlineData("M0 0\"/><script>")]
    [InlineData("url(#x)")]
    [InlineData("M0 0\n")]
    [InlineData("")]
    public void Pictures_hold_path_data_only(string data) =>
        Has("SVG path data only", Blocks(Foundry, 0, 0, b => b with { Picture = new(Line: data) }));

    private static CourseDesign Drawn(DesignPicture picture) => Blocks(Foundry, 0, 0, b => b with { Picture = picture });

    [Theory]
    [InlineData(" ")]
    [InlineData("z")]
    [InlineData("5 5")]
    [InlineData("L5 5")]
    [InlineData("M,5 5")]
    [InlineData("M5")]
    [InlineData("M5 5 5")]
    [InlineData("M5 5L")]
    [InlineData("M5 5h1.")]
    [InlineData("M5 5h-")]
    [InlineData("M5 5h--1")]
    [InlineData("M5 5h1,,2")]
    [InlineData("M5 5h1,")]
    [InlineData("M5 5z5")]
    [InlineData("M5 5c1 1 2 2 3")]
    [InlineData("M5 5a5 5 0 2 1 5 5")]
    [InlineData("M5 5a-5 5 0 0 1 5 5")]
    public void A_malformed_path_is_refused(string data) => Has("SVG path data only", Drawn(new(Line: data)));

    [Theory]
    [InlineData("M-3000 -3000h9000v9000h-9000z")]
    [InlineData("M10 10H99")]
    [InlineData("M10 10V-3")]
    [InlineData("M10 10l5 5 0 90")]
    [InlineData("m10 10 90 0")]
    [InlineData("M10 10h.5.5-300")]
    // Closing a path goes back to its start, at 90.
    [InlineData("M90 10h-20zl20 0")]
    [InlineData("M10 10C10 10 10 200 20 20")]
    [InlineData("M10 10q300 0 10 10")]
    // S and T mirror the control point before them: here to 132,46 and to 100,46.
    [InlineData("M48 24C48 24 48 2 90 24S48 40 48 24")]
    [InlineData("M10 24Q80 2 90 24T48 24")]
    [InlineData("M10 10a5 5 0 0 1 200 0")]
    // Flags need no space after them, so this arc goes 200 to the right.
    [InlineData("M10 10a5 5 0 01200 0")]
    // Arcs that start and end in the box but leave it on the way.
    [InlineData("M10 40a40 40 0 1 1 1 0")]
    [InlineData("M10 40A38 38 0 0 0 86 40")]
    [InlineData("M38 24a40 10 90 0 1 20 0")]
    // Too small a radius grows until the arc fits.
    [InlineData("M10 24a1 1 0 0 1 80 0")]
    [InlineData("M0 0A5000 5000 0 0 1 96 0")]
    public void A_picture_cannot_leave_its_box(string data) => Has("box of 96 by 48", Drawn(new(Line: data)));

    [Fact] public void A_number_too_large_to_count_is_outside_the_box()
    {
        var huge = new string('9', 400);
        Has("box of 96 by 48", Drawn(new(Line: $"M0 0h{huge}h-{huge}")));
        Has("box of 96 by 48", Drawn(new(Line: $"M0 0a{huge} 5 0 0 1 5 5")));
        Has("box of 96 by 48", Drawn(new(Line: $"M0 0a5 5 {huge} 0 1 5 5")));
    }

    [Theory]
    // Two units around the box are allowed for the width of a stroke.
    [InlineData("M-2 -2H98V50H-2z")]
    [InlineData("m10 10 5,5-3-3z m1 , 1")]
    [InlineData("M10 10s5 5 10 10t5 5q5 0 5 5t0 5")]
    [InlineData("M5 25a19 19 0 1 0 38 0a19 19 0 1 0 -38 0z")]
    [InlineData("M10 40A38 38 0 0186 40")]
    [InlineData("M38 24a40 10 0 0 1 20 0")]
    [InlineData("M10 10a0 5 0 0 1 10 10")]
    [InlineData("M10 10a5 5 0 1 1 0 0")]
    public void A_picture_inside_its_box_is_accepted(string data) => Assert.Empty(DesignEngine.Validate(Drawn(new(Line: data))));

    [Fact] public void Every_path_of_a_picture_stays_in_the_box()
    {
        const string outside = "M10 10h900";
        Has("box of 96 by 48", Drawn(new(Fill: outside)));
        Has("box of 96 by 48", Drawn(new(AccentLine: outside)));
        Has("box of 96 by 48", Drawn(new(AccentFill: outside)));
    }

    [Fact] public void The_blocks_view_has_one_screen_on_each_way_down_the_tree()
    {
        var design = Foundry;
        var pack = TestApi.LoadPack("microsoft-foundry");
        CourseDesign First(Func<DesignTopic, DesignTopic> change) => design with { Tree = [change(design.Tree![0]), .. design.Tree[1..]] };
        CourseDesign Screen(Func<DesignScreen, DesignScreen> change) => First(t => t with { Screen = change(t.Screen!) });
        Has("has no screen", First(t => t with { Screen = null }));
        Has("has an entry below it", First(t => t with { Topics = [t.Topics![0] with { Screen = t.Screen }, .. t.Topics[1..]] }));
        Has("exactly one kind", Screen(s => s with { Opening = new() }));
        Has("exactly one kind", Screen(s => s with { Opening = s.Opening! with { Curves = new("a", "b", "c", "d") } }));
        Has("at most 200 characters", Screen(s => s with { Opening = new(Curves: new(new string('x', 201), "b", "c", "d")) }));
        Has("written with 0 and 1", Screen(s => s with { Opening = new(Comparison: new([new("A", "10101"), new("B", "1012x")], "Note")) }));
        Has("objective, a cross-check or a blueprint", Screen(s => s with { Cards = [s.Cards[0] with { BlueprintId = "build" }, .. s.Cards[1..]] }));
        Has("outside the 4 columns", Screen(s => s with { Cards = [s.Cards[0] with { Column = 4 }, .. s.Cards[1..]] }));
        Assert.Contains(DesignEngine.ValidateFor(Screen(s => s with { Cards = s.Cards[1..] }), pack), d => d.Message.Contains("no card for"));
    }

    [Fact] public void Text_on_the_deep_ground_needs_contrast() =>
        Assert.NotEmpty(DesignEngine.Validate(Foundry with { Palette = new(Foundry.Palette.Light with { Deep = "#5A34D6" }) }));
}
