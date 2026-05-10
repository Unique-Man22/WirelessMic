using System.Net;
using System.Net.Sockets;

namespace WirelessMicPC;

/// <summary>
/// UDP 音频流接收器
/// 负责监听指定端口，接收 Android 端发送的 PCM 音频数据包，
/// 并将数据推送到 AudioBuffer 缓冲队列中。
///
/// 设计要点：
/// - 使用异步接收，避免阻塞 UI 线程
/// - 超时 3 秒未收到数据视为连接断开
/// - 线程安全的 Start/Stop 控制
/// </summary>
public class UdpReceiver : IDisposable
{
    private UdpClient? _udpClient;
    private CancellationTokenSource? _cts;
    private Task? _receiveTask;

    // 音频数据缓冲区引用，接收到的数据直接推入
    private readonly AudioBuffer _audioBuffer;

    // 端口号
    private int _port;

    // 超时检测：记录最后一次收到数据的时间（用锁保护）
    private DateTime _lastReceiveTime = DateTime.MinValue;
    private readonly object _timeLock = new();

    // 连接状态
    private volatile bool _isConnected;

    /// <summary>是否正在接收数据</summary>
    public bool IsRunning => _cts != null && !_cts.IsCancellationRequested;

    /// <summary>Android 端是否已连接（3秒内有数据到达）</summary>
    public bool IsConnected => _isConnected;

    /// <summary>最后一次收到数据的时间</summary>
    public DateTime LastReceiveTime { get { lock (_timeLock) return _lastReceiveTime; } }

    /// <summary>
    /// 连接状态变化事件（true=已连接，false=已断开）
    /// </summary>
    public event Action<bool>? ConnectionChanged;

    /// <summary>
    /// 接收到数据包事件（用于统计等）
    /// </summary>
    public event Action<int>? PacketReceived;

    public UdpReceiver(AudioBuffer audioBuffer, int port = 8888)
    {
        _audioBuffer = audioBuffer;
        _port = port;
    }

    /// <summary>
    /// 启动 UDP 接收
    /// </summary>
    public void Start()
    {
        if (IsRunning) return;

        try
        {
            // 创建 UDP 客户端并绑定端口
            _udpClient = new UdpClient(_port);
            // 设置接收缓冲区大小（256KB，减少丢包概率）
            _udpClient.Client.ReceiveBufferSize = 256 * 1024;

            _cts = new CancellationTokenSource();
            lock (_timeLock) _lastReceiveTime = DateTime.Now;
            _isConnected = false;

            // 启动异步接收任务
            _receiveTask = Task.Run(() => ReceiveLoopAsync(_cts.Token));
        }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
        {
            throw new InvalidOperationException($"端口 {_port} 已被占用，请关闭占用该端口的程序或更换端口。");
        }
    }

    /// <summary>
    /// 停止 UDP 接收
    /// </summary>
    public void Stop()
    {
        if (!IsRunning) return;

        _cts?.Cancel();

        // 关闭 UDP 客户端（这会使阻塞中的 ReceiveAsync 抛出异常，从而退出循环）
        try { _udpClient?.Close(); } catch { }

        // 等待接收任务结束（最多 2 秒）
        try { _receiveTask?.Wait(2000); } catch { }

        _cts?.Dispose();
        _cts = null;
        _udpClient?.Dispose();
        _udpClient = null;

        // 更新连接状态
        if (_isConnected)
        {
            _isConnected = false;
            ConnectionChanged?.Invoke(false);
        }
    }

    /// <summary>
    /// 更新监听端口（需要重启才能生效）
    /// </summary>
    public void SetPort(int port)
    {
        _port = port;
    }

    /// <summary>
    /// 核心接收循环 - 异步接收 UDP 数据包并推入缓冲区
    /// </summary>
    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        // 超时检测定时器：每秒检查一次连接状态
        using var timeoutTimer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        var timeoutTask = CheckTimeoutAsync(timeoutTimer, ct);

        while (!ct.IsCancellationRequested)
        {
            try
            {
                // 异步等待 UDP 数据包
                var result = await _udpClient!.ReceiveAsync(ct);

                if (result.Buffer.Length > 0)
                {
                    // 更新接收时间戳和连接状态
                    lock (_timeLock) _lastReceiveTime = DateTime.Now;

                    if (!_isConnected)
                    {
                        _isConnected = true;
                        ConnectionChanged?.Invoke(true);
                    }

                    // 将接收到的音频数据推入缓冲队列
                    _audioBuffer.Write(result.Buffer, 0, result.Buffer.Length);

                    // 触发数据包接收事件
                    PacketReceived?.Invoke(result.Buffer.Length);
                }
            }
            catch (OperationCanceledException)
            {
                // 正常取消，退出循环
                break;
            }
            catch (SocketException)
            {
                // Socket 被关闭（Stop 调用），退出循环
                if (ct.IsCancellationRequested) break;

                // 其他 Socket 错误，短暂等待后重试
                await Task.Delay(100, ct);
            }
            catch (ObjectDisposedException)
            {
                // UdpClient 已释放，退出循环
                break;
            }
            catch (Exception)
            {
                // 未预期的异常，短暂等待后重试
                if (ct.IsCancellationRequested) break;
                await Task.Delay(100, ct);
            }
        }
    }

    /// <summary>
    /// 超时检测：3 秒未收到数据则判定为断开
    /// </summary>
    private async Task CheckTimeoutAsync(PeriodicTimer timer, CancellationToken ct)
    {
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                DateTime lastTime;
                lock (_timeLock) lastTime = _lastReceiveTime;
                if (_isConnected &&
                    (DateTime.Now - lastTime).TotalSeconds > 3)
                {
                    _isConnected = false;
                    ConnectionChanged?.Invoke(false);
                }
            }
        }
        catch (OperationCanceledException) { }
    }

    public void Dispose()
    {
        Stop();
    }
}
