using WirelessMicPC.Utils;

namespace WirelessMicPC;

/// <summary>
/// 传输模式枚举
/// </summary>
public enum TransportMode
{
    /// <summary>UDP Wi-Fi 模式：通过局域网 UDP 接收音频</summary>
    UdpWifi,
    /// <summary>ADB USB 模式：通过 ADB reverse + TCP 接收音频</summary>
    AdbUsb
}

/// <summary>
/// 主窗体 - 无线麦克风 PC 接收端
///
/// 职责：
/// 1. 展示本机 IP 和连接状态，方便 Android 端输入
/// 2. 控制接收器（UDP / ADB TCP）和音频输出的启停
/// 3. 实时显示音量电平和缓冲区状态
/// 4. 支持最小化到系统托盘
/// 5. 异常捕获与友好提示
/// </summary>
public partial class MainForm : Form
{
    // ========== 核心组件 ==========
    private AudioBuffer? _audioBuffer;
    private UdpReceiver? _udpReceiver;
    private AdbTcpReceiver? _adbReceiver;
    private VirtualMic? _virtualMic;

    // 传输模式
    private TransportMode _currentMode = TransportMode.UdpWifi;

    // 状态跟踪
    private bool _isRunning;
    private bool _isConnected;
    private bool _isClosing; // 标记是否真正关闭（而非最小化到托盘）

    public MainForm()
    {
        InitializeComponent();
    }

    // ========== 窗体事件 ==========

    /// <summary>
    /// 窗体加载时：获取本机 IP、尝试添加防火墙规则、设置托盘图标
    /// </summary>
    private void MainForm_Load(object? sender, EventArgs e)
    {
        // 获取并显示本机局域网 IP
        _lblLocalIP.Text = IPUtil.GetLocalIPv4();

        // 尝试添加防火墙规则（静默执行，失败不影响核心功能）
        Task.Run(() =>
        {
            try
            {
                FirewallHelper.AddRule(8888);
            }
            catch { /* 非管理员权限时会失败，忽略 */ }
        });

        // 设置托盘图标（使用应用程序默认图标）
        try
        {
            _notifyIcon.Icon = SystemIcons.Application;
        }
        catch { }
    }

