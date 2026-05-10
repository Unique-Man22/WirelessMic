# WirelessMic 项目总结

## 项目简介

WirelessMic 是一套**无线麦克风系统**，由 Android 端（发射）和 Windows PC 端（接收）组成。可将 Android 手机变成高质量无线麦克风，音频通过 VB-CABLE 虚拟音频设备输出，供腾讯会议、Zoom 等会议软件使用。

---

## 传输模式

| 模式 | 协议 | 传输方式 | PC 端端口 | 采样率 |
|------|------|----------|-----------|--------|
| **WIFI** | UDP | 同一局域网无线传输 | 8888（可配置） | 44100 Hz |
| **ADB** | TCP | USB 调试桥有线传输 | 8000（固定） | 16000 Hz |

两种模式均为 16bit 单声道，缓冲时长 2 秒。

---

## PC 端（Windows 桌面应用）

- **技术栈**: C# / .NET 10.0 / Windows Forms / NAudio 1.10.0
- **虚拟音频**: 依赖 VB-CABLE 虚拟音频设备
- **核心模块**:
  - `UdpReceiver` — UDP 音频接收器（WIFI 模式）
  - `AdbTcpReceiver` — ADB TCP 接收器（USB 模式）
  - `AudioBuffer` — 线程安全环形缓冲区
  - `VirtualMic` — 虚拟麦克风输出，通过 NAudio WaveOutEvent 写入 VB-CABLE
  - `MainForm` — 主界面，含音量电平可视化、缓冲区状态监控、系统托盘
- **构建**: Visual Studio 2022 / `dotnet build` / `dotnet publish`
- **已知限制**: 仅 Windows、需手动安装 VB-CABLE、管理员权限（防火墙）、单声道、无加密

---

## Android 端（移动端应用）

- **技术栈**: Kotlin / Material Design / Android 8.0+ (API 26)
- **核心模块**:
  - `MainActivity` — 主界面，权限管理、模式切换
  - `AudioService` — 前台服务，管理音频传输生命周期
  - `WifiAudioTransmitter` — WIFI 模式传输器（UDP）
  - `AdbAudioTransmitter` — ADB 模式传输器（TCP）
- **构建**: Android Studio / Gradle 8.0+ / compileSdk 36
- **所需权限**: 录音 (RECORD_AUDIO)、网络 (INTERNET)、WiFi 状态 (ACCESS_WIFI_STATE)

---

## 使用流程

1. PC 端启动 WirelessMicPC，选择传输模式，点击"开始接收"
2. Android 端启动 Wireless Mic，输入 PC 的 IP 地址（WIFI）或自动连接（ADB）
3. 点击"开始传输"，允许录音权限
4. 在会议软件中选择 **CABLE Output (VB-Audio Virtual Cable)** 作为麦克风输入

---

## 开源协议

MIT License
