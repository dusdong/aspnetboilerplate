using System;
using System.Collections.Generic;
using System.Linq;
using Castle.Core.Logging;
using Hangfire;

namespace Abp.HangFire;

/// <summary>
/// 在 ABP 初始化完成后显式启动并管理 Hangfire Server 池。
/// </summary>
public sealed class HangfireServerPoolRuntime : IDisposable
{
    private readonly object _sync = new();
    private readonly JobStorage _storage;
    private readonly ILogger _logger;
    private readonly List<BackgroundJobServer> _servers = new();
    private IReadOnlyList<HangfireServerPoolDefinition> _startedPools = Array.Empty<HangfireServerPoolDefinition>();
    private bool _started;

    public HangfireServerPoolRuntime(JobStorage storage, ILogger logger = null)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        _logger = logger ?? NullLogger.Instance;
    }

    public IReadOnlyList<HangfireServerPoolDefinition> StartedPools => _startedPools;

    public IReadOnlyList<string> ServerNames { get; private set; } = Array.Empty<string>();

    public void Start(IEnumerable<HangfireServerPoolDefinition> definitions)
    {
        var pools = HangfireServerPoolDefinition.Validate(definitions);
        lock (_sync)
        {
            if (_started)
            {
                if (PlansEqual(_startedPools, pools))
                {
                    return;
                }

                throw new InvalidOperationException("Hangfire Server 运行时已使用不同计划启动。每个 Host 只能有一个生命周期入口。");
            }

            var serverNames = new List<string>(pools.Count);
            try
            {
                foreach (var pool in pools)
                {
                    var serverName = $"{Environment.MachineName}:{Environment.ProcessId}:{pool.Name}";
                    _servers.Add(new BackgroundJobServer(new BackgroundJobServerOptions
                    {
                        ServerName = serverName,
                        WorkerCount = pool.WorkerCount,
                        Queues = pool.Queues
                    }, _storage));
                    serverNames.Add(serverName);
                    _logger.InfoFormat(
                        "Hangfire Server 池已启动。Pool={0}, Server={1}, Workers={2}, Queues={3}",
                        pool.Name,
                        serverName,
                        pool.WorkerCount,
                        string.Join(",", pool.Queues));
                }

                _startedPools = pools.ToArray();
                ServerNames = serverNames;
                _started = true;
                HangfireRuntimeTelemetry.Configure(_storage, _startedPools);
            }
            catch
            {
                DisposeServers();
                throw;
            }
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            DisposeServers();
            _startedPools = Array.Empty<HangfireServerPoolDefinition>();
            ServerNames = Array.Empty<string>();
            _started = false;
        }
    }

    private void DisposeServers()
    {
        for (var index = _servers.Count - 1; index >= 0; index--)
        {
            _servers[index].Dispose();
        }

        _servers.Clear();
    }

    private static bool PlansEqual(
        IReadOnlyList<HangfireServerPoolDefinition> left,
        IReadOnlyList<HangfireServerPoolDefinition> right)
    {
        return left.Count == right.Count && left.Zip(right).All(pair =>
            string.Equals(pair.First.Name, pair.Second.Name, StringComparison.OrdinalIgnoreCase)
            && pair.First.WorkerCount == pair.Second.WorkerCount
            && pair.First.Queues.SequenceEqual(pair.Second.Queues, StringComparer.OrdinalIgnoreCase));
    }
}
