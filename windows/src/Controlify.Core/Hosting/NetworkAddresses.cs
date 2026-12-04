using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Controlify.Core.Hosting;

/// <summary>Finds the LAN addresses a tablet can reach, best candidates first.</summary>
public static class NetworkAddresses
{
    private static readonly string[] VirtualAdapterHints =
        ["virtual", "vethernet", "hyper-v", "vmware", "virtualbox", "docker", "wsl", "loopback", "tailscale", "zerotier", "vpn", "tap-", "bluetooth"];

    public static IReadOnlyList<string> GetLanIPv4()
    {
        var candidates = new List<(int Rank, string Address)>();
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
            {
                continue;
            }

            var label = (nic.Name + " " + nic.Description).ToLowerInvariant();
            var isVirtual = VirtualAdapterHints.Any(label.Contains);
            var rank = isVirtual ? 2 : nic.NetworkInterfaceType switch
            {
                NetworkInterfaceType.Ethernet or NetworkInterfaceType.GigabitEthernet => 0,
                NetworkInterfaceType.Wireless80211 => 0,
                _ => 1,
            };

            foreach (var ua in nic.GetIPProperties().UnicastAddresses)
            {
                if (ua.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ua.Address) && !IsLinkLocal(ua.Address))
                {
                    candidates.Add((rank + (IsPrivate(ua.Address) ? 0 : 3), ua.Address.ToString()));
                }
            }
        }

        return candidates.OrderBy(c => c.Rank).Select(c => c.Address).Distinct().ToList();
    }

    private static bool IsLinkLocal(IPAddress a) => a.GetAddressBytes() is [169, 254, ..];

    private static bool IsPrivate(IPAddress a) => a.GetAddressBytes() switch
    {
        [10, ..] => true,
        [172, var b, ..] when b is >= 16 and <= 31 => true,
        [192, 168, ..] => true,
        _ => false,
    };
}
