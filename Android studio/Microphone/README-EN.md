# Wireless Mic - Wireless Microphone

> An easy-to-use Android wireless microphone app supporting WIFI and ADB transmission modes.

## Project Overview

Wireless Mic is an open-source Android wireless microphone application that turns your Android device into a high-quality wireless microphone.
It supports real-time audio transmission from your phone to a computer or other receiver via WIFI network or ADB debugging bridge.
Suitable for live streaming, remote meetings, voice recording, and more.

### Key Features

- Dual mode support: WIFI (UDP) and ADB (TCP) for different network environments
- Low latency transmission with optimized audio capture and transmission algorithms
- Simple and intuitive user interface with one-click start
- Background operation with foreground service support
- High-quality audio with standard audio parameters

## Functional Features

### Core Functions

- Real-time audio capture and transmission
- WIFI mode (UDP protocol): High-speed transmission in the same local network
- ADB mode (TCP protocol): Stable transmission via USB debugging bridge
- Continuous background operation (foreground service)
- Local IP address display
- Target address and port configuration
- Automatic configuration saving
- Real-time transmission status display
- System notification bar status indicators

### Technical Highlights

- Developed in Kotlin for concise and efficient code
- Material Design UI
- Supports Android 8.0+ (API 26)
- Foreground service ensures application stability
- Dynamic permission request mechanism

## Environment Requirements

### Development Environment

- OS: Windows / macOS / Linux
- Android Studio: Latest stable version (Hedgehog or higher recommended)
- JDK: JDK 11 or higher
- Gradle: 8.0+
- Android SDK:
  - compileSdk: 36
  - minSdk: 26 (Android 8.0)
  - targetSdk: 36

### Runtime Environment

- Android Device: Android 8.0 (API 26) and above
- Required Permissions:
  - Record Audio (RECORD_AUDIO)
  - Internet (INTERNET)
  - WiFi State (ACCESS_WIFI_STATE)

## Installation

### Method 1: Direct APK Installation

1. Download the `app/release/app-release.apk` file
2. Enable "Unknown Sources" installation on your Android device
3. Click the APK file to install

### Method 2: Build from Source

#### 1. Clone the Repository

```bash
git clone https://github.com/Unique-Man22/WirelessMic.git
cd "WirelessMic/Android studio/Microphone"
```

#### 2. Open the Project

1. Launch Android Studio
2. Select "Open an Existing Project"
3. Select the project root directory
4. Wait for Gradle sync to complete

#### 3. Build the Project

```bash
# Build using Gradle Wrapper
./gradlew build

# Or click Build -> Make Project in Android Studio
```

#### 4. Install to Device

```bash
# Install after connecting device
./gradlew installDebug

# Or click Run button in Android Studio
```

## Usage Guide

### WIFI Mode Usage Steps

1. Ensure devices are on the same local network
   - Connect Android device and receiver computer to the same WiFi network

2. Configure receiver
   - Run a UDP audio receiver program on your computer, listening on specified port (default 8888)

3. Configure the app
   - Open Wireless Mic app
   - Confirm current mode is "WIFI (UDP)"
   - Enter computer's local IP in "Target IP Address"
   - Enter receiver listening port in "Target Port" (default 8888)

4. Start transmission
   - Click "Start Transmission" button
   - Allow recording permission
   - Watch status bar display "Transmitting"

5. Stop transmission
   - Click "Stop Transmission" button

### ADB Mode Usage Steps

1. Enable USB Debugging
   - On Android device, go to Settings -> Developer Options
   - Enable "USB Debugging"

2. Connect device
   - Use USB data cable to connect Android device and computer

3. Configure ADB port forwarding
   ```bash
   # Execute in computer terminal
   adb forward tcp:8000 tcp:8000
   ```

4. Configure receiver
   - Run a TCP audio receiver program on your computer, listening on localhost:8000

5. Switch mode and start
   - In the app, click "Switch to ADB Mode"
   - Click "Start Transmission"

### Key Parameters

| Parameter | Description | Default Value |
|-----------|-------------|---------------|
| Target IP Address | Receiver IP address (WIFI mode only) | 192.168.1.100 |
| Target Port | Receiver listening port (WIFI mode only) | 8888 |
| ADB Port | ADB forwarded local port | 8000 |

