using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace Controlify.Modules.System;

/// <summary>Windows probe: GetSystemTimes for CPU, GlobalMemoryStatusEx for RAM. No admin rights needed.</summary>
[SupportedOSPlatform("windows")]
public sealed partial class WindowsSystemMetricsProvider : ISystemMetricsProvider
{
    private readonly CpuDelta _cpu = new();
    private readonly Lock _gate = new();

    public WindowsSystemMetricsProvider()
    {
        OsName = ReadOsName();
        CpuName = ReadCpuName();
        SampleCpuPercent(); // prime the delta
    }

    public string OsName { get; }

    public string? CpuName { get; }

    public double? SampleCpuPercent()
    {
        if (!GetSystemTimes(out var idle, out var kernel, out var user))
        {
            return null;
        }

        // Kernel time includes idle time.
        lock (_gate)
        {
            return _cpu.Next(idle, kernel + user);
        }
    }

    public MemorySample? SampleMemory()
    {
        var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        if (!GlobalMemoryStatusEx(ref status))
        {
            return null;
        }

        return new MemorySample((long)(status.TotalPhys - status.AvailPhys), (long)status.TotalPhys);
    }

    private static string ReadOsName()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        var product = key?.GetValue("ProductName") as string;
        var display = key?.GetValue("DisplayVersion") as string;
        if (product is null)
        {
            return RuntimeInformation.OSDescription;
        }

        // ProductName still says "Windows 10" on Windows 11 (build 22000+).
        if (Environment.OSVersion.Version.Build >= 22000)
        {
            product = product.Replace("Windows 10", "Windows 11", StringComparison.Ordinal);
        }

        return display is null ? product : $"{product} {display}";
    }

    private static string? ReadCpuName()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
        return (key?.GetValue("ProcessorNameString") as string)?.Trim();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetSystemTimes(out ulong idleTime, out ulong kernelTime, out ulong userTime);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
}
