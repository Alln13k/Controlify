using System.Net;
using System.Net.WebSockets;
using System.Text.Json.Nodes;
using Controlify.Core.Hosting;
using Controlify.Modules.System;
using Controlify.Modules.Audio;
using Controlify.Protocol;
using Controlify.Server;

namespace Controlify.Tests;

/// <summary>Real TLS WebSocket server on loopback, driven by a client that behaves like the tablet.</summary>
public sealed class EndToEndTests : IAsyncLifetime
{
    private readonly string _dataDir = Path.Combine(Path.GetTempPath(), "controlify-tests-" + Guid.NewGuid().ToString("N"));
    private AgentRuntime _runtime = null!;
    private AgentServer _server = null!;

    public async Task InitializeAsync()
    {
        _runtime = AgentRuntime.Create(new AgentRuntimeOptions
        {
            Paths = new AgentPaths(_dataDir),
            Modules = OperatingSystem.IsWindows()
                ? [new SystemModule(SystemMetricsProviders.ForCurrentPlatform()), new AudioModule(new WindowsAudioController())]
                : [new SystemModule(SystemMetricsProviders.ForCurrentPlatform())],
            Settings = new AgentSettings { DisplayName = "TEST-PC" },
            Version = "test",
        });
        _server = await AgentServer.StartAsync(_runtime, 0, IPAddress.Loopback);
    }

    public async Task DisposeAsync()
    {
        await _runtime.DisposeAsync();
        await _server.DisposeAsync();
        Directory.Delete(_dataDir, recursive: true);
    }

    private string Fingerprint => _runtime.Certificate.Fingerprint;

    private string AgentId => _runtime.Info.Id;

    private async Task<TestClient> ConnectAsync(string? fingerprint = null)
    {
        var client = new TestClient(fingerprint ?? Fingerprint);
        await client.ConnectAsync(_server.Port);
        return client;
    }

    private async Task<JsonObject> PairAsync(TestClient client, TestDevice device, string secret)
    {
        var nonce = (string)client.Hello["nonce"]!;
        return await client.CallAsync(Methods.PairComplete, new JsonObject
        {
            ["secret"] = secret,
            ["deviceId"] = device.Id,
            ["deviceName"] = "Test Tablet",
            ["platform"] = "android",
            ["publicKey"] = device.PublicKey,
            ["sig"] = device.Sign(SignedPayloads.Pair(nonce, AgentId, device.Id, Fingerprint, secret)),
        });
    }

    private static Task<JsonObject> AuthAsync(TestClient client, TestDevice device, string agentId, string fingerprint)
    {
        var nonce = (string)client.Hello["nonce"]!;
        return client.CallAsync(Methods.AuthDevice, new JsonObject
        {
            ["deviceId"] = device.Id,
            ["sig"] = device.Sign(SignedPayloads.Auth(nonce, agentId, device.Id, fingerprint)),
        });
    }

