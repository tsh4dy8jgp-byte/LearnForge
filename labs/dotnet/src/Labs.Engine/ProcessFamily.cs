using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Labs.Engine;

/// <summary>A process with everything it starts: a job object on Windows, a process group elsewhere.</summary>
internal abstract partial class ProcessFamily : IDisposable
{
    public static ProcessFamily Of(Process process) => OperatingSystem.IsWindows() ? new WindowsJob(process) : new UnixGroup(process);

    public abstract void Stop();
    public virtual void Dispose() => Stop();

    private sealed partial class UnixGroup(Process process) : ProcessFamily
    {
        private const int Kill = 9;
        private readonly int group = process.Id;
        private bool stopped;

        public override void Stop()
        {
            if (stopped) return;
            stopped = true;
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            _ = Signal(-group, Kill); // Also reaches children whose parent has already ended.
        }

        [LibraryImport("libc", EntryPoint = "kill")]
        private static partial int Signal(int process, int signal);
    }

    private sealed partial class WindowsJob : ProcessFamily
    {
        private const int ExtendedLimits = 9;
        private const uint KillOnClose = 0x2000;
        private readonly nint job;
        private bool closed;

        public WindowsJob(Process process)
        {
            job = CreateJobObjectW(0, null);
            if (job == 0) throw new Win32Exception();
            var limits = new Limits { Flags = KillOnClose };
            if (!SetInformationJobObject(job, ExtendedLimits, ref limits, Marshal.SizeOf<Limits>()) || !AssignProcessToJobObject(job, process.Handle))
            {
                var error = new Win32Exception();
                process.Kill();
                throw error;
            }
        }

        public override void Stop()
        {
            if (!closed) TerminateJobObject(job, 1);
        }

        public override void Dispose()
        {
            if (closed) return;
            Stop();
            closed = true;
            CloseHandle(job);
        }

        // JOBOBJECT_EXTENDED_LIMIT_INFORMATION. Only the flags are used.
        [StructLayout(LayoutKind.Sequential)]
        private struct Limits
        {
            public long ProcessTime, JobTime;
            public uint Flags;
            public nuint SmallestSet, LargestSet;
            public uint ProcessCount;
            public nuint Affinity;
            public uint Priority, Scheduling;
            public ulong Reads, Writes, Others, ReadBytes, WriteBytes, OtherBytes;
            public nuint ProcessMemory, JobMemory, PeakProcessMemory, PeakJobMemory;
        }

        [LibraryImport("kernel32", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
        private static partial nint CreateJobObjectW(nint security, string? name);
        [LibraryImport("kernel32", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool SetInformationJobObject(nint job, int kind, ref Limits limits, int size);
        [LibraryImport("kernel32", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool AssignProcessToJobObject(nint job, nint process);
        [LibraryImport("kernel32", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool TerminateJobObject(nint job, uint code);
        [LibraryImport("kernel32")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool CloseHandle(nint handle);
    }
}
