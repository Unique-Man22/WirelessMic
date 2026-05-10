using System.Diagnostics;

namespace WirelessMicPC;

/// <summary>
/// ADB 命令行封装工具类。
/// 用于在 ADB USB 传输模式下管理端口转发/反向代理。
/// 优先使用程序目录下的 Tools\Adb\adb.exe，若不存在则降级到系统 PATH。
/// </summary>
public static class AdbHelper
{
    private const int AdbTimeoutMs = 5000;
    private static readonly string _bundledAdbPath = Path.Combine(
        AppContext.BaseDirectory, "Tools", "Adb", "adb.exe");

    private static string? _resolvedAdbPath;

    /// <summary>
    /// 获取 ADB 可执行文件路径。
    /// 优先使用程序目录下 Tools\Adb\adb.exe；若文件缺失则降级到系统 PATH 中的 adb。
    /// </summary>
    private static string GetAdbPath()
    {
        if (_resolvedAdbPath != null) return _resolvedAdbPath;

        if (File.Exists(_bundledAdbPath))
        {
            _resolvedAdbPath = _bundledAdbPath;
        }
        else
        {
            _resolvedAdbPath = "adb";
            Trace.WriteLine($"[WARN] 集成 ADB 文件不存在: {_bundledAdbPath}，降级使用系统 PATH 中的 adb");
        }

        return _resolvedAdbPath;
    }

    /// <summary>
    /// 执行 adb reverse --remove tcp:8000，移除反向端口映射。
    /// 触发时机：从 ADB USB 切换至 UDP Wi-Fi、Stop() 调用、程序退出时。
    /// </summary>
    public static bool RemoveReverse(int port = 8000)
    {
        try
        {
            return RunAdb($"reverse --remove tcp:{port}");
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 执行 adb reverse tcp:{port} tcp:{port}，建立反向端口映射。
    /// 在 ADB USB 模式启动时调用，确保 Android 端可连接。
    /// </summary>
    public static bool SetupReverse(int port = 8000)
    {
        try
        {
            return RunAdb($"reverse tcp:{port} tcp:{port}");
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 检查是否有 ADB 设备已连接。
    /// </summary>
    public static bool IsDeviceConnected()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = GetAdbPath(),
                Arguments = "devices",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            using var process = Process.Start(psi);
            if (process == null) return false;
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(AdbTimeoutMs);
            // 输出中至少有两行（标题行 + 设备行）才算有设备连接
            var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            return lines.Length >= 2 && lines.Any(l => l.Contains("device") && !l.StartsWith("List"));
        }
        catch
        {
            return false;
        }
    }

    private static bool RunAdb(string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = GetAdbPath(),
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        using var process = Process.Start(psi);
        if (process == null) return false;
        process.WaitForExit(AdbTimeoutMs);
        return process.ExitCode == 0;
    }
}
