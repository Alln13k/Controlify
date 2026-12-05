using System.Text.Json.Nodes;

namespace Controlify.Modules.System;

/// <summary>Reads only quota events. Never returns prompts, paths or credentials.</summary>
public static class CodexUsageSnapshot
{
    private static readonly object Gate = new();
    private static DateTime _next;
    private static JsonObject? _cached;
    public static JsonObject Read()
    {
        lock (Gate)
        {
            if (DateTime.UtcNow < _next && _cached is not null) return (JsonObject)_cached.DeepClone();
            _next = DateTime.UtcNow.AddSeconds(30);
            var home = Environment.GetEnvironmentVariable("CODEX_HOME") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex");
            _cached = ReadDirectory(Path.Combine(home, "sessions"));
            return (JsonObject)_cached.DeepClone();
        }
    }
    public static JsonObject ReadDirectory(string directory)
    {
        JsonObject? latest = null;
        DateTimeOffset latestTime = DateTimeOffset.MinValue;
        try
        {
            if (!Directory.Exists(directory)) return Unavailable();
            foreach (var file in new DirectoryInfo(directory).EnumerateFiles("*.jsonl", SearchOption.AllDirectories).OrderByDescending(f => f.LastWriteTimeUtc).Take(12))
            {
                using var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                var offset = Math.Max(0, stream.Length - 2 * 1024 * 1024);
                stream.Position = offset;
                using var reader = new StreamReader(stream);
                if (offset > 0) reader.ReadLine();
                while (reader.ReadLine() is { } line)
                {
                    if (!line.Contains("\"token_count\"", StringComparison.Ordinal)) continue;
                    try
                    {
                        if (JsonNode.Parse(line) is not JsonObject record || (string?)record["type"] != "event_msg" || record["payload"] is not JsonObject p || (string?)p["type"] != "token_count" || p["rate_limits"] is not JsonObject limits) continue;
                        if (!DateTimeOffset.TryParse((string?)record["timestamp"], out var time) || time <= latestTime) continue;
                        var primary = Window(limits["primary"]); var secondary = Window(limits["secondary"]);
                        if (primary is null && secondary is null) continue;
                        latestTime = time;
                        latest = new JsonObject { ["available"] = true, ["observedAt"] = time.ToString("O"), ["primary"] = primary, ["secondary"] = secondary };
                    }
                    catch (Exception ex) when (ex is global::System.Text.Json.JsonException or InvalidOperationException or FormatException) { }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return latest ?? Unavailable();
    }
    private static JsonObject? Window(JsonNode? node)
    {
        if (node is not JsonObject w || w["used_percent"] is not JsonValue v || !v.TryGetValue<double>(out var used) || !double.IsFinite(used) || used < 0 || used > 100) return null;
        return new JsonObject { ["usedPercent"] = used, ["windowMinutes"] = w["window_minutes"]?.DeepClone(), ["resetsAt"] = w["resets_at"]?.DeepClone() };
    }
    private static JsonObject Unavailable() => new() { ["available"] = false };
}
