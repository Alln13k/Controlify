using System.Net.Security;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using Controlify.Core.Security;
using Controlify.Protocol;

namespace Controlify.Tests;

/// <summary>Minimal protocol client mirroring what the Android app does.</summary>
internal sealed class TestClient : IAsyncDisposable
{
    private readonly ClientWebSocket _socket = new();
    private readonly Channel<JsonObject> _frames = Channel.CreateUnbounded<JsonObject>();
    private readonly string _pinnedFingerprint;
    private int _nextId;
    private Task? _reader;

    public TestClient(string pinnedFingerprint)
    {
        _pinnedFingerprint = pinnedFingerprint;
        _socket.Options.RemoteCertificateValidationCallback = (_, cert, _, _) =>
            cert is not null && AgentCertificate.ComputeFingerprint(new X509Certificate2(cert)) == _pinnedFingerprint;
    }

    public JsonObject Hello { get; private set; } = null!;

    public WebSocketCloseStatus? CloseStatus => _socket.CloseStatus;

    public async Task ConnectAsync(int port)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await _socket.ConnectAsync(new Uri($"wss://127.0.0.1:{port}/ws"), timeout.Token);
        _reader = Task.Run(ReadLoopAsync);
        Hello = await NextFrameAsync();
        Assert.Equal("hello", (string?)Hello["t"]);
    }

    public async Task<JsonObject> CallAsync(string method, JsonObject? p = null)
    {
        var id = Interlocked.Increment(ref _nextId).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var req = new JsonObject { ["t"] = "req", ["id"] = id, ["m"] = method, ["p"] = p ?? new JsonObject() };
        await _socket.SendAsync(Encoding.UTF8.GetBytes(req.ToJsonString()), WebSocketMessageType.Text, true, CancellationToken.None);
        while (true)
        {
            var frame = await NextFrameAsync();
            if ((string?)frame["t"] == "res" && (string?)frame["id"] == id)
            {
                return frame;
            }
        }
    }

    public async Task<JsonObject> NextEventAsync(string topic)
    {
        while (true)
        {
            var frame = await NextFrameAsync();
            if ((string?)frame["t"] == "evt" && (string?)frame["topic"] == topic)
            {
                return frame;
            }
        }
    }

    public async Task<JsonObject> NextFrameAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        return await _frames.Reader.ReadAsync(timeout.Token);
    }

    public async Task WaitClosedAsync()
    {
        if (_reader is not null)
        {
            await _reader.WaitAsync(TimeSpan.FromSeconds(10));
        }
    }

    private async Task ReadLoopAsync()
    {
        var buffer = new byte[64 * 1024];
        try
        {
            while (true)
            {
                var result = await _socket.ReceiveAsync(buffer, CancellationToken.None);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await _socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
                    break;
                }

                _frames.Writer.TryWrite(JsonNode.Parse(Encoding.UTF8.GetString(buffer, 0, result.Count))!.AsObject());
            }
        }
        catch (WebSocketException)
        {
        }
        finally
        {
            _frames.Writer.TryComplete();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_socket.State == WebSocketState.Open)
        {
            await _socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
        }

        _socket.Dispose();
    }
}

/// <summary>A device key pair, like the one the tablet keeps in Android Keystore.</summary>
internal sealed class TestDevice : IDisposable
{
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

    public string Id { get; } = Guid.NewGuid().ToString();

    public string PublicKey => Base64Url.Encode(_key.ExportSubjectPublicKeyInfo());

    public string Sign(string payload) =>
        Base64Url.Encode(_key.SignData(Encoding.UTF8.GetBytes(payload), HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence));

    public void Dispose() => _key.Dispose();
}
