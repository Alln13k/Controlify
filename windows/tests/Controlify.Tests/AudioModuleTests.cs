using System.Text.Json.Nodes;
using Controlify.Core.Modules;
using Controlify.Modules.Audio;
using Controlify.Protocol;

namespace Controlify.Tests;

public sealed class AudioModuleTests
{
    [Theory]
    [InlineData("{\"target\":\"master\",\"volume\":-1}")]
    [InlineData("{\"target\":\"master\",\"volume\":1.1}")]
    [InlineData("{\"target\":\"master\",\"mute\":\"true\"}")]
    [InlineData("{\"target\":\"session\",\"volume\":0.5}")]
    [InlineData("{\"target\":\"unknown\",\"mute\":true}")]
    [InlineData("{\"target\":\"master\"}")]
    public async Task Invalid_commands_never_reach_audio_controller(string json)
    {
        var controller = new RecordingController();
        var registry = new ModuleRegistry([new AudioModule(controller)]);
        var handler = registry.FindMethod("audio.set")!;
        var exception = await Assert.ThrowsAsync<ProtocolException>(async () => await handler(new MethodContext(null!, JsonNode.Parse(json)!.AsObject()), CancellationToken.None));
        Assert.Equal(ErrorCodes.BadRequest, exception.Code);
        Assert.Equal(0, controller.Calls);
    }

    [Fact]
    public async Task Session_command_preserves_identifier_and_returns_current_state()
    {
        var controller = new RecordingController();
        var registry = new ModuleRegistry([new AudioModule(controller)]);
        var result = await registry.FindMethod("audio.set")!(new MethodContext(null!, new JsonObject { ["target"] = "session", ["sessionId"] = "session-one", ["volume"] = 0.4, ["mute"] = true }), CancellationToken.None);
        Assert.Equal("session-one", controller.SessionId);
        Assert.Equal(1, controller.Calls);
        Assert.Equal(0.4, controller.Volume);
        Assert.Equal(true, controller.Mute);
        Assert.NotNull(result);
        Assert.NotNull(registry.FindTopic("audio.state"));
    }

    [Fact]
    public void Windows_snapshot_uses_real_devices_or_reports_unavailable()
    {
        if (!OperatingSystem.IsWindows()) return;
        var state = new WindowsAudioController().Snapshot();
        Assert.NotNull(state["sessions"]);
        foreach (var target in new[] { "master", "microphone" })
        {
            if (state[target] is not JsonObject endpoint) continue;
            Assert.InRange((double)endpoint["volume"]!, 0, 1);
            Assert.NotEmpty((string)endpoint["name"]!);
        }
    }

    private sealed class RecordingController : IAudioController
    {
        public int Calls { get; private set; }
        public string? SessionId { get; private set; }
        public double? Volume { get; private set; }
        public bool? Mute { get; private set; }
        public JsonObject Snapshot() => new() { ["master"] = null };
        public void Apply(string target, string? sessionId, double? volume, bool? mute)
        { Calls++; SessionId = sessionId; Volume = volume; Mute = mute; }
    }
}
