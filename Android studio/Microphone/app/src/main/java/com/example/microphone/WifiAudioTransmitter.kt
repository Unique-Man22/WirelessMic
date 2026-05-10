package com.example.microphone

import android.media.AudioFormat
import android.media.AudioRecord
import android.media.MediaRecorder
import android.util.Log
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.GlobalScope
import kotlinx.coroutines.Job
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch
import kotlinx.coroutines.yield
import java.io.IOException
import java.net.DatagramPacket
import java.net.DatagramSocket
import java.net.InetAddress
import java.util.concurrent.ConcurrentLinkedQueue

/**
 * WIFI（UDP）音频传输器
 * 负责采集音频并通过UDP协议发送到目标电脑
 */
class WifiAudioTransmitter(
    private val targetIp: String,
    private val targetPort: Int = 8888,
    private val onStatusUpdate: (String) -> Unit,
    private val onError: (String) -> Unit
) {

    companion object {
        private const val TAG = "WifiAudioTransmitter"

        // 音频参数 - WIFI模式使用44100Hz采样率
        private const val SAMPLE_RATE = 44100
        private const val CHANNEL_CONFIG = AudioFormat.CHANNEL_IN_MONO
        private const val AUDIO_FORMAT = AudioFormat.ENCODING_PCM_16BIT
        private const val BUFFER_SIZE_MULTIPLIER = 2
    }

    // 音频录制对象
    private var audioRecord: AudioRecord? = null

    // UDP套接字
    private var udpSocket: DatagramSocket? = null

    // 状态控制
    @Volatile
    private var isTransmitting = false

    // 协程任务
    private var audioJob: Job? = null
    private var udpJob: Job? = null

    // 数据队列（用于缓冲音频数据）
    private val audioQueue = ConcurrentLinkedQueue<ByteArray>()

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

            Log.d(TAG, "WIFI音频录制器初始化成功，缓冲区大小: $actualBufferSize")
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
     * 初始化UDP套接字
     */
    private fun initUdpSocket(): Boolean {
        return try {
            udpSocket = DatagramSocket()
            Log.d(TAG, "UDP套接字初始化成功，目标: $targetIp:$targetPort")
            true
        } catch (e: Exception) {
            onError("UDP套接字初始化失败: ${e.message}")
            false
        }
    }

    /**
     * 开始音频传输
     */
    fun startTransmission() {
        if (isTransmitting) {
            Log.w(TAG, "WIFI音频传输已经在进行中")
            return
        }

        if (!initAudioRecord()) {
            return
        }

        if (!initUdpSocket()) {
            releaseResources()
            return
        }

        isTransmitting = true
        onStatusUpdate("WIFI模式: 正在启动...")

        // 启动UDP发送协程
        udpJob = GlobalScope.launch(Dispatchers.IO) {
            udpSendLoop()
        }

        // 启动音频采集协程
        audioJob = GlobalScope.launch(Dispatchers.IO) {
            audioCaptureLoop()
        }

        onStatusUpdate("WIFI模式: 音频传输中 → $targetIp:$targetPort")
    }

    /**
     * 音频采集循环
     */
    private suspend fun audioCaptureLoop() {
        val audioBuffer = ByteArray(bufferSize)
        val audioRecord = this.audioRecord ?: return

        try {
            audioRecord.startRecording()
            Log.d(TAG, "WIFI音频采集开始")

            while (isTransmitting) {
                yield()
                val bytesRead = audioRecord.read(audioBuffer, 0, bufferSize)
                if (bytesRead > 0) {
                    val dataCopy = ByteArray(bytesRead)
                    System.arraycopy(audioBuffer, 0, dataCopy, 0, bytesRead)
                    audioQueue.add(dataCopy)
                } else if (bytesRead < 0) {
                    Log.e(TAG, "音频读取错误: $bytesRead")
                    break
                }
            }
        } catch (e: Exception) {
            Log.e(TAG, "音频采集异常", e)
            onError("音频采集异常: ${e.message}")
        }
    }

    /**
     * UDP发送循环
     */
    private suspend fun udpSendLoop() {
        val socket = udpSocket ?: return
        val targetAddress = try {
            InetAddress.getByName(targetIp)
        } catch (e: Exception) {
            onError("无法解析目标IP地址: $targetIp")
            return
        }

        try {
            Log.d(TAG, "WIFI UDP发送开始")

            while (isTransmitting) {
                yield()
                val data = audioQueue.poll()
                if (data != null) {
                    val packet = DatagramPacket(data, data.size, targetAddress, targetPort)
                    socket.send(packet)
                } else {
                    delay(10) // 短暂等待，避免空转
                }
            }
        } catch (e: IOException) {
            Log.e(TAG, "UDP发送异常", e)
            onError("UDP发送异常: ${e.message}")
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
        onStatusUpdate("WIFI模式: 正在停止...")

        // 取消协程
        audioJob?.cancel()
        audioJob = null

        udpJob?.cancel()
        udpJob = null

        // 清空队列
        audioQueue.clear()

        // 释放资源
        releaseResources()

        onStatusUpdate("WIFI模式: 已停止")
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
            udpSocket?.close()
            udpSocket = null
        } catch (e: Exception) {
            Log.e(TAG, "关闭UDP套接字异常", e)
        }
    }

    /**
     * 检查是否正在传输
     */
    fun isTransmitting(): Boolean = isTransmitting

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
