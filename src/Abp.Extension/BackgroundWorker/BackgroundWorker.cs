using Abp.Threading.BackgroundWorkers;

namespace Abp.BackgroundWorker;

// 历史引文（7f0e896ee）：94pm，http://www.cnblogs.com/94pm/p/6803829.html
/// <summary>将当前实例的同步工作交给宿主选择的调度代理。</summary>
public abstract class BackgroundWorker<T> : BackgroundWorkerBase, IBackgroundWorkerDo
    where T : IBackgroundWorkerDo
{
    private readonly IBackgroundWorkerProxy _scheduler;

    protected BackgroundWorker(IBackgroundWorkerProxy workerProxy) => _scheduler = workerProxy;

    public abstract WorkerConfig Config { get; set; }

    public abstract void DoWork();

    public override void Start() => _scheduler.Execute<T>(DoWork, Config);
}
