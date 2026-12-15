using System;
using Abp.Threading.Timers;

namespace Abp.BackgroundWorker;

/// <summary>
/// 代替后台工作者类执行其DoWork方法，所有轮询调度类都应该实现该接口
/// http://www.cnblogs.com/94pm/p/6803829.html
/// </summary>
public class PeriodicWorkerPxoxy : IBackgroundWorkerProxy
{
    private Action ExetuteMethod { get; set; }
    protected readonly AbpTimer Timer;
    public PeriodicWorkerPxoxy(AbpTimer timer)
    {
        Timer = timer;
        Timer.Elapsed += Timer_Elapsed;
    }

    private void Timer_Elapsed(object sender, EventArgs e)
    {
        try
        {
            DoWork();
        }
        catch (Exception)
        {

        }
    }

    public void Execute<T>(Action method, WorkerConfig config) where T : IBackgroundWorkerDo
    {
        ExetuteMethod = method;
        Timer.Period = config.IntervalSeconds * 1000;//将传入的秒数转化为毫秒
        Timer.Start();
    }

    protected void DoWork()
    {
        ExetuteMethod();
    }
}