using System;
using Hangfire;
using Hangfire.States;

namespace Abp.HangFire;

public static class HangfireExtension
{
    /// <summary>
    /// 判断是否存在指定的任务
    /// </summary>
    /// <param name="type"></param>
    /// <returns></returns>
    public static bool ExistJob(Type type)
    {
        int count = 0;

        //1 取得计划中的任务
        var scheduledJobs = JobStorage.Current.GetMonitoringApi().ScheduledJobs(0, int.MaxValue);
        foreach (var job in scheduledJobs)
        {
            if (job.Value.Job != null && job.Value.Job.Type == type)
            {
                count++;
            }
        }

        //2 取得执行中的任务
        var processingJobs = JobStorage.Current.GetMonitoringApi().ProcessingJobs(0, int.MaxValue);
        foreach (var job in processingJobs)
        {
            if (job.Value.Job != null && job.Value.Job.Type == type)
            {
                count++;
            }
        }

        return count > 0;
    }

    /// <summary>
    /// 停止指定type的任务（计划的、执行中的都停止）
    /// </summary>
    /// <param name="type"></param>
    /// <param name="reason"></param>
    /// <returns></returns>
    public static int StopJob(Type type, string reason)
    {
        int count = 0;

        //1.1
        var jobClient = new BackgroundJobClient(JobStorage.Current);

        //1.2 取得计划中的任务
        var scheduledJobs = JobStorage.Current.GetMonitoringApi().ScheduledJobs(0, int.MaxValue);
        foreach (var job in scheduledJobs)
        {
            if (job.Value.Job != null && job.Value.Job.Type == type)
            {
                jobClient.ChangeState(job.Key, new DeletedState {Reason = reason});
                count++;
            }
        }

        //1.3 取得执行中的任务
        var processingJobs = JobStorage.Current.GetMonitoringApi().ProcessingJobs(0, int.MaxValue);
        foreach (var job in processingJobs)
        {
            if (job.Value.Job != null && job.Value.Job.Type == type)
            {
                jobClient.ChangeState(job.Key, new DeletedState {Reason = reason});
                count++;
            }
        }

        return count;
    }
}