    [Fact]
    public async Task Audio_state_requires_auth_and_is_available_over_tls()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var client = await ConnectAsync();
        Assert.Equal(ErrorCodes.Unauthorized, (string?)(await client.CallAsync("audio.state"))["e"]!["code"]);
        using var device = new TestDevice();
        var window = _runtime.Pairing.Open();
        Assert.True((bool)(await PairAsync(client, device, window.Token))["ok"]!);
        var state = await client.CallAsync("audio.state");
        Assert.True((bool)state["ok"]!, state.ToJsonString());
        Assert.NotNull(state["r"]!["sessions"]);
        var rejected = await client.CallAsync("audio.set", new JsonObject { ["target"] = "master", ["volume"] = 2.0 });
        Assert.Equal(ErrorCodes.BadRequest, (string?)rejected["e"]!["code"]);
        Assert.True((bool)(await client.CallAsync(Methods.Subscribe, new JsonObject { ["topic"] = "audio.state" }))["ok"]!);
        var update = await client.NextEventAsync("audio.state");
        Assert.NotNull(update["d"]!["sessions"]);
    }

    [Fact]
    public async Task Hello_announces_agent()
    {
        await using var client = await ConnectAsync();
        Assert.Equal(1, (int)client.Hello["v"]!);
        Assert.Equal("TEST-PC", (string?)client.Hello["agent"]!["name"]);
        Assert.Equal(AgentId, (string?)client.Hello["agent"]!["id"]);
    }

    [Fact]
    public async Task Wrong_pin_is_refused_by_the_client()
    {
        var client = new TestClient(new string('0', 64));
        await Assert.ThrowsAnyAsync<WebSocketException>(() => client.ConnectAsync(_server.Port));
        await client.DisposeAsync();
    }

    [Fact]
    public async Task Methods_require_authentication()
    {
        await using var client = await ConnectAsync();
        var res = await client.CallAsync(SystemModule.InfoMethod);
        Assert.False((bool)res["ok"]!);
        Assert.Equal(ErrorCodes.Unauthorized, (string?)res["e"]!["code"]);
        Assert.True((bool)(await client.CallAsync(Methods.Ping))["ok"]!);
    }

    [Fact]
    public async Task Pairing_requires_an_open_window()
    {
        using var device = new TestDevice();
        await using var client = await ConnectAsync();
        var res = await PairAsync(client, device, "123456");
        Assert.Equal(ErrorCodes.PairingClosed, (string?)res["e"]!["code"]);
    }

    [Fact]
    public async Task Full_flow_pair_call_subscribe_reconnect_revoke()
    {
        using var device = new TestDevice();
        var window = _runtime.Pairing.Open();
        string? pairedName = null;
        _runtime.Pairing.DevicePaired += (_, name) => pairedName = name;

        // 1. Pair with the QR token.
        await using (var client = await ConnectAsync())
        {
            var res = await PairAsync(client, device, window.Token);
            Assert.True((bool)res["ok"]!, res.ToJsonString());
            Assert.Equal(device.Id, (string?)res["r"]!["deviceId"]);
            var modules = res["r"]!["capabilities"]!["modules"]!.AsArray().Select(m => (string?)m!["id"]).ToList();
            Assert.Contains("system", modules);
            Assert.Equal("Test Tablet", pairedName);
            Assert.Null(_runtime.Pairing.Current);

            // 2. Module method.
            var info = await client.CallAsync(SystemModule.InfoMethod);
            Assert.True((bool)info["ok"]!);
            Assert.True((int)info["r"]!["logicalCores"]! > 0);

            // 3. Real-time topic.
            var sub = await client.CallAsync(Methods.Subscribe, new JsonObject { ["topic"] = SystemModule.MetricsTopic, ["intervalMs"] = 100 });
            Assert.Equal(500, (int)sub["r"]!["intervalMs"]!); // clamped to the topic minimum
            var first = await client.NextEventAsync(SystemModule.MetricsTopic);
            var second = await client.NextEventAsync(SystemModule.MetricsTopic);
            Assert.True((long)second["seq"]! > (long)first["seq"]!);
            Assert.True(first["d"]!.AsObject().ContainsKey("cpuPercent"));

            var unknown = await client.CallAsync(Methods.Subscribe, new JsonObject { ["topic"] = "nope.topic" });
            Assert.Equal(ErrorCodes.UnknownTopic, (string?)unknown["e"]!["code"]);
        }

        // 4. Reconnect with the device key only.
        await using (var client = await ConnectAsync())
        {
            var res = await AuthAsync(client, device, AgentId, Fingerprint);
            Assert.True((bool)res["ok"]!, res.ToJsonString());

            // A signature bound to another fingerprint (a relayed channel) is rejected.
            await using var other = await ConnectAsync();
            var bad = await AuthAsync(other, device, AgentId, new string('a', 64));
            Assert.Equal(ErrorCodes.InvalidSignature, (string?)bad["e"]!["code"]);

            // 5. Revoking closes the live session with 4403.
            Assert.True(_runtime.Devices.Revoke(device.Id));
            await client.WaitClosedAsync();
            Assert.Equal(CloseCodes.Revoked, (int?)client.CloseStatus);
        }

        await using (var client = await ConnectAsync())
        {
            var res = await AuthAsync(client, device, AgentId, Fingerprint);
            Assert.Equal(ErrorCodes.UnknownDevice, (string?)res["e"]!["code"]);
        }
    }

    [Fact]
    public async Task Authenticated_session_cannot_consume_a_new_pairing_window()
    {
        using var firstDevice = new TestDevice();
        using var secondDevice = new TestDevice();
        var firstWindow = _runtime.Pairing.Open();
        await using var first = await ConnectAsync();
        Assert.True((bool)(await PairAsync(first, firstDevice, firstWindow.Token))["ok"]!);

        var nextWindow = _runtime.Pairing.Open();
        var rejected = await PairAsync(first, secondDevice, nextWindow.Token);
        Assert.Equal(ErrorCodes.BadRequest, (string?)rejected["e"]!["code"]);
        Assert.Null(_runtime.Devices.Find(secondDevice.Id));
        Assert.NotNull(_runtime.Pairing.Current);

        await using var second = await ConnectAsync();
        Assert.True((bool)(await PairAsync(second, secondDevice, nextWindow.Token))["ok"]!);
    }

    [Fact]
    public async Task New_session_replaces_previous_one()
    {
        using var device = new TestDevice();
        var window = _runtime.Pairing.Open();
        await using var first = await ConnectAsync();
        Assert.True((bool)(await PairAsync(first, device, window.Code))["ok"]!);

        await using var second = await ConnectAsync();
        Assert.True((bool)(await AuthAsync(second, device, AgentId, Fingerprint))["ok"]!);
        await first.WaitClosedAsync();
        Assert.Equal(CloseCodes.Replaced, (int?)first.CloseStatus);
    }

    [Fact]
    public async Task Identity_and_certificate_survive_restart()
    {
        var id = _runtime.Info.Id;
        var fp = _runtime.Certificate.Fingerprint;
        await using var again = AgentRuntime.Create(new AgentRuntimeOptions
        {
            Paths = new AgentPaths(_dataDir),
            Modules = [],
            Settings = new AgentSettings(),
        });
        Assert.Equal(id, again.Info.Id);
        Assert.Equal(fp, again.Certificate.Fingerprint);
    }
}
