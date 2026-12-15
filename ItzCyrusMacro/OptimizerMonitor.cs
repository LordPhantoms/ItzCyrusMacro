using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace ItzCyrusMacro;

public readonly record struct SystemSnapshot(double CpuPercent, ulong UsedMemory, ulong TotalMemory);

/// <summary>Read-only system monitor; does not modify services, registry, security, or running processes.</summary>
public sealed class OptimizerMonitor : IDisposable
{
    private readonly DispatcherTimer _timer;
    private ulong _previousIdle;
    private ulong _previousKernel;
    private ulong _previousUser;
    private bool _hasBaseline;

    public event Action<SystemSnapshot>? Updated;

    public OptimizerMonitor()
    {
        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += (_, _) => Sample();
    }

    public void Start()
    {
        Sample();
        _timer.Start();
    }

    private void Sample()
    {
        double cpu = 0;
        if (GetSystemTimes(out FileTime idle, out FileTime kernel, out FileTime user))
        {
            ulong idleNow = idle.ToUInt64();
            ulong kernelNow = kernel.ToUInt64();
            ulong userNow = user.ToUInt64();
            if (_hasBaseline)
            {
                ulong idleDelta = idleNow - _previousIdle;
                ulong totalDelta = (kernelNow - _previousKernel) + (userNow - _previousUser);
                if (totalDelta > 0)
                    cpu = Math.Clamp(100d * (totalDelta - idleDelta) / totalDelta, 0, 100);
            }
            _previousIdle = idleNow;
            _previousKernel = kernelNow;
            _previousUser = userNow;
            _hasBaseline = true;
        }

        var memory = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        ulong totalMemory = 0;
        ulong usedMemory = 0;
        if (GlobalMemoryStatusEx(ref memory))
        {
            totalMemory = memory.TotalPhysical;
            usedMemory = totalMemory - Math.Min(totalMemory, memory.AvailablePhysical);
        }
        Updated?.Invoke(new SystemSnapshot(cpu, usedMemory, totalMemory));
    }

    public void Dispose()
    {
        _timer.Stop();
    }

    private static ulong ToBytes(FileTime value) => value.ToUInt64();

    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        public uint Low;
        public uint High;
        public readonly ulong ToUInt64() => ((ulong)High << 32) | Low;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out FileTime idleTime, out FileTime kernelTime, out FileTime userTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
}

public readonly record struct TempCleanupResult(int DeletedFiles, long ReclaimedBytes, int SkippedItems);

/// <summary>
/// Clears only files inside the current user's TEMP folder. Reparse points and locked files are skipped.
/// </summary>
public static class SafeTempCleaner
{
    public static TempCleanupResult CleanCurrentUserTemp(CancellationToken cancellationToken = default)
    {
        string root = Path.GetFullPath(Path.GetTempPath());
        int deleted = 0;
        int skipped = 0;
        long bytes = 0;

        if (!Directory.Exists(root))
            return new TempCleanupResult(0, 0, 0);

        CleanDirectoryContents(root, root, cancellationToken, ref deleted, ref bytes, ref skipped);
        return new TempCleanupResult(deleted, bytes, skipped);
    }

    private static void CleanDirectoryContents(string current, string root, CancellationToken token,
        ref int deleted, ref long bytes, ref int skipped)
    {
        token.ThrowIfCancellationRequested();

        IEnumerable<string> entries;
        try
        {
            entries = Directory.EnumerateFileSystemEntries(current).ToArray();
        }
        catch
        {
            skipped++;
            return;
        }

        foreach (string entry in entries)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                string full = Path.GetFullPath(entry);
                if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                {
                    skipped++;
                    continue;
                }

                FileAttributes attributes = File.GetAttributes(full);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    skipped++;
                    continue;
                }

                if ((attributes & FileAttributes.Directory) != 0)
                {
                    CleanDirectoryContents(full, root, token, ref deleted, ref bytes, ref skipped);
                    try { Directory.Delete(full, false); } catch { }
                }
                else
                {
                    long length = 0;
                    try { length = new FileInfo(full).Length; } catch { }
                    File.Delete(full);
                    deleted++;
                    bytes += length;
                }
            }
            catch
            {
                skipped++;
            }
        }
    }
}
