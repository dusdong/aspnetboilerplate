using System;
using System.Collections.Generic;
using System.Linq;

namespace Abp.HangFire;

/// <summary>
/// Hangfire Server 池定义。不同池的队列不得重叠。
/// </summary>
public sealed record HangfireServerPoolDefinition(string Name, int WorkerCount, string[] Queues)
{
    internal static IReadOnlyList<HangfireServerPoolDefinition> Validate(
        IEnumerable<HangfireServerPoolDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        var pools = definitions.ToArray();

        if (pools.GroupBy(pool => pool.Name, StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1))
        {
            throw new ArgumentException("Hangfire Server 池名称不得重复。", nameof(definitions));
        }

        foreach (var pool in pools)
        {
            if (string.IsNullOrWhiteSpace(pool.Name))
            {
                throw new ArgumentException("Hangfire Server 池名称不能为空。", nameof(definitions));
            }

            if (pool.WorkerCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(definitions), "Hangfire Server 池 Worker 数必须大于零。");
            }

            if (pool.Queues == null || pool.Queues.Length == 0 || pool.Queues.Any(string.IsNullOrWhiteSpace))
            {
                throw new ArgumentException("Hangfire Server 池必须包含有效队列。", nameof(definitions));
            }
        }

        var duplicateQueue = pools
            .SelectMany(pool => pool.Queues.Select(queue => queue.Trim().ToLowerInvariant()))
            .GroupBy(queue => queue, StringComparer.Ordinal)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicateQueue != null)
        {
            throw new ArgumentException($"Hangfire 队列 '{duplicateQueue.Key}' 不能由多个 Server 池重复消费。", nameof(definitions));
        }

        return pools;
    }
}
