using System;
using System.Threading.Tasks;
using Abp.BackgroundWorker;
using Castle.Core.Logging;
using Hangfire;
using Hangfire.Common;

namespace Abp.BackgroundWorkerAsync;

/// <summary>
/// 异步后台工作者代理实现
/// </summary>
public class AsyncBackgroundWorkerProxy : IAsyncBackgroundWorkerProxy
{
    private readonly IRecurringJobManager _recurringJobManager;
    private readonly ILogger _logger;

    public AsyncBackgroundWorkerProxy(IRecurringJobManager recurringJobManager, ILogger logger)
    {
        _recurringJobManager = recurringJobManager;
        _logger = logger;
    }

    /// <summary>
    /// 异步执行任务的方法
    /// </summary>
    /// <typeparam name="T">后台工作者类型</typeparam>
    /// <param name="worker">具体的后台工作者实例</param>
    /// <param name="config">任务配置</param>
    /// <returns>任务执行的任务</returns>
    public Task ExecuteAsync<T>(T worker, WorkerConfig config) where T : IAsyncBackgroundWorkerDo
    {
        _logger.Debug($"Scheduling background worker: {config.WorkerId} with Cron: {config.Cron}");

        _recurringJobManager.AddOrUpdate(
            config.WorkerId,
            Job.FromExpression<T>(item => item.DoWorkAsync(), config.QueueName),
            config.Cron,
            new RecurringJobOptions
            {
                TimeZone = TimeZoneInfo.Local,
#pragma warning disable CS0618
                QueueName = config.QueueName
#pragma warning restore CS0618
            });

        if (config.TriggerOnStartup)
        {
            _recurringJobManager.Trigger(config.WorkerId);
        }

        return Task.CompletedTask;
    }
}
