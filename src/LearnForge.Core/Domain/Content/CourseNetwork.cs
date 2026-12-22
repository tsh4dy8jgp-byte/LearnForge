namespace LearnForge.Core;

// A map over the objectives, for subjects where skills depend on each other.
public sealed record CourseNetwork(NetworkLine[] Lines)
{
    // Stops that only planned lines reach. They have no lessons or questions yet and can't be studied.
    public IReadOnlySet<string> PlannedStops()
    {
        var open = Lines.Where(l => !l.Planned).SelectMany(l => l.ObjectiveIds).ToHashSet();
        return Lines.Where(l => l.Planned).SelectMany(l => l.ObjectiveIds).Where(id => !open.Contains(id)).ToHashSet();
    }
}
