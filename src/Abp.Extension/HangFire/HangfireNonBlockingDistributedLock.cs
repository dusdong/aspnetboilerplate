using System;
using Hangfire;
using Hangfire.Storage;

namespace Abp.HangFire;

/// <summary>
/// 非等待式 Hangfire 分布式锁。锁冲突时立即返回，避免占用 Worker 等待。
/// </summary>
public static class HangfireNonBlockingDistributedLock
{
    public static bool TryAcquire(string resource, out IDisposable handle)
    {
        return TryAcquire(JobStorage.Current, resource, out handle);
    }

    public static bool TryAcquire(JobStorage storage, string resource, out IDisposable handle)
    {
        ArgumentNullException.ThrowIfNull(storage);
        if (string.IsNullOrWhiteSpace(resource))
        {
            throw new ArgumentException("分布式锁资源名称不能为空。", nameof(resource));
        }

        var connection = storage.GetConnection();
        try
        {
            var distributedLock = connection.AcquireDistributedLock(resource, TimeSpan.Zero);
            handle = new LockHandle(connection, distributedLock);
            return true;
        }
        catch (DistributedLockTimeoutException)
        {
            connection.Dispose();
            HangfireRuntimeTelemetry.RecordLockConflict(resource);
            handle = null;
            return false;
        }
    }

    private sealed class LockHandle : IDisposable
    {
        private readonly IStorageConnection _connection;
        private readonly IDisposable _distributedLock;
        private bool _disposed;

        public LockHandle(IStorageConnection connection, IDisposable distributedLock)
        {
            _connection = connection;
            _distributedLock = distributedLock;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _distributedLock.Dispose();
            _connection.Dispose();
            _disposed = true;
        }
    }
}
