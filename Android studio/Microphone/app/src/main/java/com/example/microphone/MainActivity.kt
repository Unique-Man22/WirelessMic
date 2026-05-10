package com.example.microphone

import android.Manifest
import android.content.ComponentName
import android.content.Context
import android.content.Intent
import android.content.ServiceConnection
import android.content.SharedPreferences
import android.content.pm.PackageManager
import android.net.wifi.WifiManager
import android.os.Build
import android.os.Bundle
import android.os.IBinder
import android.text.InputType
import android.widget.Button
import android.widget.EditText
import android.widget.LinearLayout
import android.widget.TextView
import android.widget.Toast
import androidx.activity.enableEdgeToEdge
import androidx.activity.result.contract.ActivityResultContracts
import androidx.appcompat.app.AppCompatActivity
import androidx.core.content.ContextCompat
import androidx.core.view.ViewCompat
import androidx.core.view.WindowInsetsCompat
import java.net.InetAddress

class MainActivity : AppCompatActivity() {

    companion object {
        private const val TAG = "MainActivity"
        private const val PREFS_NAME = "MicrophonePrefs"
        private const val KEY_TARGET_IP = "target_ip"
        private const val KEY_TARGET_PORT = "target_port"
    }

    // UI组件
    private lateinit var tvStatus: TextView
    private lateinit var tvCurrentMode: TextView
    private lateinit var tvLocalIp: TextView
    private lateinit var layoutWifiConfig: LinearLayout
    private lateinit var etTargetIp: EditText
    private lateinit var etTargetPort: EditText
    private lateinit var layoutAdbHint: LinearLayout
    private lateinit var tvAdbHint: TextView
    private lateinit var btnSwitchMode: Button
    private lateinit var btnStartStop: Button
    private lateinit var rootLayout: LinearLayout

    // 服务相关
    private var audioService: AudioService? = null
    private var isServiceBound = false
    private val serviceConnection = object : ServiceConnection {
        override fun onServiceConnected(name: ComponentName?, service: IBinder?) {
            val binder = service as AudioService.LocalBinder
            audioService = binder.getService()
            isServiceBound = true
            updateUIWithServiceState()
        }

        override fun onServiceDisconnected(name: ComponentName?) {
            audioService = null
            isServiceBound = false
        }
    }

    // 当前状态
    private var currentMode = AudioTransmissionMode.WIFI
    private var isTransmitting = false

    // 权限请求
    private val requestPermissionLauncher = registerForActivityResult(
        ActivityResultContracts.RequestMultiplePermissions()
    ) { permissions ->
        val allGranted = permissions.entries.all { it.value }
        if (allGranted) {
            Toast.makeText(this, "权限已获取", Toast.LENGTH_SHORT).show()
        } else {
            Toast.makeText(this, "需要录音和网络权限才能使用", Toast.LENGTH_LONG).show()
        }
    }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        setContentView(R.layout.activity_main)
        ViewCompat.setOnApplyWindowInsetsListener(findViewById(R.id.main)) { v, insets ->
            val systemBars = insets.getInsets(WindowInsetsCompat.Type.systemBars())
            v.setPadding(systemBars.left, systemBars.top, systemBars.right, systemBars.bottom)
            insets
        }

