using System.Text.Json.Serialization;

namespace LearnForge.Core;

// How the topics of one entry of the tree are shown: large cards on a grid of four columns, in the colours of the subject.
public sealed record DesignScreen(
    string Title,
    string Summary,
    DesignGround Ground,
    DesignCard[] Cards,
    // The cards of a row are joined, because they are best done one after another.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool Joined = false,
    // A typewriter title, for subjects whose cards begin with code.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool Code = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DesignOpening? Opening = null);
