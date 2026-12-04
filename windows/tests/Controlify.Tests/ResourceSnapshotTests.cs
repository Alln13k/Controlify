using Controlify.Modules.System;

namespace Controlify.Tests;

public sealed class ResourceSnapshotTests
{
    [Fact]
    public void Live_snapshot_bounds_process_count_and_reports_valid_storage()
    {
        var snapshot = ResourceSnapshot.Read();
        var processes = snapshot["processes"]!.AsArray();
        Assert.InRange(processes.Count, 0, 12);
        var memory = processes.Select(p => (long)p!["workingSetBytes"]!).ToList();
        Assert.Equal(memory.OrderDescending(), memory);
        foreach (var drive in snapshot["drives"]!.AsArray())
        {
            var total = (long)drive!["totalBytes"]!;
            Assert.True(total > 0);
            Assert.InRange((long)drive["availableBytes"]!, 0, total);
        }
    }
}
