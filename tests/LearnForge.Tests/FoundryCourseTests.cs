using LearnForge.Core;
using Xunit;

namespace LearnForge.Tests;

public class FoundryCourseTests
{
    private static readonly Pack Foundry = TestApi.LoadPack("microsoft-foundry");
    private static readonly CourseDesign Design = DesignEngine.Compile(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "packs", "microsoft-foundry.design.json"))).Design!;

    [Fact] public void The_bundled_pack_compiles_without_quality_warnings()
    {
        Assert.Empty(ContentEngine.Validate(Foundry));
        Assert.Empty(ContentLinter.Lint(Foundry));
        Assert.Equal(59, Foundry.AvailableObjectives().Length);
        Assert.Empty(Foundry.PlannedStops());
    }

    [Fact] public void The_design_fits_the_pack_and_has_dark_colours()
    {
        Assert.Empty(DesignEngine.Validate(Design));
        Assert.Empty(DesignEngine.ValidateFor(Design, Foundry));
        Assert.NotNull(Design.Palette.Dark);
    }

    [Fact] public void Every_stop_has_a_guide_a_lab_and_enough_practice_for_mastery()
    {
        var inLessons = Foundry.LessonQuestions();
        Assert.All(Foundry.Objectives, stop =>
        {
            Assert.Contains(Foundry.Lessons, l => l.Id == stop.Id + "-guide");
            Assert.Contains(Foundry.Lessons, l => l.Id == stop.Id + "-lab");
            Assert.True(Foundry.Questions.Where(q => q.ObjectiveIds.Contains(stop.Id) && !inLessons.Contains(q.Id))
                .Select(q => q.FamilyId).Distinct().Count() >= 3, stop.Id);
        });
    }

    [Fact] public void The_growth_lines_add_runnable_exercises()
    {
        var growth = Foundry.Network!.Lines.Where(l => l.Id is "media" or "tuning" or "enterprise" or "advanced").ToArray();
        Assert.Equal(4, growth.Length);
        Assert.All(growth, line => Assert.Equal("open-the-harbour", line.ObjectiveIds[^1]));
        Assert.Equal(25, Foundry.Lessons.Count(l => l.Id.EndsWith("-exercises", StringComparison.Ordinal)));
    }
}
