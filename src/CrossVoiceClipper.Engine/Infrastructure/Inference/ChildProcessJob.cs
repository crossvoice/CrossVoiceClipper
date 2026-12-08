using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace CrossVoiceClipper.Engine.Infrastructure.Inference;

/// <summary>Starts the Host's child processes so that they die when the Host exits for any reason, including a crash.
/// Without it, an orphaned llama-server or inference process would keep several GB of GPU memory after the Host is gone.
/// On Windows they belong to a job object that kills them when it closes. On Linux (L1), which has no job object, each one
/// starts through <c>setpriv --pdeathsig KILL</c>, so the kernel kills it when the thread that started it ends; every child
/// is started from one thread that lives as long as the Host, since a pool thread could end earlier and take its children
/// with it. The inference process also ends by itself when its standard input closes. Unlike the job object, the signal
/// reaches only the Host's own children, not theirs (the FFmpeg yt-dlp starts, pip's helpers): those end when their work
/// does or when the output they write has no reader.</summary>
internal static class ChildProcessJob
{
    static readonly Lazy<IntPtr> Job = new(Create);
    static readonly Lazy<BlockingCollection<(ProcessStartInfo Start, TaskCompletionSource<Process?> Started)>> Starter = new(CreateStarter);

    /// <summary>util-linux's setpriv (part of every Ubuntu); without it a child starts directly, as an orphan risk.</summary>
    internal const string SetPriv = "/usr/bin/setpriv";

    /// <summary>Starts <paramref name="start"/> as a child that dies with the Host; null when the system started nothing.
    /// A program that cannot start throws as <see cref="Process.Start(ProcessStartInfo)"/> does.</summary>
    public static Process? Start(ProcessStartInfo start)
    {
        if (OperatingSystem.IsWindows())
        {
            var process = Process.Start(start);
            if (process is not null) Assign(process);
            return process;
        }
        // Review of L1: through setpriv a missing program, or one without its execute bit, would start setpriv and end with 127
        // or 126; it fails here instead, as Process.Start fails on Windows, so the callers keep their «did not start» reasons.
        if (Path.IsPathRooted(start.FileName))
        {
            if (!File.Exists(start.FileName))
                throw new System.ComponentModel.Win32Exception(2, $"{start.FileName} does not exist");
            if ((File.GetUnixFileMode(start.FileName) & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) == 0)
                throw new System.ComponentModel.Win32Exception(13, $"{start.FileName} is not executable");
        }
        var started = new TaskCompletionSource<Process?>(TaskCreationOptions.RunContinuationsAsynchronously);
        Starter.Value.Add((File.Exists(SetPriv) ? WithParentDeathSignal(start) : start, started));
        return started.Task.GetAwaiter().GetResult();
    }

    /// <summary>The same start through setpriv, which sets the parent-death signal and then runs the program in its own
    /// process (same process id), so killing it, its output and its GPU memory are the program's.</summary>
    internal static ProcessStartInfo WithParentDeathSignal(ProcessStartInfo start)
    {
        var wrapped = new ProcessStartInfo(SetPriv)
        {
            UseShellExecute = false,
            CreateNoWindow = start.CreateNoWindow,
            WorkingDirectory = start.WorkingDirectory,
            RedirectStandardInput = start.RedirectStandardInput,
            RedirectStandardOutput = start.RedirectStandardOutput,
            RedirectStandardError = start.RedirectStandardError,
            StandardInputEncoding = start.StandardInputEncoding,
            StandardOutputEncoding = start.StandardOutputEncoding,
            StandardErrorEncoding = start.StandardErrorEncoding,
        };
        foreach (var a in new[] { "--pdeathsig", "KILL", "--", start.FileName }) wrapped.ArgumentList.Add(a);
        foreach (var a in start.ArgumentList) wrapped.ArgumentList.Add(a);
        wrapped.Environment.Clear();
        foreach (var (key, value) in start.Environment) wrapped.Environment[key] = value;
        return wrapped;
    }

    static BlockingCollection<(ProcessStartInfo, TaskCompletionSource<Process?>)> CreateStarter()
    {
        var queue = new BlockingCollection<(ProcessStartInfo, TaskCompletionSource<Process?>)>();
        var thread = new Thread(() =>
        {
            foreach (var (start, started) in queue.GetConsumingEnumerable())
            {
                try { started.SetResult(Process.Start(start)); }
                catch (Exception ex) { started.SetException(ex); }
            }
        })
        { IsBackground = true, Name = "Clipper child processes" };
        thread.Start();
        return queue;
    }

    static void Assign(Process process)
    {
        var job = Job.Value;
        if (job != IntPtr.Zero) AssignProcessToJobObject(job, process.Handle);
    }

    static IntPtr Create()
    {
        var job = CreateJobObject(IntPtr.Zero, null);
        if (job == IntPtr.Zero) return IntPtr.Zero;
        var info = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            BasicLimitInformation = new JOBOBJECT_BASIC_LIMIT_INFORMATION { LimitFlags = JobObjectLimitKillOnJobClose },
        };
        var length = Marshal.SizeOf<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>();
        var pointer = Marshal.AllocHGlobal(length);
        try
        {
            Marshal.StructureToPtr(info, pointer, false);
            SetInformationJobObject(job, JobObjectExtendedLimitInformation, pointer, (uint)length);
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
        return job;
    }

    const uint JobObjectLimitKillOnJobClose = 0x2000;
    const int JobObjectExtendedLimitInformation = 9;

    [StructLayout(LayoutKind.Sequential)]
    struct JOBOBJECT_BASIC_LIMIT_INFORMATION
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize;
        public UIntPtr MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public UIntPtr Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct IO_COUNTERS
    {
        public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount, ReadTransferCount, WriteTransferCount, OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
    {
        public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
        public IO_COUNTERS IoInfo;
        public UIntPtr ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr CreateJobObject(IntPtr attributes, string? name);

    [DllImport("kernel32.dll")]
    static extern bool SetInformationJobObject(IntPtr job, int infoClass, IntPtr info, uint length);

    [DllImport("kernel32.dll")]
    static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
}
