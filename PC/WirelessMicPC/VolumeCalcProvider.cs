using NAudio.Wave;

namespace WirelessMicPC;

/// <summary>
/// 音量计算包装器 - 在音频数据流经时计算 RMS 音量值
///
/// 设计目的：
/// WaveOutEvent 会周期性调用 IWaveProvider.Read() 拉取音频数据。
/// 本类包装 AudioBuffer，在数据流经时实时计算音量，
/// 同时将音量值传递给 VirtualMic 用于 UI 显示。
///
/// 数据流：AudioBuffer → VolumeCalcProvider(计算音量) → WaveOutEvent → 音频设备
/// </summary>
public class VolumeCalcProvider : IWaveProvider
{
    private readonly AudioBuffer _inner;
    private readonly VirtualMic _virtualMic;

    public WaveFormat WaveFormat => _inner.WaveFormat;

    public VolumeCalcProvider(AudioBuffer inner, VirtualMic virtualMic)
    {
        _inner = inner;
        _virtualMic = virtualMic;
    }

    /// <summary>
    /// 读取音频数据（由 WaveOutEvent 内部线程调用）
    /// 在透传数据的同时计算 RMS 音量值
    /// </summary>
    public int Read(byte[] buffer, int offset, int count)
    {
        // 从底层 AudioBuffer 读取数据
        int bytesRead = _inner.Read(buffer, offset, count);

        // 对读取到的数据计算音量（包括补零的静音部分，这样无数据时音量自动归零）
        if (bytesRead > 0)
        {
            float rms = CalculateRMS(buffer, offset, bytesRead);
            _virtualMic.UpdateVolume(rms);
        }

        return bytesRead;
    }

    /// <summary>
    /// 计算 PCM 16bit 音频数据的 RMS 音量值（0.0 ~ 1.0）
    /// </summary>
    private static float CalculateRMS(byte[] buffer, int offset, int count)
    {
        count -= count % 2;
        if (count <= 0) return 0f;

        double sumSquares = 0;
        int sampleCount = count / 2;

        for (int i = 0; i < count; i += 2)
        {
            short sample = (short)(buffer[offset + i] | (buffer[offset + i + 1] << 8));
            double normalized = sample / 32768.0;
            sumSquares += normalized * normalized;
        }

        double rms = Math.Sqrt(sumSquares / sampleCount);
        return (float)Math.Min(1.0, Math.Max(0.0, rms));
    }
}
