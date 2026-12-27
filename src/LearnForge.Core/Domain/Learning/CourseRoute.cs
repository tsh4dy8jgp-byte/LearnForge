namespace LearnForge.Core;

// Minutes is present only when every stop on the route has an estimate.
public sealed record CourseRoute(
    string To,
    RouteLeg[] Legs,
    int Stops,
    int Changes,
    int? Minutes);
