package com.example.microphone

/**
 * 音频传输模式枚举
 * 定义两种传输模式：WIFI（UDP）和 ADB（TCP）
 */
enum class AudioTransmissionMode {
    /**
     * WIFI模式：使用UDP协议在局域网内传输音频数据
     * 采样率：44100 Hz
     * 默认端口：8888
     */
    WIFI,

    /**
     * ADB模式：使用TCP协议通过ADB转发传输音频数据
     * 采样率：16000 Hz
     * 默认端口：8000
     */
    ADB
}
