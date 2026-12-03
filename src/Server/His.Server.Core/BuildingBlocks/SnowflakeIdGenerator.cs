namespace His.Server.Core.BuildingBlocks;

/// <summary>线程安全的 64 位雪花 ID 生成器（信创多库统一主键，不依赖自增序列）</summary>
public sealed class SnowflakeIdGenerator(long workerId = 1)
{
    private const long Epoch = 1735689600000L; // 2025-01-01T00:00:00Z
    private readonly long _workerId = workerId & 0x3FF;
    private readonly object _lock = new();
    private long _lastTs = -1L;
    private long _seq;

    public long NextId()
    {
        lock (_lock)
        {
            var ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (ts < _lastTs) ts = _lastTs;
            if (ts == _lastTs)
            {
                _seq = (_seq + 1) & 0xFFF;
                if (_seq == 0)
                {
                    while (ts <= _lastTs)
                        ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                }
            }
            else
            {
                _seq = 0;
            }
            _lastTs = ts;
            return ((ts - Epoch) << 22) | (_workerId << 12) | _seq;
        }
    }
}
