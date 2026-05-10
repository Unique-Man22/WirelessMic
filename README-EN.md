# WirelessMic Project Summary

## Project Overview

WirelessMic is a **wireless microphone system** consisting of an Android app (transmitter) and a Windows PC app (receiver). It turns your Android device into a high-quality wireless microphone, with audio output through the VB-CABLE virtual audio device for use with conferencing software such as Tencent Meeting, Zoom, and others.

---

## Transmission Modes

| Mode | Protocol | Transport | PC Port | Sample Rate |
|------|----------|-----------|---------|-------------|
| **WIFI** | UDP | Wireless over LAN | 8888 (configurable) | 44100 Hz |
| **ADB** | TCP | Wired via USB debug bridge | 8000 (fixed) | 16000 Hz |

Both modes use 16-bit mono audio with a 2-second buffer.

---

## PC App (Windows Desktop)

- **Tech Stack**: C# / .NET 10.0 / Windows Forms / NAudio 1.10.0
- **Virtual Audio**: Requires VB-CABLE virtual audio device
- **Core Modules**:
  - `UdpReceiver` — UDP audio receiver (WIFI mode)
  - `AdbTcpReceiver` — ADB TCP receiver (USB mode)
  - `AudioBuffer` — Thread-safe ring buffer
  - `VirtualMic` — Virtual microphone output, writes to VB-CABLE via NAudio WaveOutEvent
  - `MainForm` — Main UI with volume level visualization, buffer status monitoring, and system tray
- **Build**: Visual Studio 2022 / `dotnet build` / `dotnet publish`
- **Known Limitations**: Windows only, requires manual VB-CABLE installation, admin privileges (firewall), mono only, no encryption

---

## Android App (Mobile)

- **Tech Stack**: Kotlin / Material Design / Android 8.0+ (API 26)
- **Core Modules**:
  - `MainActivity` — Main UI, permission management, mode switching
  - `AudioService` — Foreground service managing audio transmission lifecycle
  - `WifiAudioTransmitter` — WIFI mode transmitter (UDP)
  - `AdbAudioTransmitter` — ADB mode transmitter (TCP)
- **Build**: Android Studio / Gradle 8.0+ / compileSdk 36
- **Required Permissions**: RECORD_AUDIO, INTERNET, ACCESS_WIFI_STATE

---

## Usage

1. Launch WirelessMicPC on your PC, select a transmission mode, and click "Start Receiving"
2. Launch Wireless Mic on your Android device, enter the PC's IP address (WIFI) or connect automatically (ADB)
3. Tap "Start Transmission" and grant microphone permission
4. Select **CABLE Output (VB-Audio Virtual Cable)** as the microphone input in your conferencing software

---

## License

MIT License
