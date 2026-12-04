using System.Net;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Controlify.Protocol;
using Microsoft.Extensions.Logging;

namespace Controlify.Agent.Platform;

/// <summary>
/// Advertises <c>_controlify._tcp</c> through the Windows built-in mDNS responder (DnsServiceRegister,
/// Windows 10 1809+), so it never fights Windows for UDP 5353. Best effort: pairing works without it.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed partial class MdnsAdvertiser : IDisposable
{
    private const uint DnsQueryRequestVersion1 = 1;
    private const uint DnsRequestPending = 9506;

    private readonly ILogger _logger;
    private readonly RegisterCompleteCallback _callback;
    private IntPtr _instance;
    private IntPtr _request;

    public MdnsAdvertiser(ILogger<MdnsAdvertiser> logger)
    {
        _logger = logger;
        _callback = OnRegisterComplete;
    }

    public void Start(string instanceName, string agentId, string fingerprint, int port, string? ipv4)
    {
        try
        {
            var host = Dns.GetHostName();
            var serviceName = $"{Sanitize(instanceName)}.{ProtocolConstants.ServiceType}.local";
            string[] keys = ["id", "v", "fp"];
            string[] values = [agentId, ProtocolConstants.Version.ToString(System.Globalization.CultureInfo.InvariantCulture), fingerprint];

            uint ip = 0;
            if (ipv4 is not null && IPAddress.TryParse(ipv4, out var address))
            {
                ip = BitConverter.ToUInt32(address.GetAddressBytes());
            }

            var keyPtrs = keys.Select(Marshal.StringToHGlobalUni).ToArray();
            var valuePtrs = values.Select(Marshal.StringToHGlobalUni).ToArray();
            try
            {
                unsafe
                {
                    fixed (IntPtr* k = keyPtrs)
                    fixed (IntPtr* v = valuePtrs)
                    {
                        _instance = DnsServiceConstructInstance(serviceName, host + ".local", ip == 0 ? null : &ip, null, (ushort)port, 0, 0, (uint)keys.Length, k, v);
                    }
                }
            }
            finally
            {
                foreach (var p in keyPtrs.Concat(valuePtrs))
                {
                    Marshal.FreeHGlobal(p);
                }
            }

            if (_instance == IntPtr.Zero)
            {
                _logger.LogWarning("mDNS: could not build the service instance.");
                return;
            }

            var request = new RegisterRequest
            {
                Version = DnsQueryRequestVersion1,
                InterfaceIndex = 0,
                ServiceInstance = _instance,
                Callback = Marshal.GetFunctionPointerForDelegate(_callback),
            };
            _request = Marshal.AllocHGlobal(Marshal.SizeOf<RegisterRequest>());
            Marshal.StructureToPtr(request, _request, false);
            var status = DnsServiceRegister(_request, IntPtr.Zero);
            if (status != DnsRequestPending)
            {
                _logger.LogWarning("mDNS registration failed with status {Status}.", status);
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            _logger.LogWarning("mDNS is not available on this Windows version; tablets will use known addresses.");
        }
    }

    public void Dispose()
    {
        if (_request != IntPtr.Zero)
        {
            try
            {
                _ = DnsServiceDeRegister(_request, IntPtr.Zero);
            }
            catch (EntryPointNotFoundException)
            {
            }
        }

        // The request and instance must stay valid until deregistration completes; they are released at process exit.
        _request = IntPtr.Zero;
    }

    private void OnRegisterComplete(uint status, IntPtr context, IntPtr instance)
    {
        if (status == 0)
        {
            _logger.LogInformation("mDNS service registered.");
        }
        else
        {
            _logger.LogWarning("mDNS registration completed with status {Status}.", status);
        }

        if (instance != IntPtr.Zero)
        {
            DnsServiceFreeInstance(instance);
        }
    }

    private static string Sanitize(string name) => new(name.Select(c => char.IsLetterOrDigit(c) || c is '-' or ' ' ? c : '-').ToArray());

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void RegisterCompleteCallback(uint status, IntPtr queryContext, IntPtr instance);

    [StructLayout(LayoutKind.Sequential)]
    private struct RegisterRequest
    {
        public uint Version;
        public uint InterfaceIndex;
        public IntPtr ServiceInstance;
        public IntPtr Callback;
        public IntPtr QueryContext;
        public IntPtr Credentials;
        public int UnicastEnabled;
    }

    [LibraryImport("dnsapi.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static unsafe partial IntPtr DnsServiceConstructInstance(
        string serviceName, string hostName, uint* ip4, void* ip6, ushort port, ushort priority, ushort weight,
        uint propertiesCount, IntPtr* keys, IntPtr* values);

    [LibraryImport("dnsapi.dll")]
    private static partial void DnsServiceFreeInstance(IntPtr instance);

    [LibraryImport("dnsapi.dll")]
    private static partial uint DnsServiceRegister(IntPtr request, IntPtr cancel);

    [LibraryImport("dnsapi.dll")]
    private static partial uint DnsServiceDeRegister(IntPtr request, IntPtr cancel);
}
