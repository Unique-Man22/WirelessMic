package com.example.microphone

import android.app.Notification
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.app.Service
import android.content.Context
import android.content.Intent
import android.os.Binder
import android.os.Build
import android.os.IBinder
import android.util.Log

/**
 * 音频传输前台服务
 * 负责管理两种音频传输模式（WIFI和ADB）的生命周期
 */
class AudioService : Service() {

    companion object {
        private const val TAG = "AudioService"
        private const val NOTIFICATION_ID = 1001
        private const val CHANNEL_ID = "audio_transmission_channel"
        private const val CHANNEL_NAME = "音频传输服务"

        // 服务运行状态标志
        @Volatile
        var isServiceRunning = false
            private set

        // Intent动作
        const val ACTION_START_SERVICE = "com.example.microphone.START_SERVICE"
        const val ACTION_STOP_SERVICE = "com.example.microphone.STOP_SERVICE"

        // Intent Extra键
        const val EXTRA_TRANSMISSION_MODE = "transmission_mode"
        const val EXTRA_TARGET_IP = "target_ip"
        const val EXTRA_TARGET_PORT = "target_port"
    }

    // 当前传输模式
    private var currentMode: AudioTransmissionMode = AudioTransmissionMode.WIFI

    // WIFI传输器
    private var wifiTransmitter: WifiAudioTransmitter? = null

    // ADB传输器
    private var adbTransmitter: AdbAudioTransmitter? = null

    // 服务绑定器
    private val binder = LocalBinder()

    // 目标配置
    private var targetIp = "192.168.1.100"
    private var targetPort = 8888

    /**
     * 本地绑定器，用于Activity与服务通信
     */
    inner class LocalBinder : Binder() {
        fun getService(): AudioService = this@AudioService
    }

    override fun onCreate() {
        super.onCreate()
        Log.d(TAG, "音频传输服务创建")
        createNotificationChannel()
    }

    override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int {
        Log.d(TAG, "音频传输服务启动命令")

        when (intent?.action) {
            ACTION_START_SERVICE -> {
                // 获取传输模式
                val mode = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
                    intent.getSerializableExtra(EXTRA_TRANSMISSION_MODE, AudioTransmissionMode::class.java)
                } else {
                    @Suppress("DEPRECATION")
                    intent.getSerializableExtra(EXTRA_TRANSMISSION_MODE) as? AudioTransmissionMode
                } ?: AudioTransmissionMode.WIFI

                currentMode = mode

                // 获取目标配置
                targetIp = intent.getStringExtra(EXTRA_TARGET_IP) ?: "192.168.1.100"
                targetPort = intent.getIntExtra(EXTRA_TARGET_PORT, if (mode == AudioTransmissionMode.WIFI) 8888 else 8000)

                // 启动前台服务
                startForeground(NOTIFICATION_ID, createNotification())

                // 启动音频传输
                startAudioTransmission(mode)

                isServiceRunning = true
            }
            ACTION_STOP_SERVICE -> {
                stopAudioTransmission()
                stopSelf()
            }
        }

