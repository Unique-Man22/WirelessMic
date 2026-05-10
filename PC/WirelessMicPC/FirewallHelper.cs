using System.Diagnostics;

namespace WirelessMicPC;

/// <summary>
/// Windows 防火墙规则管理器
///
/// 功能：
/// - 自动添加入站 UDP 端口规则，允许 Android 端发送的音频数据包通过
/// - 使用 netsh advfirewall 命令（需要管理员权限）
/// - 隐藏命令行窗口运行
///
/// 注意：首次运行时需要以管理员权限启动程序，
/// 否则防火墙规则添加会失败（但不影响程序核心功能）
/// </summary>
public static class FirewallHelper
{
    // 规则名称（用于标识和删除）
    private const string RuleName = "WirelessMicPC_UDP_8888";

    /// <summary>
    /// 添加防火墙入站规则：允许指定 UDP 端口的入站连接
    /// </summary>
    /// <param name="port">UDP 端口号</param>
    /// <returns>是否成功添加</returns>
    public static bool AddRule(int port = 8888)
    {
        try
        {
            // 先删除可能存在的旧规则
            RemoveRule(port);

            // 使用 netsh 添加入站规则
            // 参数说明：
            // advfirewall firewall add rule - 添加防火墙规则
            // dir=in - 入站方向
            // action=allow - 允许连接
            // protocol=UDP - UDP 协议
            // localport={port} - 本地端口
            // name={RuleName} - 规则名称
            var args = $"advfirewall firewall add rule name=\"{RuleName}\" " +
                       $"dir=in action=allow protocol=UDP localport={port}";

            return RunNetsh(args);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 删除防火墙入站规则
    /// </summary>
    /// <param name="port">UDP 端口号（仅用于日志，规则通过名称删除）</param>
    /// <returns>是否成功删除</returns>
    public static bool RemoveRule(int port = 8888)
    {
        try
        {
            var args = $"advfirewall firewall delete rule name=\"{RuleName}\"";
            return RunNetsh(args);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 检查防火墙规则是否已存在
    /// </summary>
    public static bool RuleExists()
    {
        try
        {
            var args = $"advfirewall firewall show rule name=\"{RuleName}\"";
            var output = RunNetshWithOutput(args);
            return !string.IsNullOrEmpty(output) && output.Contains(RuleName);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 执行 netsh 命令（隐藏窗口）
    /// </summary>
    private static bool RunNetsh(string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "netsh",
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true,    // 隐藏命令行窗口
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };

        using var process = Process.Start(psi);
        if (process == null) return false;

        process.WaitForExit(5000); // 最多等待 5 秒
        return process.ExitCode == 0;
    }

    /// <summary>
    /// 执行 netsh 命令并获取输出内容
    /// </summary>
    private static string RunNetshWithOutput(string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "netsh",
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };

        using var process = Process.Start(psi);
        if (process == null) return string.Empty;

        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit(5000);
        return output;
    }
}
