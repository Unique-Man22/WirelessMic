# Wireless Mic - 无线麦克风

> 一款简单易用的 Android 无线麦克风应用，支持 WIFI 和 ADB 两种传输模式。

## 项目简介

Wireless Mic 是一款开源的 Android 无线麦克风应用，可将您的 Android 设备变成高质量的无线麦克风。
它支持通过 WIFI 网络或 ADB 调试桥将手机采集的音频实时传输到电脑或其他接收端。
适用于直播、远程会议、语音录制等多种场景。

### 核心亮点

- 双模式支持：WIFI (UDP) 和 ADB (TCP)，灵活应对不同网络环境
- 低延迟传输，优化的音频采集和传输算法
- 简单直观的用户界面，一键启动
- 支持后台运行（前台服务）
- 采用标准音频参数，保证音质

## 功能特性

### 核心功能

- 实时音频采集与传输
- WIFI 模式（UDP 协议）：同一局域网内高速传输
- ADB 模式（TCP 协议）：通过 USB 调试桥稳定传输
- 后台持续运行（前台服务）
- 本地 IP 地址显示
- 目标地址与端口配置
- 配置自动保存
- 实时传输状态显示
- 系统通知栏状态提示

### 技术特色

- 采用 Kotlin 语言开发，代码简洁高效
- Material Design 界面设计
- 支持 Android 8.0+ (API 26)
- 前台服务确保应用稳定性
- 动态权限申请机制

## 环境依赖

### 开发环境

- 操作系统：Windows / macOS / Linux
- Android Studio：最新稳定版（推荐 Hedgehog 或更高版本）
- JDK：JDK 11 或更高版本
- Gradle：8.0+
- Android SDK：
  - compileSdk：36
  - minSdk：26 (Android 8.0)
  - targetSdk：36

### 运行环境

- Android 设备：Android 8.0 (API 26) 及以上
- 所需权限：
  - 录音权限 (RECORD_AUDIO)
  - 网络权限 (INTERNET)
  - WiFi 状态权限 (ACCESS_WIFI_STATE)

## 安装部署

### 方法一：直接安装 APK

1. 下载 `app/release/app-release.apk` 文件
2. 在 Android 设备上启用「未知来源」安装
3. 点击 APK 文件进行安装

### 方法二：从源码构建

#### 1. 克隆仓库

```bash
git clone https://github.com/Unique-Man22/WirelessMic.git
cd "WirelessMic/Android studio/Microphone"
```

#### 2. 打开项目

1. 启动 Android Studio
2. 选择「Open an Existing Project」
3. 选择项目根目录
4. 等待 Gradle 同步完成

#### 3. 构建项目

```bash
# 使用 Gradle Wrapper 构建
./gradlew build

# 或在 Android Studio 中点击 Build -> Make Project
```

#### 4. 安装到设备

```bash
# 连接设备后安装
./gradlew installDebug

# 或在 Android Studio 中点击 Run 按钮
```

## 使用教程

### WIFI 模式使用步骤

1. 确保设备在同一局域网
   - 将 Android 设备和接收端电脑连接到同一 WiFi 网络

2. 配置接收端
   - 在电脑上运行 UDP 音频接收程序，监听指定端口（默认 8888）

3. 配置应用
   - 打开 Wireless Mic 应用
   - 确认当前模式为「WIFI (UDP)」
   - 在「目标 IP 地址」中输入电脑的局域网 IP
   - 在「目标端口」中输入接收端监听的端口（默认 8888）

4. 开始传输
   - 点击「开始传输」按钮
   - 允许录音权限
   - 观察状态栏显示「正在传输」

5. 停止传输
   - 点击「停止传输」按钮

### ADB 模式使用步骤

1. 启用 USB 调试
   - 在 Android 设备上进入 设置 -> 开发者选项
   - 启用「USB 调试」

2. 连接设备
   - 使用 USB 数据线连接 Android 设备和电脑

3. 配置 ADB 端口转发
   ```bash
   # 在电脑终端执行
   adb forward tcp:8000 tcp:8000
   ```

4. 配置接收端
   - 在电脑上运行 TCP 音频接收程序，监听 localhost:8000

5. 切换模式并开始
   - 在应用中点击「切换到 ADB 模式」
   - 点击「开始传输」

### 关键参数说明

| 参数 | 说明 | 默认值 |
|------|------|--------|
| 目标 IP 地址 | 接收端 IP 地址（仅 WIFI 模式） | 192.168.1.100 |
| 目标端口 | 接收端监听端口（仅 WIFI 模式） | 8888 |
| ADB 端口 | ADB 转发的本地端口 | 8000 |

