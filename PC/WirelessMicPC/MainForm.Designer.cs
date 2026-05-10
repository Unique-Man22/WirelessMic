namespace WirelessMicPC;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            // 释放所有资源
            StopAll();
            components?.Dispose();
            _notifyIcon?.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();

        // ========== 控件初始化 ==========
        _lblTitle = new Label();
        _lblLocalIPCaption = new Label();
        _lblLocalIP = new Label();
        _lblPortCaption = new Label();
        _txtPort = new TextBox();
        _btnStartStop = new Button();
        _lblStatusCaption = new Label();
        _lblStatus = new Label();
        _lblConnectionCaption = new Label();
        _lblConnection = new Label();
        _lblVolumeCaption = new Label();
        _prgVolume = new ProgressBar();
        _lblBufferCaption = new Label();
        _lblBuffer = new Label();
        _lblTip = new Label();

        // 系统托盘
        _notifyIcon = new NotifyIcon(components);
        _trayContextMenu = new ContextMenuStrip(components);
        _trayShow = new ToolStripMenuItem();
        _trayExit = new ToolStripMenuItem();

        // UI 刷新定时器
        _tmrUI = new System.Windows.Forms.Timer(components);

        SuspendLayout();

        // ========== _lblTitle ==========
        _lblTitle.AutoSize = true;
        _lblTitle.Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold);
        _lblTitle.ForeColor = Color.FromArgb(33, 150, 243);
        _lblTitle.Location = new Point(20, 15);
        _lblTitle.Text = "无线麦克风 PC 接收端";

        // ========== _lblLocalIPCaption ==========
        _lblLocalIPCaption.AutoSize = true;
        _lblLocalIPCaption.Font = new Font("Microsoft YaHei UI", 10F);
        _lblLocalIPCaption.ForeColor = Color.Gray;
        _lblLocalIPCaption.Location = new Point(20, 85);
        _lblLocalIPCaption.Text = "本机 IP 地址：";

        // ========== _lblLocalIP ==========
        _lblLocalIP.AutoSize = true;
        _lblLocalIP.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        _lblLocalIP.ForeColor = Color.FromArgb(50, 50, 50);
        _lblLocalIP.Location = new Point(130, 85);
        _lblLocalIP.Text = "获取中...";

        // ========== _lblPortCaption ==========
        _lblPortCaption.AutoSize = true;
        _lblPortCaption.Font = new Font("Microsoft YaHei UI", 10F);
        _lblPortCaption.ForeColor = Color.Gray;
        _lblPortCaption.Location = new Point(20, 115);
        _lblPortCaption.Text = "监听端口：";

        // ========== _txtPort ==========
        _txtPort.Font = new Font("Microsoft YaHei UI", 10F);
        _txtPort.Location = new Point(130, 112);
        _txtPort.Size = new Size(80, 25);
        _txtPort.Text = "8888";
        _txtPort.MaxLength = 5;

        // ========== _lblModeCaption ==========
        _lblModeCaption = new Label();
        _lblModeCaption.AutoSize = true;
        _lblModeCaption.Font = new Font("Microsoft YaHei UI", 10F);
        _lblModeCaption.ForeColor = Color.Gray;
        _lblModeCaption.Location = new Point(230, 55);
        _lblModeCaption.Text = "传输模式：";

        // ========== _cboMode ==========
        _cboMode = new ComboBox();
        _cboMode.Font = new Font("Microsoft YaHei UI", 10F);
        _cboMode.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboMode.Items.AddRange(new object[] { "UDP Wi-Fi", "ADB USB" });
        _cboMode.SelectedIndex = 0;
        _cboMode.Location = new Point(320, 52);
        _cboMode.Size = new Size(130, 25);
        _cboMode.SelectedIndexChanged += CboMode_SelectedIndexChanged;

        // ========== _btnStartStop ==========
        _btnStartStop.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
        _btnStartStop.BackColor = Color.FromArgb(76, 175, 80);
        _btnStartStop.ForeColor = Color.White;
        _btnStartStop.FlatStyle = FlatStyle.Flat;
        _btnStartStop.FlatAppearance.BorderSize = 0;
        _btnStartStop.Location = new Point(230, 108);
        _btnStartStop.Size = new Size(120, 35);
        _btnStartStop.Text = "▶ 开始接收";
        _btnStartStop.Cursor = Cursors.Hand;
        _btnStartStop.Click += BtnStartStop_Click;

        // ========== 分隔线 ==========
        var separator = new Label
        {
            BackColor = Color.FromArgb(220, 220, 220),
            Location = new Point(20, 155),
            Size = new Size(440, 1),
            Text = ""
        };

        // ========== _lblStatusCaption ==========
        _lblStatusCaption.AutoSize = true;
        _lblStatusCaption.Font = new Font("Microsoft YaHei UI", 10F);
        _lblStatusCaption.ForeColor = Color.Gray;
        _lblStatusCaption.Location = new Point(20, 170);
        _lblStatusCaption.Text = "运行状态：";

        // ========== _lblStatus ==========
        _lblStatus.AutoSize = true;
        _lblStatus.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        _lblStatus.ForeColor = Color.Gray;
        _lblStatus.Location = new Point(130, 170);
        _lblStatus.Text = "未启动";

        // ========== _lblConnectionCaption ==========
        _lblConnectionCaption.AutoSize = true;
        _lblConnectionCaption.Font = new Font("Microsoft YaHei UI", 10F);
        _lblConnectionCaption.ForeColor = Color.Gray;
        _lblConnectionCaption.Location = new Point(20, 200);
        _lblConnectionCaption.Text = "连接状态：";

        // ========== _lblConnection ==========
        _lblConnection.AutoSize = true;
        _lblConnection.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        _lblConnection.ForeColor = Color.Gray;
        _lblConnection.Location = new Point(130, 200);
        _lblConnection.Text = "未连接";

        // ========== _lblVolumeCaption ==========
        _lblVolumeCaption.AutoSize = true;
        _lblVolumeCaption.Font = new Font("Microsoft YaHei UI", 10F);
        _lblVolumeCaption.ForeColor = Color.Gray;
        _lblVolumeCaption.Location = new Point(20, 230);
        _lblVolumeCaption.Text = "音量电平：";

        // ========== _prgVolume ==========
        _prgVolume.Location = new Point(130, 228);
        _prgVolume.Size = new Size(280, 22);
        _prgVolume.Style = ProgressBarStyle.Continuous;
        _prgVolume.Minimum = 0;
        _prgVolume.Maximum = 100;

        // ========== _lblBufferCaption ==========
        _lblBufferCaption.AutoSize = true;
        _lblBufferCaption.Font = new Font("Microsoft YaHei UI", 10F);
        _lblBufferCaption.ForeColor = Color.Gray;
        _lblBufferCaption.Location = new Point(20, 260);
        _lblBufferCaption.Text = "缓冲状态：";

        // ========== _lblBuffer ==========
        _lblBuffer.AutoSize = true;
        _lblBuffer.Font = new Font("Microsoft YaHei UI", 9F);
        _lblBuffer.ForeColor = Color.FromArgb(100, 100, 100);
        _lblBuffer.Location = new Point(130, 261);
        _lblBuffer.Text = "--";

        // ========== _lblTip ==========
        _lblTip.Font = new Font("Microsoft YaHei UI", 8.5F);
        _lblTip.ForeColor = Color.FromArgb(150, 150, 150);
        _lblTip.Location = new Point(20, 295);
        _lblTip.Size = new Size(440, 40);
        _lblTip.Text = "提示：Android端连接后，需在微信/腾讯会议/OBS中选择「立体声混音」或本机默认播放设备作为麦克风输入源。最小化后将缩至系统托盘。";

        // ========== 系统托盘 ==========
        _trayShow.Text = "显示主窗口";
        _trayShow.Click += TrayShow_Click;

        _trayExit.Text = "退出程序";
        _trayExit.Click += TrayExit_Click;

        _trayContextMenu.Items.AddRange(new ToolStripItem[] { _trayShow, _trayExit });

        _notifyIcon.ContextMenuStrip = _trayContextMenu;
        _notifyIcon.Text = "无线麦克风 PC 接收端";
        _notifyIcon.Visible = false;
        _notifyIcon.DoubleClick += NotifyIcon_DoubleClick;

        // ========== _tmrUI ==========
        _tmrUI.Interval = 100; // 每 100ms 刷新一次 UI
        _tmrUI.Tick += TmrUI_Tick;

        // ========== 窗体属性 ==========
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(480, 340);
        Controls.Add(_lblTitle);
        Controls.Add(_lblLocalIPCaption);
        Controls.Add(_lblLocalIP);
        Controls.Add(_lblPortCaption);
        Controls.Add(_txtPort);
        Controls.Add(_lblModeCaption);
        Controls.Add(_cboMode);
        Controls.Add(_btnStartStop);
        Controls.Add(separator);
        Controls.Add(_lblStatusCaption);
        Controls.Add(_lblStatus);
        Controls.Add(_lblConnectionCaption);
        Controls.Add(_lblConnection);
        Controls.Add(_lblVolumeCaption);
        Controls.Add(_prgVolume);
        Controls.Add(_lblBufferCaption);
        Controls.Add(_lblBuffer);
        Controls.Add(_lblTip);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "无线麦克风 PC 接收端";
        FormClosing += MainForm_FormClosing;
        Resize += MainForm_Resize;
        Load += MainForm_Load;

        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    // ========== UI 控件声明 ==========
    private Label _lblTitle;
    private Label _lblLocalIPCaption;
    private Label _lblLocalIP;
    private Label _lblPortCaption;
    private TextBox _txtPort;
    private Button _btnStartStop;
    private Label _lblModeCaption;
    private ComboBox _cboMode;
    private Label _lblStatusCaption;
    private Label _lblStatus;
    private Label _lblConnectionCaption;
    private Label _lblConnection;
    private Label _lblVolumeCaption;
    private ProgressBar _prgVolume;
    private Label _lblBufferCaption;
    private Label _lblBuffer;
    private Label _lblTip;

    // 系统托盘组件
    private NotifyIcon _notifyIcon;
    private ContextMenuStrip _trayContextMenu;
    private ToolStripMenuItem _trayShow;
    private ToolStripMenuItem _trayExit;

    // UI 定时器
    private System.Windows.Forms.Timer _tmrUI;
}