        return START_STICKY
    }

    override fun onBind(intent: Intent?): IBinder {
        return binder
    }

    override fun onDestroy() {
        Log.d(TAG, "音频传输服务销毁")
        stopAudioTransmission()
        isServiceRunning = false
        super.onDestroy()
    }

    /**
     * 创建通知渠道（Android 8.0+）
     */
    private fun createNotificationChannel() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            val channel = NotificationChannel(
                CHANNEL_ID,
                CHANNEL_NAME,
                NotificationManager.IMPORTANCE_LOW
            ).apply {
                description = "音频传输服务正在运行"
                setSound(null, null)
                lockscreenVisibility = Notification.VISIBILITY_PUBLIC
            }

            val notificationManager = getSystemService(Context.NOTIFICATION_SERVICE) as NotificationManager
            notificationManager.createNotificationChannel(channel)
        }
    }

    /**
     * 创建前台服务通知
     */
    private fun createNotification(): Notification {
        val intent = Intent(this, MainActivity::class.java).apply {
            flags = Intent.FLAG_ACTIVITY_SINGLE_TOP or Intent.FLAG_ACTIVITY_CLEAR_TOP
        }

        val pendingIntent = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) {
            PendingIntent.getActivity(
                this,
                0,
                intent,
                PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_MUTABLE
            )
        } else {
            PendingIntent.getActivity(
                this,
                0,
                intent,
                PendingIntent.FLAG_UPDATE_CURRENT
            )
        }

        val modeText = if (currentMode == AudioTransmissionMode.WIFI) "WIFI" else "ADB"
        val targetText = if (currentMode == AudioTransmissionMode.WIFI) {
            "$targetIp:$targetPort"
        } else {
            "127.0.0.1:8000 (ADB)"
        }

        return Notification.Builder(this, CHANNEL_ID)
            .setContentTitle("麦克风")
            .setContentText("$modeText 模式: 音频传输中 → $targetText")
            .setSmallIcon(android.R.drawable.ic_btn_speak_now)
            .setContentIntent(pendingIntent)
            .setPriority(Notification.PRIORITY_LOW)
            .setOngoing(true)
            .setAutoCancel(false)
            .build()
    }

    /**
     * 更新通知
     */
    private fun updateNotification(statusText: String) {
        val notificationManager = getSystemService(Context.NOTIFICATION_SERVICE) as NotificationManager
        val notification = createNotification()
        notificationManager.notify(NOTIFICATION_ID, notification)
    }

    /**
     * 启动音频传输
     */
    private fun startAudioTransmission(mode: AudioTransmissionMode) {
        Log.d(TAG, "启动音频传输，模式: $mode")

        // 先停止当前的传输
        stopCurrentTransmission()

        when (mode) {
            AudioTransmissionMode.WIFI -> {
                wifiTransmitter = WifiAudioTransmitter(
                    targetIp = targetIp,
                    targetPort = targetPort,
                    onStatusUpdate = { status ->
                        Log.d(TAG, "WIFI状态更新: $status")
                        updateNotification(status)
                    },
                    onError = { error ->
                        Log.e(TAG, "WIFI错误: $error")
                    }
                )
                wifiTransmitter?.startTransmission()
            }
            AudioTransmissionMode.ADB -> {
                adbTransmitter = AdbAudioTransmitter(
                    serverHost = "127.0.0.1",
                    serverPort = 8000,
                    onStatusUpdate = { status ->
                        Log.d(TAG, "ADB状态更新: $status")
                        updateNotification(status)
                    },
                    onError = { error ->
                        Log.e(TAG, "ADB错误: $error")
                    }
                )
                adbTransmitter?.startTransmission()
            }
        }
    }

    /**
     * 停止当前的传输
     */
    private fun stopCurrentTransmission() {
        wifiTransmitter?.stopTransmission()
        wifiTransmitter = null

        adbTransmitter?.stopTransmission()
        adbTransmitter = null
    }

    /**
     * 停止音频传输
     */
    private fun stopAudioTransmission() {
        Log.d(TAG, "停止音频传输")
        stopCurrentTransmission()
    }

    /**
     * 切换传输模式
     */
    fun switchTransmissionMode(mode: AudioTransmissionMode, newTargetIp: String? = null, newTargetPort: Int? = null) {
        Log.d(TAG, "切换传输模式: $currentMode → $mode")

        if (newTargetIp != null) {
            targetIp = newTargetIp
        }
        if (newTargetPort != null) {
            targetPort = newTargetPort
        }

        currentMode = mode
        startAudioTransmission(mode)
        updateNotification("")
    }

    /**
     * 获取当前传输模式
     */
    fun getCurrentMode(): AudioTransmissionMode = currentMode

    /**
     * 检查是否正在传输
     */
    fun isTransmitting(): Boolean {
        return when (currentMode) {
            AudioTransmissionMode.WIFI -> wifiTransmitter?.isTransmitting() ?: false
            AudioTransmissionMode.ADB -> adbTransmitter?.isTransmitting() ?: false
        }
    }

    /**
     * 获取音频信息
     */
    fun getAudioInfo(): String {
        return when (currentMode) {
            AudioTransmissionMode.WIFI -> wifiTransmitter?.getAudioInfo() ?: "未启动"
            AudioTransmissionMode.ADB -> adbTransmitter?.getAudioInfo() ?: "未启动"
        }
    }

    /**
     * 获取目标配置
     */
    fun getTargetConfig(): Pair<String, Int> = Pair(targetIp, targetPort)
}
