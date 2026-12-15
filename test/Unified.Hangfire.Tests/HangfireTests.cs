using Abp.BackgroundWorker;
using Abp.BackgroundWorkerAsync;
using Abp.HangFire;
using Castle.Core.Logging;
using Hangfire;
using Hangfire.Common;
using Hangfire.InMemory;
using Hangfire.Server;
using Hangfire.States;
using Hangfire.Storage;
using Xunit;
using Xunit.Abstractions;

namespace Unified.Worker.Tests;

// 指标配置属于整个进程，所有用例在同一个测试类中串行运行。
public sealed class HangfireTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RecurringWorkerUpdatesOneScheduleAndEnqueuesOnlyOnRequest(bool asynchronous)
    {
        using var storage = new InMemoryStorage();
        using var connection = storage.GetConnection();
        var manager = new RecurringJobManager(storage);
        var monitor = storage.GetMonitoringApi();
        var config = new WorkerConfig { WorkerId = "invoices", Cron = "0 2 * * *" };
        var worker = new InvoiceWorker();

        Task Register()
        {
            if (asynchronous)
                return new AsyncBackgroundWorkerProxy(manager, NullLogger.Instance).ExecuteAsync(worker, config);
            new HangfireWorkerProxy(manager).Execute<InvoiceWorker>(worker.DoWork, config);
            return Task.CompletedTask;
        }

        await Register();
        var original = Assert.Single(connection.GetRecurringJobs());
        Assert.Equal("default", original.Queue);
        Assert.Equal(config.Cron, original.Cron);
        Assert.Equal(0, monitor.EnqueuedCount("default"));

        config.Cron = "15 4 * * *";
        config.QueueName = "billing";
        await Register();
        var updated = Assert.Single(connection.GetRecurringJobs());
        Assert.Equal(config.WorkerId, updated.Id);
        Assert.Equal(config.Cron, updated.Cron);
        Assert.Equal(TimeZoneInfo.Local.Id, updated.TimeZoneId);
        Assert.Equal("billing", updated.Queue);
        Assert.Equal(0, monitor.EnqueuedCount("billing"));

        config.TriggerOnStartup = true;
        await Register();
        Assert.Single(connection.GetRecurringJobs());
        Assert.Equal(0, monitor.EnqueuedCount("default"));
        var job = Assert.Single(monitor.EnqueuedJobs("billing", 0, 10)).Value.Job;
        Assert.Equal(typeof(InvoiceWorker), job.Type);
        Assert.Equal(asynchronous ? nameof(InvoiceWorker.DoWorkAsync) : nameof(InvoiceWorker.DoWork), job.Method.Name);
    }

    [Fact]
    public void DuplicateQueuesFailBeforeStartingAnyServer()
    {
        using var storage = new InMemoryStorage();
        using var runtime = new HangfireServerPoolRuntime(storage);
        Assert.Throws<ArgumentException>(() => runtime.Start([
            new("first", 1, ["billing"]), new("second", 2, [" Billing "])
        ]));
        Assert.Empty(runtime.StartedPools);
        Assert.Empty(storage.GetMonitoringApi().Servers());
    }

    [Fact]
    public async Task RepeatedStartKeepsOneServerAndConflictingPlanCannotReplaceIt()
    {
        using var storage = new InMemoryStorage();
        using var runtime = new HangfireServerPoolRuntime(storage);
        using var metrics = new Metrics();
        var monitor = storage.GetMonitoringApi();
        var client = new BackgroundJobClient(storage);
        client.Create(Job.FromExpression(() => InvoiceWorker.Consume(), "billing"), new EnqueuedState("billing"));

        runtime.Start([new("reports", 1, ["billing"])]);
        runtime.Start([new("reports", 1, ["billing"])]);
        Assert.Throws<InvalidOperationException>(() => runtime.Start([new("reports", 2, ["billing"])]));
        Assert.Equal(1, Assert.Single(runtime.StartedPools).WorkerCount);
        Assert.Single(runtime.ServerNames);

        // Hangfire 在后端线程注册并消费，等待实际成功状态，不能仅凭 Start 返回判断。
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        while (monitor.SucceededListCount() == 0)
            await Task.Delay(50, timeout.Token);
        Assert.Equal(1, monitor.SucceededListCount());
        var server = Assert.Single(monitor.Servers());
        output.WriteLine($"服务端登记名 {server.Name}");
        Assert.Equal("billing", Assert.Single(server.Queues));
        metrics.Observe();
        Assert.Equal(1, metrics.Read("hangfire.pool.workers", "pool", "reports"));
        Assert.Equal(1, metrics.Read("hangfire.pool.server_count", "pool", "reports"));
        Assert.Equal(0, metrics.Read("hangfire.queue.depth", "queue", "billing"));
    }

    [Fact]
    public void PoolCountHandlesStoredNamesAndInstanceIdsWithoutMatchingOtherPools()
    {
        using var storage = new InMemoryStorage();
        using var connection = storage.GetConnection();
        using var metrics = new Metrics();
        HangfireRuntimeTelemetry.Configure(storage, [new("Reports", 2, ["billing"])]);
        var context = new ServerContext { WorkerCount = 1, Queues = ["billing"] };
        connection.AnnounceServer("old:reports", context);
        connection.AnnounceServer("host:72:reports", context);
        connection.AnnounceServer($"host:73:reports:73:{Guid.NewGuid():D}", context);
        connection.AnnounceServer($"host:74:daily:reports:74:{Guid.NewGuid():D}", context);
        connection.AnnounceServer("host:75:reports:75:invalid", context);
        metrics.Observe();
        Assert.Equal(3, metrics.Read("hangfire.pool.server_count", "pool", "Reports"));
    }

    [Fact]
    public void ContentionOnlyRecordsTheResourceCategoryAndReleaseAllowsReacquisition()
    {
        using var storage = new InMemoryStorage();
        using var metrics = new Metrics();
        const string resource = "Invoices:42";
        Assert.True(HangfireNonBlockingDistributedLock.TryAcquire(storage, resource, out var held));
        using (held)
        {
            Assert.False(HangfireNonBlockingDistributedLock.TryAcquire(storage, resource, out var rejected));
            Assert.Null(rejected);
        }
        Assert.True(HangfireNonBlockingDistributedLock.TryAcquire(storage, resource, out var next));
        next.Dispose();
        Assert.Equal(1, metrics.Read("hangfire.lock.conflicts", "resource.category", "invoices"));
    }

    [Fact]
    public void MetricsObserveTheActualBacklogAndNormalizeDelayAndFailureTags()
    {
        using var storage = new InMemoryStorage();
        using var metrics = new Metrics();
        HangfireRuntimeTelemetry.Configure(storage, [new("reports", 2, ["billing"])]);
        var client = new BackgroundJobClient(storage);
        client.Create(Job.FromExpression(() => InvoiceWorker.Consume(), "billing"), new EnqueuedState("billing"));
        HangfireRuntimeTelemetry.RecordStartDelay(TimeSpan.FromSeconds(-3), " Billing ");
        HangfireRuntimeTelemetry.RecordDependencyResolutionFailure(typeof(InvoiceWorker));
        metrics.Observe();
        Assert.Equal(1, metrics.Read("hangfire.queue.depth", "queue", "billing"));
        Assert.True(metrics.Read("hangfire.queue.oldest_age.seconds", "queue", "billing") >= 0);
        Assert.Equal(0, metrics.Read("hangfire.job.start_delay.seconds", "queue", "billing"));
        Assert.Equal(1, metrics.Read("hangfire.dependency_resolution_failures", "job.type", typeof(InvoiceWorker).FullName!));
    }
}

public sealed class InvoiceWorker : IBackgroundWorkerDo, IAsyncBackgroundWorkerDo
{
    public void DoWork() => throw new InvalidOperationException("注册时不得直接执行同步任务。");
    public Task DoWorkAsync() => throw new InvalidOperationException("注册时不得直接执行异步任务。");
    public static void Consume() { }
}
