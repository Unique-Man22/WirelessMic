using NAudio.Wave;

namespace WirelessMicPC;

/// <summary>
/// 虚拟麦克风 - 使用 NAudio 实现软件级音频输出
///
/// 架构：
///   AudioBuffer(实现IWaveProvider)
///     → VolumeCalcProvider(透传+计算音量)
///       → WaveOutEvent
///         → VB-CABLE 虚拟音频设备
///
/// NAudio 1.10.0 API 说明：
/// - IWaveProvider：音频数据源接口，WaveOutEvent 会主动调用 Read() 拉取数据
/// - WaveOutEvent：事件驱动的音频输出，内部按 DesiredLatency 定时调用 Read()
/// - WaveOutEvent.GetCapabilities(i)：枚举系统播放设备
/// - WaveOutEvent.DeviceNumber：指定输出到哪个设备（Init 之前设置）
/// </summary>
public class VirtualMic : IDisposable
{
    // NAudio 核心组件
    private WaveOutEvent? _waveOut;
    private VolumeCalcProvider? _volumeCalcProvider;

    // 音频数据源（AudioBuffer 已实现 IWaveProvider）
    private readonly AudioBuffer _audioBuffer;

    // 运行状态
    private volatile bool _isRunning;

    // 音量值（由 VolumeCalcProvider 在 Read 回调中更新）
    private float _currentVolume;
    private readonly object _volumeLock = new();

    // VB-CABLE 播放端设备名（我们写入这里 → 会议软件从 CABLE Output 录音端读取）
    private const string VBCableDeviceName = "CABLE Input (VB-Audio Virtual Cable)";

    /// <summary>是否正在运行</summary>
    public bool IsRunning => _isRunning;

    /// <summary>当前音量电平（0.0 ~ 1.0）</summary>
    public float VolumeLevel { get { lock (_volumeLock) return _currentVolume; } }

    public VirtualMic(AudioBuffer audioBuffer)
    {
        _audioBuffer = audioBuffer;
    }

    /// <summary>
    /// 初始化音频输出设备
    ///
    /// 步骤：
    /// 1. 枚举系统所有播放设备，查找 VB-CABLE
    /// 2. 将 WaveOutEvent.DeviceNumber 设为 VB-CABLE 的设备索引
    /// 3. 创建 VolumeCalcProvider 包装层并绑定到输出设备
    /// </summary>
    public void Init()
    {
        // ========== 第一步：枚举播放设备，查找 VB-CABLE ==========
        int deviceIndex = FindVBCableDevice();

        // ========== 第二步：创建 WaveOutEvent 并指定输出设备 ==========
        _waveOut = new WaveOutEvent
        {
            DeviceNumber = deviceIndex,  // 指定输出到 VB-CABLE
            DesiredLatency = 150,
            NumberOfBuffers = 3
        };

        // ========== 第三步：创建音量计算包装层并绑定 ==========
        _volumeCalcProvider = new VolumeCalcProvider(_audioBuffer, this);
        _waveOut.Init(_volumeCalcProvider);
    }

    /// <summary>
    /// 枚举系统所有播放设备，查找 VB-CABLE 虚拟设备
    ///
    /// NAudio 1.10.0 API：
    /// - WaveOutEvent.DeviceCount：系统播放设备总数（包含默认设备，索引从 -1 开始）
    /// - WaveOutEvent.GetCapabilities(deviceNumber)：获取指定设备的 WaveOutCapabilities
    /// - WaveOutCapabilities.ProductName：设备显示名称
    ///
    /// 设备索引说明：
    /// - -1 = WaveOut 映射的默认设备（WaveOutEvent 默认值）
    /// - 0, 1, 2, ... = 具体的硬件/虚拟设备
    /// </summary>
    private static int FindVBCableDevice()
    {
        // NAudio 1.10.0：设备枚举的静态方法在 WaveOut 类上，不在 WaveOutEvent 上
        // WaveOut.DeviceCount / WaveOut.GetCapabilities() 是全局的设备查询接口
        int deviceCount = WaveOut.DeviceCount;

        // 遍历所有播放设备（索引从 0 开始）
        for (int i = 0; i < deviceCount; i++)
        {
            var caps = WaveOut.GetCapabilities(i);
            // ProductName 最大 31 字符，可能被截断，所以用 Contains 匹配
            // 匹配 "CABLE Input"：这是 VB-CABLE 的播放端（我们写入音频到这里）
            // 会议软件通过 "CABLE Output"（录音端）读取音频作为麦克风输入
            if (caps.ProductName.Contains("CABLE Input", StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        // 未找到 VB-CABLE，抛出明确异常
        throw new InvalidOperationException(
            "未找到 VB-CABLE 虚拟音频设备。\n\n" +
            $"请先安装 VB-Audio Virtual Cable：\n" +
            $"https://vb-audio.com/Cable/\n\n" +
            $"安装后重启本程序。\n" +
            $"（当前系统检测到 {deviceCount} 个播放设备，均不含 \"{VBCableDeviceName}\"）");
    }

    /// <summary>
    /// 启动音频输出
    /// </summary>
    public void Start()
    {
        if (_isRunning) return;
        if (_waveOut == null)
            throw new InvalidOperationException("请先调用 Init() 初始化音频设备");

        _isRunning = true;
        _waveOut.Play();
    }

    /// <summary>
    /// 停止音频输出
    /// </summary>
    public void Stop()
    {
        if (!_isRunning) return;

        _isRunning = false;

        try { _waveOut?.Stop(); } catch { }
        _audioBuffer.Clear();

        lock (_volumeLock) _currentVolume = 0f;
    }

    /// <summary>
    /// 更新音量值（由 VolumeCalcProvider 在 Read 回调中调用）
    /// </summary>
    internal void UpdateVolume(float rms)
    {
        lock (_volumeLock) _currentVolume = rms;
    }

    /// <summary>
    /// 获取当前音量电平值（0.0 ~ 1.0）
    /// </summary>
    public float GetVolumeLevel()
    {
        return VolumeLevel;
    }

    /// <summary>
    /// 释放所有资源
    /// </summary>
    public void Dispose()
    {
        Stop();
        _waveOut?.Dispose();
        _waveOut = null;
    }
}
