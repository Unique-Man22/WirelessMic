using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace WirelessMicPC.Utils;

/// <summary>
/// 网络工具类 - 获取本机局域网 IP 地址
/// </summary>
public static class IPUtil
{
    /// <summary>
    /// 获取本机局域网 IPv4 地址（排除回环地址和虚拟网卡）
    /// 优先返回 WiFi/以太网等物理网卡的地址
    /// </summary>
    public static string GetLocalIPv4()
    {
        try
        {
            // 遍历所有网络接口，筛选出可用的物理网卡
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                // 跳过非工作状态的网卡
                if (ni.OperationalStatus != OperationalStatus.Up)
                    continue;

                // 跳过回环接口和隧道接口（VPN等虚拟网卡）
                var type = ni.NetworkInterfaceType;
                if (type == NetworkInterfaceType.Loopback ||
                    type == NetworkInterfaceType.Tunnel ||
                    type == NetworkInterfaceType.Unknown)
                    continue;

                // 跳过虚拟网卡（名称包含常见虚拟网卡关键字）
                var name = ni.Name.ToLower();
                if (name.Contains("virtual") || name.Contains("vmware") ||
                    name.Contains("vbox") || name.Contains("vpn") ||
                    name.Contains("docker") || name.Contains("wsl"))
                    continue;

                // 获取该网卡的单播地址
                var props = ni.GetIPProperties();
                foreach (var addr in props.UnicastAddresses)
                {
                    if (addr.Address.AddressFamily == AddressFamily.InterNetwork)
                    {
                        var ip = addr.Address.ToString();
                        // 确保是局域网地址（10.x / 172.16-31.x / 192.168.x）
                        if (IsPrivateIP(ip))
                            return ip;
                    }
                }
            }
        }
        catch
        {
            // 异常时走备用方案
        }

        // 备用方案：通过 DNS 获取主机名对应的 IP
        try
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var addr in host.AddressList)
            {
                if (addr.AddressFamily == AddressFamily.InterNetwork)
                {
                    var ip = addr.ToString();
                    if (IsPrivateIP(ip))
                        return ip;
                }
            }
        }
        catch { }

        return "127.0.0.1";
    }

    /// <summary>
    /// 判断是否为私有/局域网 IP 地址
    /// </summary>
    private static bool IsPrivateIP(string ip)
    {
        var parts = ip.Split('.');
        if (parts.Length != 4) return false;

        if (!int.TryParse(parts[0], out var a) ||
            !int.TryParse(parts[1], out var b))
            return false;

        // 10.0.0.0/8
        if (a == 10) return true;
        // 172.16.0.0/12
        if (a == 172 && b >= 16 && b <= 31) return true;
        // 192.168.0.0/16
        if (a == 192 && b == 168) return true;

        return false;
    }
}
