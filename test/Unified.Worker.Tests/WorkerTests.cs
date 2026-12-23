using Abp;
using Abp.BackgroundWorker;
using Abp.BackgroundWorkerAsync;
using Abp.Dependency;
using Abp.Modules;
using Abp.Threading.Timers;
using Castle.MicroKernel.Registration;
using Xunit;

namespace Unified.Worker.Tests;

public sealed class WorkerTests
{
    [Fact]
    public void ConfigurationStartsWithDefaultQueueAndNoSchedule()
    {
        var config = new WorkerConfig();
        Assert.Equal("default", config.QueueName);
        Assert.False(config.TriggerOnStartup);
        Assert.Null(config.WorkerId);
        Assert.Null(config.Cron);
        Assert.Equal(0, config.IntervalSeconds);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ModuleRespectsHostRegistration(bool custom)
    {
        using var ioc = new IocManager();
        var host = new RecordingProxy();
        if (custom)
            ioc.IocContainer.Register(Component.For<IBackgroundWorkerProxy>().Instance(host));
        using var app = AbpBootstrapper.Create<WorkerModule>(options => options.IocManager = ioc);
        app.Initialize();
        var proxy = ioc.Resolve<IBackgroundWorkerProxy>();
        Assert.True(ioc.IsRegistered<IAsyncBackgroundWorkerProxy>());
        if (!custom)
        {
            Assert.IsType<PeriodicWorkerPxoxy>(proxy);
            return;
        }

        Assert.Same(host, proxy);
        var worker = new ProbeWorker(proxy);
        var settings = new WorkerConfig { IntervalSeconds = 2, QueueName = "billing" };
        worker.Config = settings;
        worker.Start();
        Assert.Same(settings, host.Settings);
        Assert.Equal(typeof(ProbeWorker), host.WorkerType);
        Assert.False(worker.IsRunning);
        Assert.Equal(0, worker.Calls);
        Assert.Equal((Action)worker.DoWork, host.Callback);
        host.Callback!();
        Assert.Equal(1, worker.Calls);
    }

    [Fact]
    public void DirectCallPropagatesFailureAndPreservesTimerOptions()
    {
        var timer = new AbpTimer { RunOnStart = true };
        var proxy = new ProbeProxy(timer);
        var failure = new InvalidOperationException();
        try
        {
            proxy.Execute<ProbeWorker>(method: () => throw failure, config: new WorkerConfig { IntervalSeconds = 3 });
            Assert.Same(timer, proxy.Clock);
            Assert.Equal(3000, timer.Period);
            Assert.True(timer.RunOnStart);
            Assert.Same(failure, Assert.Throws<InvalidOperationException>(proxy.Call));
        }
        finally
        {
            timer.Stop();
            timer.WaitToStop();
        }
    }

    [Fact]
    public async Task TimerFailureAllowsLaterSubscribersAndNextTick()
    {
        var timer = new AbpTimer();
        IBackgroundWorkerProxy proxy = new PeriodicWorkerPxoxy(timer: timer);
        var calls = 0;
        var observed = new List<int>();
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            proxy.Execute<ProbeWorker>(method: () =>
            {
                if (++calls == 1)
                    throw new InvalidOperationException();
            }, config: new WorkerConfig { IntervalSeconds = 1, TriggerOnStartup = true });
            timer.Elapsed += (_, _) =>
            {
                observed.Add(calls);
                if (calls >= 2)
                    completed.TrySetResult();
            };

            Assert.Equal(1000, timer.Period);
            Assert.False(timer.RunOnStart);
            Assert.True(timer.IsRunning);
            await completed.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }
        finally
        {
            timer.Stop();
            timer.WaitToStop();
        }
        Assert.Equal(new[] { 1, 2 }, observed.Take(2));
    }

    private sealed class ProbeProxy(AbpTimer timer) : PeriodicWorkerPxoxy(timer: timer)
    {
        public AbpTimer Clock => Timer;
        public void Call() => DoWork();
    }

    private sealed class ProbeWorker(IBackgroundWorkerProxy proxy) : BackgroundWorker<ProbeWorker>(workerProxy: proxy)
    {
        public override WorkerConfig Config { get; set; } = new();
        public int Calls { get; private set; }
        public override void DoWork() => Calls++;
    }

    private sealed class RecordingProxy : IBackgroundWorkerProxy
    {
        public WorkerConfig? Settings { get; private set; }
        public Type? WorkerType { get; private set; }
        public Action? Callback { get; private set; }

        public void Execute<T>(Action method, WorkerConfig config) where T : IBackgroundWorkerDo
        {
            WorkerType = typeof(T);
            Settings = config;
            Callback = method;
        }
    }
}

[DependsOn(typeof(AbpExtensionModule))]
public sealed class WorkerModule : AbpModule
{
    public override void PreInitialize() => Configuration.BackgroundJobs.IsJobExecutionEnabled = false;
}
