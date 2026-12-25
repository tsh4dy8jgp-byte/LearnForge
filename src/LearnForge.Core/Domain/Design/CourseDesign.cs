using System.Text.Json.Serialization;

namespace LearnForge.Core;

// A pack's look: a choice among things LearnForge already draws. It never carries CSS, HTML, scripts, addresses or files.
// It has its own revision because a new pack version restarts readiness streaks, and a colour change must not.
public sealed record CourseDesign(
    string Format,
    string PackId,
    int Revision,
    DesignView View,
    DesignType Type,
    DesignCorners Corners,
    DesignPalette Palette,
    DesignCover Cover,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DesignMap? Map = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DesignLessons? Lessons = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DesignTopic[]? Tree = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DesignStage[]? Blocks = null);
