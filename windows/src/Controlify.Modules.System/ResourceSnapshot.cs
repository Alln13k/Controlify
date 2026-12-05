using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace Controlify.Modules.System;

/// <summary>Read-only storage and resident memory. Inaccessible entries are omitted.</summary>
public static class ResourceSnapshot
{
    public static JsonObject Read()
    {
        var drives = new JsonArray();
        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (!drive.IsReady || drive.DriveType != DriveType.Fixed) continue;
                drives.Add(new JsonObject { ["name"] = drive.Name, ["totalBytes"] = drive.TotalSize, ["availableBytes"] = drive.AvailableFreeSpace });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        var processes = new List<(int Id, string Name, long Memory)>();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try { processes.Add((process.Id, process.ProcessName, process.WorkingSet64)); }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException) { }
            }
        }
        return new JsonObject
        {
            ["drives"] = drives,
            ["codex"] = CodexUsageSnapshot.Read(),
            ["processes"] = new JsonArray(processes.OrderByDescending(p => p.Memory).Take(12).Select(p => (JsonNode)new JsonObject { ["id"] = p.Id, ["name"] = p.Name, ["workingSetBytes"] = p.Memory }).ToArray()),
        };
    }
}
