using Controlify.Modules.System;

namespace Controlify.Tests;
public sealed class CodexUsageTests
{
    [Fact]
    public void Reads_only_latest_quota_and_does_not_expose_session_content()
    {
        var path = Path.Combine(Path.GetTempPath(), "controlify-quota-" + Guid.NewGuid());
        Directory.CreateDirectory(path);
        try
        {
            File.WriteAllText(Path.Combine(path, "session.jsonl"), """
            {"type":"event_msg","timestamp":"2026-12-05T10:00:00Z","payload":{"type":"token_count","secret":"private prompt","rate_limits":{"primary":{"used_percent":22,"window_minutes":300,"resets_at":1796484310}}}}
            {"type":"event_msg","timestamp":"2026-12-04T10:00:00Z","payload":{"type":"token_count","rate_limits":{"primary":{"used_percent":50}}}}
            {invalid
            """);
            var result = CodexUsageSnapshot.ReadDirectory(path);
            Assert.True((bool)result["available"]!);
            Assert.Equal(22, (double)result["primary"]!["usedPercent"]!);
            Assert.DoesNotContain("private prompt", result.ToJsonString());
            Assert.DoesNotContain("secret", result.ToJsonString());
        }
        finally { File.Delete(Path.Combine(path, "session.jsonl")); Directory.Delete(path); }
    }
    [Fact]
    public void Missing_data_is_unavailable_not_zero() => Assert.False((bool)CodexUsageSnapshot.ReadDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()))["available"]!);
}