## Directory Structure

```
Microphone/
├── app/                              # Main application module
│   ├── src/
│   │   ├── main/
│   │   │   ├── java/com/example/microphone/    # Kotlin source code
│   │   │   │   ├── MainActivity.kt            # Main UI
│   │   │   │   ├── AudioService.kt            # Audio transmission foreground service
│   │   │   │   ├── WifiAudioTransmitter.kt    # WIFI mode transmitter
│   │   │   │   ├── AdbAudioTransmitter.kt     # ADB mode transmitter
│   │   │   │   └── AudioTransmissionMode.kt   # Transmission mode enum
│   │   │   ├── res/                          # Resource files
│   │   │   │   ├── layout/                   # Layout files
│   │   │   │   ├── values/                   # Strings, colors, themes
│   │   │   │   └── mipmap-*/                 # App icons
│   │   │   └── AndroidManifest.xml           # App manifest
│   │   ├── androidTest/                      # Android instrumentation tests
│   │   └── test/                             # Unit tests
│   ├── build.gradle.kts                      # App-level build config
│   └── release/                              # Release APK output directory
├── gradle/                           # Gradle configuration
│   └── wrapper/
├── build.gradle.kts                  # Project-level build config
├── settings.gradle.kts               # Gradle settings
├── gradle.properties                 # Gradle properties
├── gradlew / gradlew.bat             # Gradle Wrapper scripts
└── README.md                         # Project documentation (this file)
```

### Core Files

- MainActivity.kt: Main app interface, handles user interaction, permission management, mode switching
- AudioService.kt: Foreground service, manages audio transmission lifecycle, provides notification status
- WifiAudioTransmitter.kt: WIFI mode implementation, uses UDP protocol for audio transmission
- AdbAudioTransmitter.kt: ADB mode implementation, uses TCP protocol for audio transmission
- AudioTransmissionMode.kt: Defines transmission mode enum (WIFI/ADB)

## FAQ

### Q1: App cannot get recording permission?

A: Please ensure:
1. Manually grant recording permission in system settings
2. Check if other apps are using the microphone
3. Restart the app and try again

### Q2: WIFI mode cannot connect?

A: Please check:
1. Are phone and computer on the same local network?
2. Is computer firewall blocking UDP port?
3. Are IP address and port configured correctly?
4. Is receiver program started and listening?

### Q3: No sound in ADB mode?

A: Please confirm:
1. USB debugging is properly enabled
2. You have executed `adb forward tcp:8000 tcp:8000`
3. Receiver is listening on localhost:8000
4. USB connection is stable

### Q4: App stops transmission in background?

A: This is normal behavior, app uses foreground service for background operation. Please ensure:
1. Notification bar shows "Microphone" service notification
2. App was not force stopped
3. System battery optimization is not restricting this app

### Q5: Audio latency is too high?

A: Suggestions:
1. Use WIFI 5GHz band instead of 2.4GHz
2. Reduce interference from other devices on network
3. Try ADB mode for more stable transmission

## License

This project is open source under the MIT License.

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

## Contributing

Welcome to contribute to the Wireless Mic project!

### How to Contribute

1. Submit an Issue
   - Found a bug or have a feature suggestion? Please submit an Issue with detailed description
   - Please include reproduction steps, expected behavior, actual behavior in the Issue

2. Submit a Pull Request
   - Fork this repository
   - Create your feature branch (git checkout -b feature/AmazingFeature)
   - Commit your changes (git commit -m "Add some AmazingFeature")
   - Push to the branch (git push origin feature/AmazingFeature)
   - Open a Pull Request

### Development Guidelines

- Follow Kotlin official code style
- Use clear descriptions in commit messages
- Discuss in related Issue before making changes
- Ensure code is thoroughly tested

### Development Roadmap

- Support more audio sample rates and encoding formats
- Add audio gain adjustment feature
- Support multi-device simultaneous connections
- Add noise reduction feature
- Provide receiver example code

---

**If this project helps you, please give a Star!**
