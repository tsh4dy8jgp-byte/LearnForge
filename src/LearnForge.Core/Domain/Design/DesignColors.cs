namespace LearnForge.Core;

// Success, warning, danger and focus colours stay with the site and cannot be set here.
public sealed record DesignColors(
    string Paper,
    string Surface,
    string Ink,
    string Muted,
    string Line,
    string Primary,
    string OnPrimary,
    string Accent,
    string OnAccent);