## 目录结构

```
Microphone/
├── app/                              # 应用主模块
│   ├── src/
│   │   ├── main/
│   │   │   ├── java/com/example/microphone/    # Kotlin 源代码
│   │   │   │   ├── MainActivity.kt            # 主界面
│   │   │   │   ├── AudioService.kt            # 音频传输前台服务
│   │   │   │   ├── WifiAudioTransmitter.kt    # WIFI 模式传输器
│   │   │   │   ├── AdbAudioTransmitter.kt     # ADB 模式传输器
│   │   │   │   └── AudioTransmissionMode.kt   # 传输模式枚举
│   │   │   ├── res/                          # 资源文件
│   │   │   │   ├── layout/                   # 布局文件
│   │   │   │   ├── values/                   # 字符串、颜色、主题
│   │   │   │   └── mipmap-*/                 # 应用图标
│   │   │   └── AndroidManifest.xml           # 应用清单
│   │   ├── androidTest/                      # Android 仪器测试
│   │   └── test/                             # 单元测试
│   ├── build.gradle.kts                      # 应用级构建配置
│   └── release/                              # Release APK 输出目录
├── gradle/                           # Gradle 配置
│   └── wrapper/
├── build.gradle.kts                  # 项目级构建配置
├── settings.gradle.kts               # Gradle 设置
├── gradle.properties                 # Gradle 属性
├── gradlew / gradlew.bat             # Gradle Wrapper 脚本
├── README.md                         # 英文项目文档
└── README-CH.md                      # 中文项目文档（本文件）
```

### 核心文件说明

- MainActivity.kt：应用主界面，负责用户交互、权限管理、模式切换
- AudioService.kt：前台服务，管理音频传输生命周期，提供通知栏状态
- WifiAudioTransmitter.kt：WIFI 模式实现，使用 UDP 协议传输音频
- AdbAudioTransmitter.kt：ADB 模式实现，使用 TCP 协议传输音频
- AudioTransmissionMode.kt：定义传输模式枚举（WIFI/ADB）

## 常见问题 FAQ

### Q1：应用无法获取录音权限？

A：请确保：
1. 在系统设置中手动授予录音权限
2. 检查是否有其他应用正在使用麦克风
3. 重启应用并重试

### Q2：WIFI 模式无法连接？

A：请检查：
1. 手机和电脑是否在同一局域网？
2. 电脑防火墙是否拦截了 UDP 端口？
3. IP 地址和端口配置是否正确？
4. 接收端程序是否已启动并监听？

### Q3：ADB 模式没有声音？

A：请确认：
1. USB 调试已正确启用
2. 已执行 `adb forward tcp:8000 tcp:8000`
3. 接收端正在监听 localhost:8000
4. USB 连接稳定

### Q4：应用在后台停止传输？

A：这是正常现象，应用使用前台服务保证后台运行。请确保：
1. 通知栏显示「麦克风」服务通知
2. 没有强制停止应用
3. 系统电池优化没有限制该应用

### Q5：音频延迟过高？

A：建议：
1. 使用 WIFI 5GHz 频段代替 2.4GHz
2. 减少网络中其他设备的干扰
3. 尝试使用 ADB 模式获得更稳定的传输

## 开源协议

本项目采用 **MIT 协议** 开源。

```
MIT License

Copyright (c) <year> <copyright holder>

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## 贡献指南

欢迎参与 Wireless Mic 项目的贡献！

### 如何贡献

1. 提交 Issue
   - 发现 Bug 或有新功能建议？请提交 Issue 并详细描述
   - 请在 Issue 中包含复现步骤、预期行为、实际行为

2. 提交 Pull Request
   - Fork 本仓库
   - 创建您的特性分支（git checkout -b feature/AmazingFeature）
   - 提交您的更改（git commit -m "Add some AmazingFeature"）
   - 推送到分支（git push origin feature/AmazingFeature）
   - 开启一个 Pull Request

### 开发规范

- 遵循 Kotlin 官方代码风格
- 提交信息使用清晰的描述
- 在相关 Issue 中讨论后再进行更改
- 确保代码经过充分测试

### 开发计划

- 支持更多音频采样率和编码格式
- 添加音频增益调节功能
- 支持多设备同时连接
- 添加降噪功能
- 提供接收端示例代码

---

**如果这个项目对您有帮助，请给个 Star！**
