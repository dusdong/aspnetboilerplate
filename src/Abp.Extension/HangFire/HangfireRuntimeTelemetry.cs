using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Globalization;
using System.Linq;
using Hangfire;
using Hangfire.Common;
using Hangfire.Server;
using Hangfire.States;
using Hangfire.Storage;

namespace Abp.HangFire;

/// <summary>
/// Hangfire 运行指标。指标标签不得包含业务敏感数据。
/// </summary>
public static class HangfireRuntimeTelemetry
{
    // 两个名称分别供现有指标订阅者和跨版本排队的任务使用，需保留原值。
    public const string MeterName = "Hangjia.Hangfire";
    internal const string EnqueuedAtParameter = "HangjiaEnqueuedAtUtc";

    private static readonly Meter Meter = new(MeterName);
    private static readonly Histogram<double> StartDelay =
        Meter.CreateHistogram<double>("hangfire.job.start_delay.seconds", "s");
    private static readonly Counter<long> LockConflicts =
        Meter.CreateCounter<long>("hangfire.lock.conflicts");
    private static readonly Counter<long> DependencyResolutionFailures =
        Meter.CreateCounter<long>("hangfire.dependency_resolution_failures");

    private static JobStorage _storage;
    private static IReadOnlyList<HangfireServerPoolDefinition> _pools = Array.Empty<HangfireServerPoolDefinition>();

    static HangfireRuntimeTelemetry()
    {
        Meter.CreateObservableGauge("hangfire.queue.depth", ObserveQueueDepth);
        Meter.CreateObservableGauge("hangfire.queue.oldest_age.seconds", ObserveOldestAge, "s");
        Meter.CreateObservableGauge("hangfire.pool.workers", ObservePoolWorkers);
        Meter.CreateObservableGauge("hangfire.pool.server_count", ObservePoolServerCount);
    }

    public static void Configure(JobStorage storage, IReadOnlyList<HangfireServerPoolDefinition> pools)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        _pools = pools ?? throw new ArgumentNullException(nameof(pools));
    }

    public static void RecordStartDelay(TimeSpan delay, string queue)
    {
        StartDelay.Record(
            Math.Max(0, delay.TotalSeconds),
            new KeyValuePair<string, object>("queue", NormalizeTag(queue)));
    }

    public static void RecordLockConflict(string resource)
    {
        LockConflicts.Add(
            1,
            new KeyValuePair<string, object>("resource.category", GetResourceCategory(resource)));
    }

    public static void RecordDependencyResolutionFailure(Type jobType)
    {
        DependencyResolutionFailures.Add(
            1,
            new KeyValuePair<string, object>("job.type", jobType?.FullName ?? "unknown"));
    }

    private static IEnumerable<Measurement<long>> ObserveQueueDepth()
    {
        if (_storage == null)
        {
            return Array.Empty<Measurement<long>>();
        }

        try
        {
            var monitoring = _storage.GetMonitoringApi();
            return Queues().Select(queue => new Measurement<long>(
                monitoring.EnqueuedCount(queue),
                new KeyValuePair<string, object>("queue", queue))).ToArray();
        }
        catch
        {
            return Array.Empty<Measurement<long>>();
        }
    }

    private static IEnumerable<Measurement<double>> ObserveOldestAge()
    {
        if (_storage == null)
        {
            return Array.Empty<Measurement<double>>();
        }

        try
        {
            var monitoring = _storage.GetMonitoringApi();
            return Queues().Select(queue =>
            {
                var oldest = monitoring.EnqueuedJobs(queue, 0, 1000)
                    .Select(item => item.Value.EnqueuedAt)
                    .Where(value => value.HasValue)
                    .Select(value => value.Value)
                    .DefaultIfEmpty(DateTime.UtcNow)
                    .Min();
                return new Measurement<double>(
                    Math.Max(0, (DateTime.UtcNow - oldest).TotalSeconds),
                    new KeyValuePair<string, object>("queue", queue));
            }).ToArray();
        }
        catch
        {
            return Array.Empty<Measurement<double>>();
        }
    }

    private static IEnumerable<Measurement<long>> ObservePoolWorkers()
    {
        return _pools.Select(pool => new Measurement<long>(
            pool.WorkerCount,
            new KeyValuePair<string, object>("pool", pool.Name)));
    }

    private static IEnumerable<Measurement<long>> ObservePoolServerCount()
    {
        if (_storage == null)
        {
            return Array.Empty<Measurement<long>>();
        }

        try
        {
            var servers = _storage.GetMonitoringApi().Servers();
            return _pools.Select(pool => new Measurement<long>(
                servers.LongCount(server => IsPoolServer(server.Name, pool.Name)),
                new KeyValuePair<string, object>("pool", pool.Name))).ToArray();
        }
        catch
        {
            return Array.Empty<Measurement<long>>();
        }
    }

    private static bool IsPoolServer(string serverName, string poolName)
    {
        // Hangfire 会在配置名后追加“:进程号:实例 GUID”，旧存储也可能直接返回配置名。
        var name = serverName.AsSpan();
        var instance = name.LastIndexOf(':');
        if (instance > 0 && Guid.TryParseExact(name[(instance + 1)..], "D", out _))
        {
            var process = name[..instance].LastIndexOf(':');
            if (process > 0 && int.TryParse(name[(process + 1)..instance], NumberStyles.None, CultureInfo.InvariantCulture, out _))
            {
                name = name[..process];
            }
        }

        // 本模块的配置名为“主机:进程号:池名”。池名本身也可含冒号。
        var host = name.IndexOf(':');
        if (host < 0)
        {
            return false;
        }

        var value = name[(host + 1)..];
        var separator = value.IndexOf(':');
        if (separator > 0 && int.TryParse(value[..separator], NumberStyles.None, CultureInfo.InvariantCulture, out _))
        {
            value = value[(separator + 1)..];
        }

        return value.Equals(poolName, StringComparison.OrdinalIgnoreCase);
    }

    private static IEnumerable<string> Queues()
    {
        return _pools.SelectMany(pool => pool.Queues).Distinct(StringComparer.OrdinalIgnoreCase);
    }

    private static string GetResourceCategory(string resource)
    {
        var separator = resource.IndexOf(':');
        return NormalizeTag(separator > 0 ? resource[..separator] : "hangfire");
    }

    private static string NormalizeTag(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? "unknown" : value.Trim().ToLowerInvariant();
    }
}

