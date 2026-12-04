using System.Text.Json.Nodes;
using Controlify.Core.Modules;

namespace Controlify.Modules.System;

/// <summary>Basic machine information and live CPU / memory usage.</summary>
public sealed class SystemModule(ISystemMetricsProvider provider) : IAgentModule
{
    public const string InfoMethod = "system.info";
    public const string MetricsTopic = "system.metrics";

    public string Id => "system";

    public int Version => 1;

    public void Configure(IModuleBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Method(InfoMethod, (_, _) => ValueTask.FromResult<JsonNode?>(DescribeInfo()));
        builder.Method("system.resources", (_, _) => ValueTask.FromResult<JsonNode?>(ResourceSnapshot.Read()));
        builder.Topic("system.resources", TopicOptions.Every(TimeSpan.FromSeconds(5)), _ => ValueTask.FromResult<JsonNode?>(ResourceSnapshot.Read()));
        builder.Topic(MetricsTopic, TopicOptions.Every(TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(500)), _ =>
        {
            var cpu = provider.SampleCpuPercent();
            var memory = provider.SampleMemory();
            return ValueTask.FromResult<JsonNode?>(new JsonObject
            {
                ["cpuPercent"] = cpu is { } c ? Math.Round(c, 1) : null,
                ["memory"] = memory is { } m ? new JsonObject { ["usedBytes"] = m.UsedBytes, ["totalBytes"] = m.TotalBytes } : null,
            });
        });
    }

    private JsonObject DescribeInfo() => new()
    {
        ["machineName"] = Environment.MachineName,
        ["os"] = provider.OsName,
        ["cpuName"] = provider.CpuName,
        ["logicalCores"] = Environment.ProcessorCount,
        ["totalMemoryBytes"] = provider.SampleMemory()?.TotalBytes,
        ["uptimeSeconds"] = Environment.TickCount64 / 1000,
    };
}

public readonly record struct MemorySample(long UsedBytes, long TotalBytes);

/// <summary>Platform probe. Every member may return <c>null</c> when the value cannot be measured.</summary>
public interface ISystemMetricsProvider
{
    string OsName { get; }

    string? CpuName { get; }

    /// <summary>System-wide CPU usage since the previous call, 0–100.</summary>
    double? SampleCpuPercent();

    MemorySample? SampleMemory();
}

public static class SystemMetricsProviders
{
    public static ISystemMetricsProvider ForCurrentPlatform() =>
        OperatingSystem.IsWindows() ? new WindowsSystemMetricsProvider()
        : OperatingSystem.IsLinux() ? new LinuxSystemMetricsProvider()
        : new UnavailableSystemMetricsProvider();
}

public sealed class UnavailableSystemMetricsProvider : ISystemMetricsProvider
{
    public string OsName => global::System.Runtime.InteropServices.RuntimeInformation.OSDescription;

    public string? CpuName => null;

    public double? SampleCpuPercent() => null;

    public MemorySample? SampleMemory() => null;
}

/// <summary>Turns two cumulative (idle, total) counters into a usage percentage.</summary>
internal sealed class CpuDelta
{
    private ulong _idle;
    private ulong _total;
    private bool _primed;

    public double? Next(ulong idle, ulong total)
    {
        var valid = _primed && total > _total && idle >= _idle;
        var dIdle = idle - _idle;
        var dTotal = total - _total;
        (_idle, _total, _primed) = (idle, total, true);
        return valid ? Math.Clamp(100.0 * (dTotal - Math.Min(dIdle, dTotal)) / dTotal, 0, 100) : null;
    }
}
