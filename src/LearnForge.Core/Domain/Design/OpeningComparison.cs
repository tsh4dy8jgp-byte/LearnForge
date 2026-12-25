namespace LearnForge.Core;

// The same cases for two or three versions, one cell for each case.
public sealed record OpeningComparison(
    OpeningVersion[] Versions,
    string Note);