/// <summary>
/// 记录任务排队时间、开始延迟和依赖解析失败。
/// </summary>
public sealed class HangfireRuntimeTelemetryFilter : JobFilterAttribute, IServerFilter, IApplyStateFilter
{
    public void OnStateApplied(ApplyStateContext context, IWriteOnlyTransaction transaction)
    {
        _ = transaction;
        if (context.NewState is not EnqueuedState)
        {
            return;
        }

        context.Connection.SetJobParameter(
            context.BackgroundJob.Id,
            HangfireRuntimeTelemetry.EnqueuedAtParameter,
            DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
    }

    public void OnStateUnapplied(ApplyStateContext context, IWriteOnlyTransaction transaction)
    {
        _ = context;
        _ = transaction;
    }

    public void OnPerforming(PerformingContext context)
    {
        var value = context.Connection.GetJobParameter(
            context.BackgroundJob.Id,
            HangfireRuntimeTelemetry.EnqueuedAtParameter);
        var enqueuedAt = DateTime.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var parsed)
            ? parsed
            : context.BackgroundJob.CreatedAt;
        var state = context.Connection.GetStateData(context.BackgroundJob.Id);
        var queue = context.BackgroundJob.Job.Queue
                    ?? (state?.Data != null && state.Data.TryGetValue("Queue", out var stateQueue)
                        ? stateQueue
                        : "unknown");
        HangfireRuntimeTelemetry.RecordStartDelay(DateTime.UtcNow - enqueuedAt, queue);
    }

    public void OnPerformed(PerformedContext context)
    {
        if (context.Exception == null)
        {
            return;
        }

        var text = context.Exception.ToString();
        if (text.Contains("resolve", StringComparison.OrdinalIgnoreCase)
            || text.Contains("activation", StringComparison.OrdinalIgnoreCase)
            || text.Contains("component", StringComparison.OrdinalIgnoreCase))
        {
            HangfireRuntimeTelemetry.RecordDependencyResolutionFailure(context.BackgroundJob.Job.Type);
        }
    }
}
