using System.Net;
using System.Security.Authentication;
using Controlify.Core.Hosting;
using Controlify.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Server.Kestrel.Https;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Controlify.Server;

/// <summary>The local secure WebSocket endpoint (<c>wss://host:port/ws</c>) backed by Kestrel.</summary>
public sealed class AgentServer : IAsyncDisposable
{
    private readonly WebApplication _app;

    private AgentServer(WebApplication app, int port)
    {
        _app = app;
        Port = port;
    }

    /// <summary>The port actually bound (useful when 0 was requested).</summary>
    public int Port { get; }

    /// <param name="bindAddress">Defaults to all interfaces. Tests use loopback.</param>
    public static async Task<AgentServer> StartAsync(AgentRuntime runtime, int port, IPAddress? bindAddress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory });
        builder.Services.AddSingleton(runtime.LoggerFactory);
        builder.WebHost.ConfigureKestrel(kestrel =>
        {
            kestrel.AddServerHeader = false;
            kestrel.Limits.MaxConcurrentConnections = 32;
            kestrel.Limits.MaxConcurrentUpgradedConnections = 16;
            kestrel.Limits.MaxRequestBodySize = 64 * 1024;

            void Https(ListenOptions listen) => listen.UseHttps(new HttpsConnectionAdapterOptions
            {
                ServerCertificate = runtime.Certificate.Certificate,
                ClientCertificateMode = ClientCertificateMode.NoCertificate,
                SslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
            });

            if (bindAddress is null)
            {
                kestrel.ListenAnyIP(port, Https);
            }
            else
            {
                kestrel.Listen(bindAddress, port, Https);
            }
        });

        var app = builder.Build();
        app.UseWebSockets(new WebSocketOptions
        {
            KeepAliveInterval = ProtocolConstants.KeepAliveInterval,
            KeepAliveTimeout = ProtocolConstants.KeepAliveInterval * 2,
        });

        var logger = runtime.LoggerFactory.CreateLogger<AgentServer>();
        app.Map(ProtocolConstants.WebSocketPath, async context =>
        {
            if (!context.WebSockets.IsWebSocketRequest)
            {
                context.Response.StatusCode = StatusCodes.Status426UpgradeRequired;
                return;
            }

            using var socket = await context.WebSockets.AcceptWebSocketAsync();
            var remote = context.Connection.RemoteIpAddress?.ToString() ?? "?";
            using var connection = new AgentConnection(runtime, socket, remote, runtime.LoggerFactory.CreateLogger<AgentConnection>());
            await connection.RunAsync(context.RequestAborted);
        });

        await app.StartAsync(cancellationToken);
        var bound = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses
            .Select(a => new Uri(a.Replace("://*:", "://localhost:", StringComparison.Ordinal).Replace("://+:", "://localhost:", StringComparison.Ordinal)).Port)
            .FirstOrDefault(port);
        logger.LogInformation("Controlify agent listening on port {Port} (fingerprint {Fingerprint}).", bound, Fingerprints.ShortForm(runtime.Certificate.Fingerprint));
        return new AgentServer(app, bound);
    }

    public async ValueTask DisposeAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        await _app.StopAsync(timeout.Token);
        await _app.DisposeAsync();
    }
}
