namespace LearnForge.Core;

// A page with one marked sentence beside the answer that uses it.
public sealed record OpeningSource(
    string Title,
    string Before,
    string Marked,
    string After,
    string Question,
    string Reply,
    string Reference);
