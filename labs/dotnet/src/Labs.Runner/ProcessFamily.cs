using System.Runtime.InteropServices;

namespace Labs.Runner;

/// <summary>On Linux and macOS the runner leads a process group, so the engine can stop it together with its children.</summary>
internal static partial class ProcessFamily
{
    public static void LeadOwnGroup()
    {
        if (!OperatingSystem.IsWindows()) _ = SetProcessGroup(0, 0);
    }

    [LibraryImport("libc", EntryPoint = "setpgid")]
    private static partial int SetProcessGroup(int process, int group);
}
