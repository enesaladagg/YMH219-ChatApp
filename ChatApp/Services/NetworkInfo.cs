using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace YMH219.ChatApp.Services;

public static class NetworkInfo
{
    /// <summary>Yerel ağdaki diğer bilgisayarların kullanabileceği IPv4 adresleri.</summary>
    public static IReadOnlyList<string> LocalIPv4Addresses()
    {
        try
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                            n.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                            n.GetIPProperties().GatewayAddresses.Count > 0) // Çoğu sanal adaptörü eler.
                .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
                .Select(a => a.Address.ToString())
                .ToList();
        }
        catch (NetworkInformationException)
        {
            return [];
        }
    }
}
