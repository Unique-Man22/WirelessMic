using System.Net;
using System.Net.Sockets;

namespace WirelessMicPC;

/// <summary>
/// ADB TCP 接收器：通过 TcpListener 监听 127.0.0.1:8000，
/// 接收 Android 端经 ADB reverse 转发的 PCM 裸流，推入 AudioBuffer。
///
/// 使用方式：
/// 1. Android 端执行 adb reverse tcp:8000 tcp:8000
/// 2. Android 端通过 TcpClient 连接 127.0.0.1:8000 发送音频数据
/// 3. 本端 TcpListener 接受连接后异步读取 NetworkStream
/// </summary>
public class AdbTcpReceiver : IDisposable
{
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private Task? _acceptTask;

    private readonly AudioBuffer _audioBuffer;
    private readonly int _port;

    private DateTime _lastReceiveTime = DateTime.MinValue;
    private readonly object _timeLock = new();
    private volatile bool _isConnected;

    /// <summary>接收器是否正在运行</summary>
    public bool IsRunning => _cts != null && !_cts.IsCancellationRequested;

    /// <summary>是否有客户端已连接并正在传输数据</summary>
    public bool IsConnected => _isConnected;

    /// <summary>最后一次收到数据的时间</summary>
    public DateTime LastReceiveTime { get { lock (_timeLock) return _lastReceiveTime; } }

    /// <summary>连接状态变化回调（线程回调，UI 更新需 Invoke）</summary>
    public event Action<bool>? ConnectionChanged;

    /// <summary>收到数据包回调（线程回调）</summary>
    public event Action<int>? PacketReceived;

    public AdbTcpReceiver(AudioBuffer audioBuffer, int port = 8000)
    {
        _audioBuffer = audioBuffer;
        _port = port;
    }

    /// <summary>启动 TCP 监听，开始异步接收</summary>
    public async Task StartAsync()
    {
        if (IsRunning) return;

        try
        {
            _listener = new TcpListener(IPAddress.Loopback, _port);
            _listener.Start();
            _cts = new CancellationTokenSource();
            lock (_timeLock) _lastReceiveTime = DateTime.Now;
            _isConnected = false;
            _acceptTask = Task.Run(() => AcceptLoopAsync(_cts.Token));

            // 尝试建立 ADB reverse 映射（静默失败即可，用户可能已手动设置）
            await Task.Run(() => AdbHelper.SetupReverse(_port));
        }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
        {
            throw new InvalidOperationException(
                $"端口 {_port} 已被占用。\n\n" +
                $"可能原因：\n" +
                $"1. 另一个实例正在运行\n" +
                $"2. 其他程序占用了该端口\n\n" +
                $"请关闭占用端口的程序后重试。");
        }
    }

    /// <summary>停止监听，断开连接，释放资源，并移除 ADB reverse 映射</summary>
    public void Stop()
    {
        if (!IsRunning) return;

        _cts?.Cancel();
        try { _listener?.Stop(); } catch { }
        try { _acceptTask?.Wait(3000); } catch { }
        _cts?.Dispose();
        _cts = null;
        _listener = null;

        if (_isConnected)
        {
            _isConnected = false;
            ConnectionChanged?.Invoke(false);
        }

        // 释放 ADB reverse 端口映射
        Task.Run(() => AdbHelper.RemoveReverse(_port));
    }

    /// <summary>
    /// 主循环：持续接受客户端连接。
    /// 每个连接启动独立的读取任务，连接断开后自动等待下一个连接。
    /// </summary>
    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var client = await _listener!.AcceptTcpClientAsync(ct);
                // 为每个连接启动独立的读取任务
                _ = Task.Run(() => HandleClientAsync(client, ct), ct);
            }
            catch (OperationCanceledException) { break; }
            catch (ObjectDisposedException) { break; }
            catch (SocketException)
            {
                if (ct.IsCancellationRequested) break;
                await Task.Delay(500, ct);
            }
        }
    }

    /// <summary>
    /// 处理单个客户端连接：异步读取 NetworkStream，推入 AudioBuffer。
    /// 断线时触发静音填充，确保无杂音。
    /// </summary>
    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        using (client)
        {
            NetworkStream? stream = null;
            try
            {
                stream = client.GetStream();
                client.NoDelay = true; // 禁用 Nagle，降低延迟

                // 标记已连接
                lock (_timeLock) _lastReceiveTime = DateTime.Now;
                if (!_isConnected)
                {
                    _isConnected = true;
                    ConnectionChanged?.Invoke(true);
                }

                var buffer = new byte[4096];

                while (!ct.IsCancellationRequested)
                {
                    int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, ct);

                    if (bytesRead == 0)
                    {
                        // 对端关闭连接
                        break;
                    }

                    // 确保 2 字节对齐（16bit 采样）
                    int alignedBytes = bytesRead - (bytesRead % 2);
                    if (alignedBytes <= 0) continue;

                    lock (_timeLock) _lastReceiveTime = DateTime.Now;

                    if (!_isConnected)
                    {
                        _isConnected = true;
                        ConnectionChanged?.Invoke(true);
                    }

                    _audioBuffer.Write(buffer, 0, alignedBytes);
                    PacketReceived?.Invoke(alignedBytes);
                }
            }
            catch (OperationCanceledException) { }
            catch (ObjectDisposedException) { }
            catch (IOException)
            {
                // 网络流异常，连接断开
            }
            catch (SocketException)
            {
                // Socket 异常
            }
            finally
            {
                try { stream?.Dispose(); } catch { }
            }

            // 连接断开：标记状态，等待下一个连接
            if (_isConnected && !ct.IsCancellationRequested)
            {
                _isConnected = false;
                ConnectionChanged?.Invoke(false);
            }
        }
    }

    public void Dispose() => Stop();
}
