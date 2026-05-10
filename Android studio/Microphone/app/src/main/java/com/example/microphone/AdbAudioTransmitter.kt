package com.example.microphone

import android.media.AudioFormat
import android.media.AudioRecord
import android.media.MediaRecorder
import android.util.Log
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.GlobalScope
import kotlinx.coroutines.Job
import kotlinx.coroutines.delay
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import java.io.IOException
import java.io.OutputStream
import java.net.ConnectException
import java.net.Socket

/**
 * ADB（TCP）音频传输器
 * 负责采集音频并通过TCP协议（ADB转发）发送到电脑
 */
class AdbAudioTransmitter(
    private val serverHost: String = "127.0.0.1",
    private val serverPort: Int = 8000,
    private val onStatusUpdate: (String) -> Unit,
    private val onError: (String) -> Unit
) {

    companion object {
        private const val TAG = "AdbAudioTransmitter"

        // 音频参数 - ADB模式使用16000Hz采样率
        private const val SAMPLE_RATE = 16000
        private const val CHANNEL_CONFIG = AudioFormat.CHANNEL_IN_MONO
        private const val AUDIO_FORMAT = AudioFormat.ENCODING_PCM_16BIT
        private const val BUFFER_SIZE_MULTIPLIER = 2

        // 重连配置
        private const val RECONNECT_INTERVAL_MS = 2000L
        private const val MAX_RECONNECT_ATTEMPTS = 10
    }

    // 音频录制对象
    private var audioRecord: AudioRecord? = null

    // Socket连接
    private var socket: Socket? = null
    private var outputStream: OutputStream? = null

    // 状态控制
    @Volatile
    private var isTransmitting = false
    @Volatile
    private var isConnected = false

    // 协程任务
    private var audioJob: Job? = null
    private var connectJob: Job? = null

    // 缓冲区大小
    private var bufferSize = 0

    /**
     * 初始化音频录制器
     */
    private fun initAudioRecord(): Boolean {
        return try {
            bufferSize = AudioRecord.getMinBufferSize(SAMPLE_RATE, CHANNEL_CONFIG, AUDIO_FORMAT)
            if (bufferSize == AudioRecord.ERROR || bufferSize == AudioRecord.ERROR_BAD_VALUE) {
                onError("无法获取有效的缓冲区大小")
                return false
            }

            val actualBufferSize = bufferSize * BUFFER_SIZE_MULTIPLIER
            audioRecord = AudioRecord(
                MediaRecorder.AudioSource.MIC,
                SAMPLE_RATE,
                CHANNEL_CONFIG,
                AUDIO_FORMAT,
                actualBufferSize
            )

            if (audioRecord?.state != AudioRecord.STATE_INITIALIZED) {
                onError("音频录制器初始化失败")
                return false
            }

            Log.d(TAG, "ADB音频录制器初始化成功，缓冲区大小: $actualBufferSize")
            true
        } catch (e: SecurityException) {
            onError("麦克风权限被拒绝: ${e.message}")
            false
        } catch (e: Exception) {
            onError("音频录制器初始化异常: ${e.message}")
            false
        }
    }

    /**
     * 开始音频传输
     */
    fun startTransmission() {
        if (isTransmitting) {
            Log.w(TAG, "ADB音频传输已经在进行中")
            return
        }

        if (!initAudioRecord()) {
            return
        }

        isTransmitting = true
        onStatusUpdate("ADB模式: 正在连接服务器...")

        // 启动连接和音频采集
        connectAndStartStreaming()
    }

    /**
     * 连接服务器并开始音频流传输
     */
    private fun connectAndStartStreaming() {
        connectJob = GlobalScope.launch(Dispatchers.IO) {
            var reconnectAttempts = 0

            while (isTransmitting && reconnectAttempts < MAX_RECONNECT_ATTEMPTS) {
                ensureActive()
                try {
                    // 创建Socket连接（通过ADB转发连接到电脑）
                    socket = Socket(serverHost, serverPort).apply {
                        tcpNoDelay = true // 禁用Nagle算法，降低延迟
                    }
                    outputStream = socket?.getOutputStream()

                    isConnected = true
                    onStatusUpdate("ADB模式: 已连接到服务器")

                    // 连接成功，启动音频采集
                    withContext(Dispatchers.Main) {
                        startAudioRecording()
                    }

                    // 连接保持，直到断开
                    break

                } catch (e: ConnectException) {
                    // 连接失败，等待重连
                    reconnectAttempts++
                    onStatusUpdate("ADB模式: 连接失败 ($reconnectAttempts/$MAX_RECONNECT_ATTEMPTS)，${RECONNECT_INTERVAL_MS/1000}秒后重试...")
                    delay(RECONNECT_INTERVAL_MS)

                } catch (e: IOException) {
                    // IO异常，等待重连
                    reconnectAttempts++
                    onStatusUpdate("ADB模式: 连接异常 ($reconnectAttempts/$MAX_RECONNECT_ATTEMPTS)，${RECONNECT_INTERVAL_MS/1000}秒后重试...")
                    delay(RECONNECT_INTERVAL_MS)
                }
            }

            // 达到最大重连次数
            if (reconnectAttempts >= MAX_RECONNECT_ATTEMPTS && isTransmitting) {
                withContext(Dispatchers.Main) {
                    onStatusUpdate("ADB模式: 连接失败，请检查ADB设置")
                    stopTransmission()
                }
            }
        }
    }

    /**
     * 开始音频录制
     */
    private fun startAudioRecording() {
        val audioRecord = this.audioRecord ?: return
        val outputStream = this.outputStream ?: return

        audioJob = GlobalScope.launch(Dispatchers.IO) {
            val buffer = ByteArray(bufferSize)

            try {
                audioRecord.startRecording()
                onStatusUpdate("ADB模式: 音频传输中 → $serverHost:$serverPort")
                Log.d(TAG, "ADB音频采集开始")

                while (isTransmitting && isConnected) {
                    ensureActive()
                    val bytesRead = audioRecord.read(buffer, 0, buffer.size)
                    if (bytesRead > 0) {
                        try {
                            outputStream.write(buffer, 0, bytesRead)
                            outputStream.flush()
                        } catch (e: IOException) {
                            Log.e(TAG, "发送音频数据失败", e)
                            isConnected = false
                            break
                        }
                    }
                }
            } catch (e: Exception) {
                Log.e(TAG, "音频录制异常", e)
                onError("音频录制异常: ${e.message}")
            }
        }
    }

    /**
     * 停止音频传输
     */
    fun stopTransmission() {
        if (!isTransmitting) {
            return
        }

        isTransmitting = false
        isConnected = false
        onStatusUpdate("ADB模式: 正在停止...")

        // 取消协程
        audioJob?.cancel()
        audioJob = null

        connectJob?.cancel()
        connectJob = null

        // 释放资源
        releaseResources()

        onStatusUpdate("ADB模式: 已停止")
    }

    /**
     * 释放资源
     */
    private fun releaseResources() {
        try {
            audioRecord?.let {
                if (it.state == AudioRecord.STATE_INITIALIZED) {
                    it.stop()
                }
                it.release()
            }
            audioRecord = null
        } catch (e: Exception) {
            Log.e(TAG, "释放音频录制器异常", e)
        }

        try {
            outputStream?.close()
            socket?.close()
        } catch (e: IOException) {
            Log.e(TAG, "关闭Socket异常", e)
        } finally {
            outputStream = null
            socket = null
        }
    }

    /**
     * 检查是否正在传输
     */
    fun isTransmitting(): Boolean = isTransmitting

    /**
     * 检查是否已连接
     */
    fun isConnected(): Boolean = isConnected

    /**
     * 获取音频参数信息
     */
    fun getAudioInfo(): String {
        return """
            采样率: $SAMPLE_RATE Hz
            声道: 单声道
            格式: PCM 16bit
            缓冲区大小: $bufferSize 字节
        """.trimIndent()
    }
}
