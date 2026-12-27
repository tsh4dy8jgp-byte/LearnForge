using System.Text.Json.Serialization;

namespace LearnForge.Core;

// Enough to draw a cover on a course card, without the map.
public sealed record DesignSummary(
    DesignView View,
    DesignType Type,
    DesignCorners Corners,
    DesignPalette Palette,
    DesignCover Cover,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DesignLessons? Lessons = null)
{
    public static DesignSummary From(CourseDesign d) => new(d.View, d.Type, d.Corners, d.Palette, d.Cover, d.Lessons);
}
