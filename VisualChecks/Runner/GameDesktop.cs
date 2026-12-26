using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace FrostBound.VisualChecks;

// Background games always use the private desktop. Only the interactive
// viewer requested with -Live uses the caller's desktop.
internal sealed class GameDesktop : IDisposable
{
    const uint CreateNoWindow = 0x08000000, Suspended = 4, BelowNormal = 0x4000;
    const uint KillOnJobClose = 0x2000;
    const int ExtendedLimits = 9;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct StartupInfo
    {
        public int size;
        public string? reserved, desktop, title;
        public int x, y, width, height, xCount, yCount, fill, flags;
        public short show, reservedSize;
        public IntPtr reserved2, input, output, error;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct ProcessInfo
    {
        public IntPtr process, thread;
        public int pid, tid;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct JobLimits
    {
        public long processTime, jobTime;
        public uint flags;
        public nuint minWorkingSet, maxWorkingSet;
        public uint activeProcesses;
        public nuint affinity;
        public uint priority, scheduling;
        public ulong readOps, writeOps, otherOps, readBytes, writeBytes, otherBytes;
        public nuint processMemory, jobMemory, peakProcess, peakJob;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr mode, int flags, int access, IntPtr attributes);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr handle);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr CreateJobObjectW(IntPtr attributes, IntPtr name);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetInformationJobObject(IntPtr job, int type, ref JobLimits limits, int size);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
    [DllImport("kernel32.dll", SetLastError = true)] static extern uint ResumeThread(IntPtr thread);
    [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr process, uint exitCode);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CreateProcess(string path, StringBuilder command, IntPtr processAttributes,
        IntPtr threadAttributes, bool inherit, uint flags, IntPtr env, string cwd,
        ref StartupInfo start, out ProcessInfo info);

    readonly string name;
    IntPtr desktop, job;

    public GameDesktop(string id)
    {
        name = "FrostBound-" + id;
        // A job limits cleanup on cancellation to processes started by this run.
        job = CreateJobObjectW(IntPtr.Zero, IntPtr.Zero);
        var limits = new JobLimits { flags = KillOnJobClose };
        if (job != IntPtr.Zero && SetInformationJobObject(job, ExtendedLimits, ref limits, Marshal.SizeOf<JobLimits>()))
            desktop = CreateDesktop(name, IntPtr.Zero, IntPtr.Zero, 0, 0x00c7, IntPtr.Zero);
        if (desktop == IntPtr.Zero)
        {
            var error = new Win32Exception();
            Dispose();
            throw error;
        }
    }

    public Process Start(string directory, bool viewer = false)
    {
        var exe = Path.Combine(directory, "tld.exe");
        var log = Path.Combine(directory, "QA", "player.log");
        var display = viewer ? "-screen-width 1440 -screen-height 810" : "-batchmode -screen-width 960 -screen-height 540";
        var command = new StringBuilder($"\"{exe}\" {display} -skipintro -force-d3d11 -screen-fullscreen 0 " +
            $"-logFile \"{log}\" " +
            "--melonloader.hideconsole --melonloader.disablestartscreen --melonloader.agfoffline");
        var si = new StartupInfo { size = Marshal.SizeOf<StartupInfo>(), desktop = viewer ? null : @"WinSta0\" + name, flags = viewer ? 0 : 0x81 };
        if (!CreateProcess(exe, command, IntPtr.Zero, IntPtr.Zero, false, CreateNoWindow | Suspended | BelowNormal,
            IntPtr.Zero, directory, ref si, out var pi))
            throw new Win32Exception();
        try
        {
            if (!AssignProcessToJobObject(job, pi.process)) throw new Win32Exception();
            var child = Process.GetProcessById(pi.pid);
            _ = child.Handle;
            if (ResumeThread(pi.thread) == uint.MaxValue) throw new Win32Exception();
            return child;
        }
        catch
        {
            // Only this still-suspended process, which could not start safely.
            TerminateProcess(pi.process, 1);
            throw;
        }
        finally
        {
            CloseHandle(pi.thread);
            CloseHandle(pi.process);
        }
    }

    public static int ForegroundPid()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out int pid);
        return pid;
    }

    public void Dispose()
    {
        if (job != IntPtr.Zero) CloseHandle(job);
        if (desktop != IntPtr.Zero) CloseDesktop(desktop);
        job = desktop = IntPtr.Zero;
    }
}