        initUI()
        checkAndRequestPermissions()
        updateLocalIp()
    }

    override fun onStart() {
        super.onStart()
        // 绑定服务
        val intent = Intent(this, AudioService::class.java)
        bindService(intent, serviceConnection, Context.BIND_AUTO_CREATE)
    }

    override fun onStop() {
        super.onStop()
        // 解绑服务
        if (isServiceBound) {
            unbindService(serviceConnection)
            isServiceBound = false
        }
    }

    override fun onDestroy() {
        super.onDestroy()
    }

    /**
     * 初始化UI
     */
    private fun initUI() {
        rootLayout = findViewById(R.id.main)
        tvStatus = findViewById(R.id.tvStatus)
        tvCurrentMode = findViewById(R.id.tvCurrentMode)
        tvLocalIp = findViewById(R.id.tvLocalIp)
        layoutWifiConfig = findViewById(R.id.layoutWifiConfig)
        etTargetIp = findViewById(R.id.etTargetIp)
        etTargetPort = findViewById(R.id.etTargetPort)
        layoutAdbHint = findViewById(R.id.layoutAdbHint)
        tvAdbHint = findViewById(R.id.tvAdbHint)
        btnSwitchMode = findViewById(R.id.btnSwitchMode)
        btnStartStop = findViewById(R.id.btnStartStop)

        // 从SharedPreferences读取保存的配置
        val prefs = getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE)
        val savedIp = prefs.getString(KEY_TARGET_IP, "192.168.1.100")
        val savedPort = prefs.getString(KEY_TARGET_PORT, "8888")
        etTargetIp.setText(savedIp)
        etTargetPort.setText(savedPort)

        // ADB模式提示
        tvAdbHint.text = """
            使用前请执行ADB端口转发命令：
            adb reverse tcp:8000 tcp:8000

            然后在电脑上运行TCP服务器监听8000端口
        """.trimIndent()

        // 模式切换按钮
        btnSwitchMode.setOnClickListener {
            switchMode()
        }

        // 开始/停止按钮
        btnStartStop.setOnClickListener {
            toggleTransmission()
        }

        // 初始UI状态
        updateModeUI()
        updateStatus("等待开始")
    }

    /**
     * 检查并申请权限
     */
    private fun checkAndRequestPermissions() {
        val permissionsToRequest = mutableListOf<String>()

        // 录音权限
        if (ContextCompat.checkSelfPermission(this, Manifest.permission.RECORD_AUDIO)
            != PackageManager.PERMISSION_GRANTED) {
            permissionsToRequest.add(Manifest.permission.RECORD_AUDIO)
        }

        // 申请权限
        if (permissionsToRequest.isNotEmpty()) {
            requestPermissionLauncher.launch(permissionsToRequest.toTypedArray())
        }
    }

    /**
     * 更新本机IP地址显示
     */
    private fun updateLocalIp() {
        try {
            val wifiManager = applicationContext.getSystemService(Context.WIFI_SERVICE) as WifiManager
            val wifiInfo = wifiManager.connectionInfo
            val ipAddress = wifiInfo.ipAddress

            if (ipAddress == 0) {
                tvLocalIp.text = "本机IP: 未连接WIFI"
                return
            }

            val ip = String.format(
                "%d.%d.%d.%d",
                ipAddress and 0xFF,
                (ipAddress shr 8) and 0xFF,
                (ipAddress shr 16) and 0xFF,
                (ipAddress shr 24) and 0xFF
            )
            tvLocalIp.text = "本机IP: $ip"
        } catch (e: Exception) {
            tvLocalIp.text = "本机IP: 无法获取"
        }
    }

    /**
     * 切换传输模式
     */
    private fun switchMode() {
        if (isTransmitting) {
            Toast.makeText(this, "请先停止传输再切换模式", Toast.LENGTH_SHORT).show()
            return
        }

        currentMode = if (currentMode == AudioTransmissionMode.WIFI) {
            AudioTransmissionMode.ADB
        } else {
            AudioTransmissionMode.WIFI
        }

        updateModeUI()
    }

    /**
     * 根据当前模式更新UI
     */
    private fun updateModeUI() {
        when (currentMode) {
            AudioTransmissionMode.WIFI -> {
                tvCurrentMode.text = "当前模式: WIFI (UDP)"
                layoutWifiConfig.visibility = android.view.View.VISIBLE
                layoutAdbHint.visibility = android.view.View.GONE
                etTargetPort.setText("8888")
                btnSwitchMode.text = "切换到ADB模式"
            }
            AudioTransmissionMode.ADB -> {
                tvCurrentMode.text = "当前模式: ADB (TCP)"
                layoutWifiConfig.visibility = android.view.View.GONE
                layoutAdbHint.visibility = android.view.View.VISIBLE
                btnSwitchMode.text = "切换到WIFI模式"
            }
        }
    }

    /**
     * 切换传输状态
     */
    private fun toggleTransmission() {
        // 检查权限
        if (ContextCompat.checkSelfPermission(this, Manifest.permission.RECORD_AUDIO)
            != PackageManager.PERMISSION_GRANTED) {
            checkAndRequestPermissions()
            return
        }

        if (isTransmitting) {
            stopTransmission()
        } else {
            startTransmission()
        }
    }

    /**
     * 开始传输
     */
    private fun startTransmission() {
        val targetIp = etTargetIp.text.toString().trim()
        val targetPort = etTargetPort.text.toString().toIntOrNull() ?: 8888

        if (currentMode == AudioTransmissionMode.WIFI && targetIp.isEmpty()) {
            Toast.makeText(this, "请输入目标IP地址", Toast.LENGTH_SHORT).show()
            return
        }

        // 保存配置到SharedPreferences
        val prefs = getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE)
        prefs.edit().apply {
            putString(KEY_TARGET_IP, targetIp)
            putString(KEY_TARGET_PORT, targetPort.toString())
            apply()
        }

        // 启动服务
        val intent = Intent(this, AudioService::class.java).apply {
            action = AudioService.ACTION_START_SERVICE
            putExtra(AudioService.EXTRA_TRANSMISSION_MODE, currentMode)
            putExtra(AudioService.EXTRA_TARGET_IP, targetIp)
            putExtra(AudioService.EXTRA_TARGET_PORT, targetPort)
        }

        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            startForegroundService(intent)
        } else {
            startService(intent)
        }

        isTransmitting = true
        updateUI()
        updateStatus("正在启动${if (currentMode == AudioTransmissionMode.WIFI) "WIFI" else "ADB"}传输...")
    }

    /**
     * 停止传输
     */
    private fun stopTransmission() {
        val intent = Intent(this, AudioService::class.java).apply {
            action = AudioService.ACTION_STOP_SERVICE
        }
        startService(intent)

        isTransmitting = false
        updateUI()
        updateStatus("已停止")
    }

    /**
     * 更新UI
     */
    private fun updateUI() {
        if (isTransmitting) {
            btnStartStop.text = "停止传输"
            btnSwitchMode.isEnabled = false
            etTargetIp.isEnabled = false
            etTargetPort.isEnabled = false
        } else {
            btnStartStop.text = "开始传输"
            btnSwitchMode.isEnabled = true
            etTargetIp.isEnabled = currentMode == AudioTransmissionMode.WIFI
            etTargetPort.isEnabled = currentMode == AudioTransmissionMode.WIFI
        }
    }

    /**
     * 根据服务状态更新UI
     */
    private fun updateUIWithServiceState() {
        audioService?.let { service ->
            currentMode = service.getCurrentMode()
            isTransmitting = service.isTransmitting()

            updateModeUI()
            updateUI()

            if (isTransmitting) {
                val (targetIp, targetPort) = service.getTargetConfig()
                etTargetIp.setText(targetIp)
                etTargetPort.setText(targetPort.toString())
                updateStatus("${if (currentMode == AudioTransmissionMode.WIFI) "WIFI" else "ADB"}模式: 正在传输")
            }
        }
    }

    /**
     * 更新状态显示
     */
    private fun updateStatus(status: String) {
        tvStatus.text = status
    }
}
