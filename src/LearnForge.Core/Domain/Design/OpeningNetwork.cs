namespace LearnForge.Core;

// Teams that reach one resource through one door, all inside one network.
public sealed record OpeningNetwork(
    string Title,
    string[] Teams,
    string Door,
    string DoorNote,
    string Resource,
    string[] Parts);
