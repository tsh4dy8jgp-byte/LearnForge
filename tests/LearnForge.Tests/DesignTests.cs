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
}
