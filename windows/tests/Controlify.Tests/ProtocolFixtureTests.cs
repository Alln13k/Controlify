using System.Text.Json;
using System.Text.Json.Nodes;
using Controlify.Protocol;

namespace Controlify.Tests;

/// <summary>The shared fixtures in protocol/fixtures are the contract with the Android client.</summary>
public class ProtocolFixtureTests
{
    internal static string Fixture(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", name));

    [Fact]
    public void Request_fixture_parses()
    {
        Assert.True(Request.TryParse(Fixture("req_sub.json"), out var request, out _));
        Assert.Equal("7", request!.Id);
        Assert.Equal(Methods.Subscribe, request.Method);
        Assert.Equal("system.metrics", request.Params.RequireString("topic"));
        Assert.Equal(1000, request.Params.OptionalInt("intervalMs"));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"t\":\"res\",\"id\":\"1\",\"m\":\"x\"}")]
    [InlineData("{\"t\":\"req\",\"m\":\"x\"}")]
    [InlineData("{\"t\":\"req\",\"id\":1,\"m\":\"x\"}")]
    public void Malformed_requests_are_rejected(string json) =>
        Assert.False(Request.TryParse(json, out _, out _));

    [Fact]
    public void Envelope_builders_match_fixture_shapes()
    {
        var expected = JsonNode.Parse(Fixture("res_error.json"))!;
        var actual = Envelope.Error("2", ErrorCodes.Unauthorized, "Authenticate first.");
        Assert.True(JsonNode.DeepEquals(expected, actual));

        var evt = JsonNode.Parse(Fixture("evt_system_metrics.json"))!;
        Assert.True(JsonNode.DeepEquals(evt, Envelope.Event("system.metrics", 42, evt["d"]!.DeepClone())));
    }

    [Fact]
    public void Pairing_uri_round_trips()
    {
        Assert.True(PairingUri.TryParse(Fixture("pairing_uri.txt").Trim(), out var uri));
        Assert.Equal("STUDIO PC", uri!.Name);
        Assert.Equal(["192.168.1.20", "10.0.0.4"], uri.Hosts);
        Assert.Equal(47821, uri.Port);
        Assert.True(PairingUri.TryParse(uri.ToString(), out var again));
        Assert.Equal(uri.Token, again!.Token);
        Assert.Equal(uri.Hosts, again.Hosts);
    }

    [Theory]
    [InlineData("controlify://pair?v=2&id=a&h=1.2.3.4&p=1&fp=9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08&t=x")]
    [InlineData("controlify://pair?v=1&id=a&h=1.2.3.4&p=99999&fp=9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08&t=x")]
    [InlineData("controlify://pair?v=1&id=a&h=1.2.3.4&p=1&fp=ABC&t=x")]
    [InlineData("https://pair?v=1")]
    public void Invalid_pairing_uris_are_rejected(string value) => Assert.False(PairingUri.TryParse(value, out _));

    [Fact]
    public void Crypto_vectors_from_reference_implementation_verify()
    {
        var v = JsonDocument.Parse(Fixture("crypto_vectors.json")).RootElement;
        string S(string n) => v.GetProperty(n).GetString()!;

        var auth = SignedPayloads.Auth(S("nonce"), S("agentId"), S("deviceId"), S("fingerprint"));
        var pair = SignedPayloads.Pair(S("nonce"), S("agentId"), S("deviceId"), S("fingerprint"), S("secret"));
        Assert.Equal(S("authPayload"), auth);
        Assert.Equal(S("pairPayload"), pair);
        Assert.True(Core.Security.DeviceSignatures.IsValidPublicKey(S("publicKey")));
        Assert.True(Core.Security.DeviceSignatures.Verify(S("publicKey"), auth, S("authSig")));
        Assert.True(Core.Security.DeviceSignatures.Verify(S("publicKey"), pair, S("pairSig")));
        Assert.False(Core.Security.DeviceSignatures.Verify(S("publicKey"), auth + "x", S("authSig")));
        Assert.False(Core.Security.DeviceSignatures.Verify(S("publicKey"), pair, S("authSig")));
        Assert.Equal(S("shortFingerprint"), Fingerprints.ShortForm(S("fingerprint")));
    }
}