    /// <summary>
    /// 窗体关闭时：确认退出或最小化到托盘
    /// </summary>
    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!_isClosing)
        {
            // 用户点击关闭按钮时，最小化到托盘而不是退出
            e.Cancel = true;
            MinimizeToTray();
            return;
        }

        // 真正退出时停止所有组件
        StopAll();
    }

    /// <summary>
    /// 窗体大小变化时：最小化到系统托盘
    /// </summary>
    private void MainForm_Resize(object? sender, EventArgs e)
    {
        if (WindowState == FormWindowState.Minimized)
        {
            MinimizeToTray();
        }
    }

    // ========== 按钮事件 ==========

    /// <summary>
    /// 开始/停止按钮点击事件
    /// </summary>
    private void BtnStartStop_Click(object? sender, EventArgs e)
    {
        if (_isRunning)
        {
            StopAll();
        }
        else
        {
            StartAll();
        }
    }

    /// <summary>
    /// 传输模式切换事件
    /// </summary>
    private void CboMode_SelectedIndexChanged(object? sender, EventArgs e)
    {
        var newMode = _cboMode.SelectedIndex == 0 ? TransportMode.UdpWifi : TransportMode.AdbUsb;
        if (newMode == _currentMode) return;

        _currentMode = newMode;

        // 更新端口输入框：ADB 模式固定 8000，UDP 模式可编辑
        if (_currentMode == TransportMode.AdbUsb)
        {
            _txtPort.Text = "8000";
            _txtPort.Enabled = false;
        }
        else
        {
            _txtPort.Text = "8888";
            _txtPort.Enabled = !_isRunning;
        }

        // 如果正在运行，切换接收器
        if (_isRunning)
        {
            StopReceiver();

            // 从 ADB 切到 UDP 时，确保清理 ADB reverse
            if (newMode == TransportMode.UdpWifi)
            {
                Task.Run(() => AdbHelper.RemoveReverse(8000));
            }

            try
            {
                StartReceiver();
            }
            catch (Exception ex)
            {
                ShowError($"切换失败：{ex.Message}");
                StopAll();
            }
        }
    }

    // ========== 系统托盘事件 ==========

    private void NotifyIcon_DoubleClick(object? sender, EventArgs e)
    {
        RestoreFromTray();
    }

    private void TrayShow_Click(object? sender, EventArgs e)
    {
        RestoreFromTray();
    }

    private void TrayExit_Click(object? sender, EventArgs e)
    {
        _isClosing = true;
        _notifyIcon.Visible = false;
        Application.Exit();
    }

    // ========== 核心逻辑 ==========

    /// <summary>
    /// 启动所有组件：AudioBuffer → Receiver → VirtualMic
    /// </summary>
    private void StartAll()
    {
        // 验证端口号
        if (!int.TryParse(_txtPort.Text, out int port) || port < 1024 || port > 65535)
        {
            ShowError("端口号无效，请输入 1024~65535 之间的数字。");
            return;
        }

        try
        {
            // 创建音频缓冲区（采样率必须与 Android 端 AudioRecord 参数一致）
            int sampleRate = _currentMode == TransportMode.UdpWifi ? 44100 : 16000;
            _audioBuffer = new AudioBuffer(sampleRate);

            // 启动接收器
            StartReceiver();

            // 创建并初始化虚拟麦克风
            _virtualMic = new VirtualMic(_audioBuffer);
            _virtualMic.Init();
            _virtualMic.Start();

            // 更新 UI 状态
            _isRunning = true;
            UpdateUIState(true);

            // 启动 UI 刷新定时器
            _tmrUI.Start();
        }
        catch (InvalidOperationException ex)
        {
            // 端口占用等业务异常
            ShowError(ex.Message);
            StopAll();
        }
        catch (Exception ex)
        {
            ShowError($"启动失败：{ex.Message}");
            StopAll();
        }
    }

    /// <summary>
    /// 根据当前传输模式启动对应的接收器
    /// </summary>
    private void StartReceiver()
    {
        if (_currentMode == TransportMode.UdpWifi)
        {
            int port = int.TryParse(_txtPort.Text, out int p) ? p : 8888;
            _udpReceiver = new UdpReceiver(_audioBuffer!, port);
            _udpReceiver.ConnectionChanged += OnConnectionChanged;
            _udpReceiver.PacketReceived += OnPacketReceived;
            _udpReceiver.Start();
        }
        else // AdbUsb
        {
            int port = 8000; // ADB 模式固定端口
            _adbReceiver = new AdbTcpReceiver(_audioBuffer!, port);
            _adbReceiver.ConnectionChanged += OnConnectionChanged;
            _adbReceiver.PacketReceived += OnPacketReceived;
            _ = _adbReceiver.StartAsync(); // 异步启动，不阻塞 UI
        }
    }

    /// <summary>
    /// 停止当前接收器（不清理 AudioBuffer 和 VirtualMic）
    /// </summary>
    private void StopReceiver()
    {
        if (_udpReceiver != null)
        {
            try { _udpReceiver.Dispose(); } catch { }
            _udpReceiver = null;
        }
        if (_adbReceiver != null)
        {
            try { _adbReceiver.Dispose(); } catch { }
            _adbReceiver = null;
        }
    }

    /// <summary>
    /// 停止所有组件（安全释放）
    /// </summary>
    private void StopAll()
    {
        _tmrUI.Stop();

        try { _virtualMic?.Dispose(); } catch { }

        StopReceiver();

        // 确保清理 ADB reverse 映射
        if (_currentMode == TransportMode.AdbUsb)
        {
            Task.Run(() => AdbHelper.RemoveReverse(8000));
        }

        _virtualMic = null;
        _audioBuffer = null;

        _isRunning = false;
        _isConnected = false;

        // 在 UI 线程更新状态
        if (InvokeRequired)
        {
            BeginInvoke(() => UpdateUIState(false));
        }
        else
        {
            UpdateUIState(false);
        }
    }

    // ========== 回调处理 ==========

    /// <summary>
    /// 连接状态变化回调（来自后台线程）
    /// </summary>
    private void OnConnectionChanged(bool connected)
    {
        _isConnected = connected;
        // 在 UI 线程中更新（通过定时器统一刷新，避免频繁 Invoke）
    }

    /// <summary>
    /// 收到数据包回调（来自后台线程）
    /// </summary>
    private void OnPacketReceived(int bytes)
    {
        // 数据量统计等可在此扩展
    }

    // ========== UI 刷新 ==========

    /// <summary>
    /// 定时器事件：每 100ms 刷新一次 UI（音量、缓冲、连接状态）
    /// 使用 Timer 而非在回调中 Invoke，避免频繁跨线程调用导致 UI 卡顿
    /// </summary>
    private void TmrUI_Tick(object? sender, EventArgs e)
    {
        if (!_isRunning) return;

        // 更新连接状态
        if (_isConnected)
        {
            _lblConnection.Text = "已连接";
            _lblConnection.ForeColor = Color.FromArgb(76, 175, 80); // 绿色
        }
        else
        {
            string waitingText = _currentMode == TransportMode.AdbUsb
                ? "等待 ADB 连接..."
                : "等待连接...";
            _lblConnection.Text = waitingText;
            _lblConnection.ForeColor = Color.FromArgb(255, 152, 0); // 橙色
        }

        // 更新音量进度条
        if (_virtualMic != null)
        {
            float volume = _virtualMic.GetVolumeLevel();
            // 将 0.0~1.0 映射到 0~100，使用平方根增强小音量的可见性
            int displayValue = (int)(Math.Sqrt(volume) * 100);
            _prgVolume.Value = Math.Min(100, Math.Max(0, displayValue));
        }

        // 更新缓冲区状态
        if (_audioBuffer != null)
        {
            double bufferedMs = _audioBuffer.BufferedMilliseconds;
            int bufferedBytes = _audioBuffer.BufferedBytes;
            int underruns = _audioBuffer.UnderrunCount;

            string status;
            if (bufferedMs < 50)
                status = $"低 ({bufferedMs:F0}ms / {bufferedBytes}B)";
            else if (bufferedMs < 300)
                status = $"正常 ({bufferedMs:F0}ms / {bufferedBytes}B)";
            else
                status = $"高 ({bufferedMs:F0}ms / {bufferedBytes}B)";

            if (underruns > 0)
                status += $" | 补零: {underruns}次";

            _lblBuffer.Text = status;
        }
    }

    // ========== UI 状态更新 ==========

    /// <summary>
    /// 更新 UI 控件的启用/禁用状态和文字
    /// </summary>
    private void UpdateUIState(bool running)
    {
        if (running)
        {
            _btnStartStop.Text = "■ 停止接收";
            _btnStartStop.BackColor = Color.FromArgb(244, 67, 54); // 红色
            _lblStatus.Text = "运行中";
            _lblStatus.ForeColor = Color.FromArgb(76, 175, 80); // 绿色
            _txtPort.Enabled = false; // 运行时不允许修改端口
            _cboMode.Enabled = false; // 运行时不允许切换模式
            _lblConnection.Text = "等待连接...";
            _lblConnection.ForeColor = Color.FromArgb(255, 152, 0);
            _prgVolume.Value = 0;
        }
        else
        {
            _btnStartStop.Text = "▶ 开始接收";
            _btnStartStop.BackColor = Color.FromArgb(76, 175, 80); // 绿色
            _lblStatus.Text = "未启动";
            _lblStatus.ForeColor = Color.Gray;
            // ADB 模式下端口固定不可编辑
            _txtPort.Enabled = _currentMode == TransportMode.UdpWifi;
            _cboMode.Enabled = true;
            _lblConnection.Text = "未连接";
            _lblConnection.ForeColor = Color.Gray;
            _prgVolume.Value = 0;
            _lblBuffer.Text = "--";
        }
    }

    // ========== 系统托盘 ==========

    /// <summary>
    /// 最小化到系统托盘
    /// </summary>
    private void MinimizeToTray()
    {
        WindowState = FormWindowState.Minimized;
        ShowInTaskbar = false;
        _notifyIcon.Visible = true;
        _notifyIcon.ShowBalloonTip(
            1000,
            "无线麦克风",
            "程序已最小化到系统托盘，双击图标可恢复窗口。",
            ToolTipIcon.Info);
    }

    /// <summary>
    /// 从系统托盘恢复窗口
    /// </summary>
    private void RestoreFromTray()
    {
        ShowInTaskbar = true;
        WindowState = FormWindowState.Normal;
        _notifyIcon.Visible = false;
        Activate(); // 置前显示
    }

    // ========== 工具方法 ==========

    /// <summary>
    /// 显示错误提示对话框
    /// </summary>
    private void ShowError(string message)
    {
        MessageBox.Show(this, message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
