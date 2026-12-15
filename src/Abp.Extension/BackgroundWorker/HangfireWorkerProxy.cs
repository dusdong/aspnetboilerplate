using System;
using Hangfire;
using Hangfire.Common;

namespace Abp.BackgroundWorker;

public class HangfireWorkerProxy : IBackgroundWorkerProxy
{
    private readonly IRecurringJobManager _recurringJobManager;

    public HangfireWorkerProxy(IRecurringJobManager recurringJobManager)
    {
        _recurringJobManager = recurringJobManager;
    }

    public void Execute<T>(Action method, WorkerConfig config) where T : IBackgroundWorkerDo
    {
        _ = method;

        _recurringJobManager.AddOrUpdate(
            config.WorkerId,
            Job.FromExpression<T>(t => t.DoWork(), config.QueueName),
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
    }
}
