namespace WirelessMicPC;

/// <summary>
/// 线程安全环形音频缓冲区
///
/// 为什么用环形缓冲区而不是 ConcurrentQueue：
/// 1. ConcurrentQueue&lt;byte&gt; 逐字节入队/出队，性能极差（每字节一次入队开销）
/// 2. 队列无法保证读写按 2 字节（16bit 采样）对齐，错位后产生严重电流声
/// 3. 环形缓冲区使用 byte[] + 读写指针，批量操作，零额外分配
///
/// 缓冲区大小：2 秒（采样率由构造参数决定）
/// UDP Wi-Fi 模式 44100Hz → 176400 字节，ADB USB 模式 16000Hz → 64000 字节
/// 足够吸收网络抖动，同时不会占用过多内存
/// </summary>
public class AudioBuffer : NAudio.Wave.IWaveProvider
{
    // ========== 环形缓冲区核心 ==========
    private readonly byte[] _buffer;
    private readonly int _capacity;     // 缓冲区总容量（必须为偶数）
    private int _writePos;              // 写指针（生产者位置）
    private int _readPos;               // 读指针（消费者位置）
    private int _available;             // 当前可读字节数
    private readonly object _lock = new();

    // ========== 音频格式 ==========
    // 必须与 Android 端 AudioRecord 参数一致
    // UDP Wi-Fi 模式：44100Hz，ADB USB 模式：16000Hz
    private readonly NAudio.Wave.WaveFormat _waveFormat;
    private readonly int _sampleRate;
    private const int BytesPerSample = 2; // 16bit = 2 字节
    private const int Channels = 1;
    private readonly int _bytesPerSecond;

    // ========== 补零平滑参数 ==========
    // 补零时对最后几个采样做淡出（fade-out），避免突然跳零产生"咔嗒"声
    private const int FadeoutSamples = 32;  // 淡出 32 个采样 = 0.73ms
    private const int FadeoutBytes = FadeoutSamples * BytesPerSample; // 64 字节

    // ========== 统计信息 ==========
    private long _totalBytesWritten;
    private long _totalBytesRead;
    private int _underrunCount;

    /// <summary>当前可读字节数</summary>
    public int BufferedBytes => _available;

    /// <summary>当前缓冲毫秒数</summary>
    public double BufferedMilliseconds => (double)_available / _bytesPerSecond * 1000;

    /// <summary>缓冲区欠载次数</summary>
    public int UnderrunCount => _underrunCount;

    public long TotalBytesWritten => _totalBytesWritten;
    public long TotalBytesRead => _totalBytesRead;

    /// <summary>NAudio 要求的音频格式属性</summary>
    public NAudio.Wave.WaveFormat WaveFormat => _waveFormat;

    /// <summary>
    /// 创建环形音频缓冲区
    /// </summary>
    /// <param name="sampleRate">采样率（Hz），必须与 Android 端一致</param>
    /// <param name="bufferSeconds">缓冲秒数（默认 2 秒）</param>
    public AudioBuffer(int sampleRate, double bufferSeconds = 2.0)
    {
        _sampleRate = sampleRate;
        _bytesPerSecond = sampleRate * BytesPerSample * Channels;
        _waveFormat = new NAudio.Wave.WaveFormat(_sampleRate, 16, Channels);
        _capacity = (int)(_bytesPerSecond * bufferSeconds);
        // 确保容量为偶数（16bit 采样对齐）
        _capacity -= _capacity % 2;
        _buffer = new byte[_capacity];
    }

    /// <summary>
    /// 写入音频数据（由 UdpReceiver 调用）
    ///
    /// 追赶策略：如果缓冲区快满了，丢弃最旧的数据腾出空间。
    /// 丢弃时按采样边界（2字节）对齐，避免后续读取出现字节错位。
    /// </summary>
    public void Write(byte[] source, int offset, int count)
    {
        if (count <= 0) return;

        lock (_lock)
        {
            // 追赶策略：空间不足时丢弃旧数据，预留 20ms 空间给新数据
            int reserveSpace = _bytesPerSecond / 50; // 20ms = 640 字节
            while (_available + count > _capacity - reserveSpace)
            {
                // 按 2 字节对齐丢弃（丢弃一个完整采样）
                int discard = Math.Min(BytesPerSample * 10, _available);
                if (discard <= 0) break;
                _readPos = (_readPos + discard) % _capacity;
                _available -= discard;
            }

            // 写入数据到环形缓冲区（可能需要分两段：尾部 + 头部）
            int remaining = count;
            int srcOff = offset;

            while (remaining > 0)
            {
                // 到缓冲区末尾的连续空间
                int toEnd = _capacity - _writePos;
                int chunk = Math.Min(remaining, toEnd);
                System.Buffer.BlockCopy(source, srcOff, _buffer, _writePos, chunk);
                _writePos = (_writePos + chunk) % _capacity;
                srcOff += chunk;
                remaining -= chunk;
            }

            _available += count;
            _totalBytesWritten += count;
        }
    }

    /// <summary>
    /// 从缓冲区读取音频数据（由 WaveOutEvent 通过 IWaveProvider 接口回调）
    ///
    /// 关键设计：
    /// - 始终返回请求的字节数（不足部分补零），保证音频设备不会断流
    /// - 补零前对最后几个采样做淡出处理，消除"咔嗒"爆音
    /// - 读写字节数始终为偶数，保证 16bit 采样对齐
    /// </summary>
    public int Read(byte[] dest, int offset, int count)
    {
        // 确保读取量为偶数（16bit 采样对齐）
        count -= count % 2;
        if (count <= 0) return 0;

        lock (_lock)
        {
            int toRead = Math.Min(count, _available);

            if (toRead > 0)
            {
                // 确保读取量为偶数
                toRead -= toRead % 2;

                // 从环形缓冲区读取（可能分两段）
                int remaining = toRead;
                int dstOff = offset;

                while (remaining > 0)
                {
                    int toEnd = _capacity - _readPos;
                    int chunk = Math.Min(remaining, toEnd);
                    System.Buffer.BlockCopy(_buffer, _readPos, dest, dstOff, chunk);
                    _readPos = (_readPos + chunk) % _capacity;
                    dstOff += chunk;
                    remaining -= chunk;
                }

                _available -= toRead;
                _totalBytesRead += toRead;
            }

            // 不足部分补零（静音）
            int shortfall = count - toRead;
            if (shortfall > 0)
            {
                // 在数据结束处做淡出（fade-out），避免从信号值突跳到 0 产生"咔嗒"声
                if (toRead >= FadeoutBytes)
                {
                    int fadeStart = offset + toRead - FadeoutBytes;
                    for (int i = 0; i < FadeoutSamples; i++)
                    {
                        // 线性淡出因子：1.0 → 0.0
                        float factor = 1.0f - (float)i / FadeoutSamples;
                        int pos = fadeStart + i * 2;
                        // 读取原始 16bit 采样值
                        short sample = (short)(dest[pos] | (dest[pos + 1] << 8));
                        // 应用淡出
                        sample = (short)(sample * factor);
                        dest[pos] = (byte)(sample & 0xFF);
                        dest[pos + 1] = (byte)((sample >> 8) & 0xFF);
                    }
                }

                // 静音区域填零
                Array.Clear(dest, offset + toRead, shortfall);

                if (toRead == 0)
                    _underrunCount++;
            }

            return count;
        }
    }

    /// <summary>
    /// 清空缓冲区
    /// </summary>
    public void Clear()
    {
        lock (_lock)
        {
            _readPos = 0;
            _writePos = 0;
            _available = 0;
        }
    }
}
