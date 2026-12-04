using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Controlify.Modules.System;

/// <summary>Linux probe used by the development agent (/proc/stat, /proc/meminfo).</summary>
[SupportedOSPlatform("linux")]
public sealed class LinuxSystemMetricsProvider : ISystemMetricsProvider
{
    private readonly CpuDelta _cpu = new();
    private readonly Lock _gate = new();

    public LinuxSystemMetricsProvider()
    {
        CpuName = ReadCpuName();
        SampleCpuPercent();
    }

    public string OsName => RuntimeInformation.OSDescription;

    public string? CpuName { get; }

    public double? SampleCpuPercent()
    {
        try
        {
            var line = File.ReadLines("/proc/stat").First();
            var values = line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(v => ulong.Parse(v, CultureInfo.InvariantCulture)).ToArray();
            var idle = values[3] + (values.Length > 4 ? values[4] : 0);
            var total = values.Take(8).Aggregate(0UL, (a, b) => a + b);
            lock (_gate)
            {
                return _cpu.Next(idle, total);
            }
        }
        catch (Exception ex) when (ex is IOException or FormatException or UnauthorizedAccessException or IndexOutOfRangeException)
        {
            return null;
        }
    }

    public MemorySample? SampleMemory()
    {
        try
        {
            long? total = null, available = null;
            foreach (var line in File.ReadLines("/proc/meminfo"))
            {
                if (line.StartsWith("MemTotal:", StringComparison.Ordinal))
                {
                    total = ParseKb(line);
                }
                else if (line.StartsWith("MemAvailable:", StringComparison.Ordinal))
                {
                    available = ParseKb(line);
                }
            }

            return total is { } t && available is { } a ? new MemorySample(t - a, t) : null;
        }
        catch (Exception ex) when (ex is IOException or FormatException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static long ParseKb(string line) =>
        long.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1], CultureInfo.InvariantCulture) * 1024;

    private static string? ReadCpuName()
    {
        try
        {
            return File.ReadLines("/proc/cpuinfo")
                .FirstOrDefault(l => l.StartsWith("model name", StringComparison.Ordinal))?
                .Split(':', 2)[1].Trim();
        }
        catch (IOException)
        {
            return null;
        }
    }
}
