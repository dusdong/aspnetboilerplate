using Abp.Threading.BackgroundWorkers;

namespace Abp.BackgroundWorker;

/// <summary>
/// 所有后台工作者类都应继承该类
/// http://www.cnblogs.com/94pm/p/6803829.html
/// </summary>
public abstract class BackgroundWorker<T> : BackgroundWorkerBase, IBackgroundWorkerDo where T : IBackgroundWorkerDo
{
    private readonly IBackgroundWorkerProxy _workerProxy;

    protected BackgroundWorker(IBackgroundWorkerProxy workerProxy)
    {
        _workerProxy = workerProxy;
    }

    public abstract WorkerConfig Config { get; set; }

    /// <summary>
    /// 任务启动
    /// </summary>
    public override void Start()
    {
        Logger.Debug("轮询任务启动");

        _workerProxy.Execute<T>(DoWork, Config); //主要指定当前任务类，不然hangfire无法调用，不然可以移到父类去
    }

    /// <summary>
    /// 具体的任务执行
    /// </summary>
    public abstract void DoWork();
}