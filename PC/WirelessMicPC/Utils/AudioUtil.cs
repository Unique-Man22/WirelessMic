namespace WirelessMicPC.Utils;

/// <summary>
/// 音频工具类 - 音量计算等辅助功能
/// </summary>
public static class AudioUtil
{
    /// <summary>
    /// 计算 PCM 16bit 音频数据的 RMS 音量值（0.0 ~ 1.0）
    /// RMS（均方根）是衡量音频响度的标准方法
    /// 公式：RMS = sqrt(sum(sample^2) / N)，然后归一化到 [0, 1]
    /// </summary>
    /// <param name="buffer">PCM 16bit 小端字节数组</param>
    /// <param name="offset">起始偏移</param>
    /// <param name="count">字节计数（必须为偶数，因为 16bit = 2 字节一个采样）</param>
    public static float CalculateRMS(byte[] buffer, int offset, int count)
    {
        if (count <= 0) return 0f;

        // 确保 count 为偶数（16bit 采样 = 2 字节）
        count -= count % 2;
        if (count <= 0) return 0f;

        double sumSquares = 0;
        int sampleCount = count / 2;

        for (int i = 0; i < count; i += 2)
        {
            // 小端序：低字节在前，高字节在后
            short sample = (short)(buffer[offset + i] | (buffer[offset + i + 1] << 8));
            // 归一化到 [-1.0, 1.0]，16bit 最大值 32768
            double normalized = sample / 32768.0;
            sumSquares += normalized * normalized;
        }

        double rms = Math.Sqrt(sumSquares / sampleCount);
        // 限制在 [0, 1] 范围内
        return (float)Math.Min(1.0, Math.Max(0.0, rms));
    }

    /// <summary>
    /// 将 RMS 音量值转换为分贝值
    /// dB = 20 * log10(rms)，静音时返回 -100 dB
    /// </summary>
    public static float RMSToDecibels(float rms)
    {
        if (rms <= 0.0001f) return -100f;
        return 20f * MathF.Log10(rms);
    }
}
