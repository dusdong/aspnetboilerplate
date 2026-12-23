using System;
using System.Diagnostics;
using Abp.Threading.Timers;

namespace Abp.BackgroundWorker;

// 历史引文（7f0e896ee）：94pm，http://www.cnblogs.com/94pm/p/6803829.html
/// <summary>让框架定时器按配置的秒数调用最近一次登记的工作。</summary>
public class PeriodicWorkerPxoxy : IBackgroundWorkerProxy
{
    protected readonly AbpTimer Timer;
    private Action _callback;

    public PeriodicWorkerPxoxy(AbpTimer timer)
    {
        Timer = timer;
        Timer.Elapsed += OnTick;
    }

    public void Execute<T>(Action method, WorkerConfig config) where T : IBackgroundWorkerDo
    {
        _callback = method;
        Timer.Period = config.IntervalSeconds * 1000;
        Timer.Start();
    }

    protected void DoWork() => _callback();

    private void OnTick(object sender, EventArgs args)
    {
        try
        {
            DoWork();
        }
        catch (Exception error)
        {
            // 在事件边界隔离单次失败，让同一周期的后续订阅者也能运行。
            Trace.TraceError("{0}", error);
        }
    }
}
