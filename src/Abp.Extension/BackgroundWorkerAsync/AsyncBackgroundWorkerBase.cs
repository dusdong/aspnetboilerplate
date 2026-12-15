using System.Threading.Tasks;
using Abp.BackgroundWorker;
using Abp.Threading.BackgroundWorkers;
using Castle.Core.Logging;

namespace Abp.BackgroundWorkerAsync;

/// <summary>
/// 所有异步后台工作者类都应继承该类
/// </summary>
/// <typeparam name="T">后台工作者类型</typeparam>
public abstract class AsyncBackgroundWorker<T> : BackgroundWorkerBase, IAsyncBackgroundWorkerDo
{
    private readonly IAsyncBackgroundWorkerProxy _workerProxy;

    protected AsyncBackgroundWorker(IAsyncBackgroundWorkerProxy workerProxy)
    {
        _workerProxy = workerProxy;
    }

    /// <summary>
    /// 任务配置
    /// </summary>
    public abstract WorkerConfig Config { get; }

    /// <summary>
    /// 任务启动
    /// </summary>
    public override void Start()
    {
        Logger.Debug($"{GetType().Name} 启动");

        _workerProxy.ExecuteAsync(this, Config);
    }

    /// <summary>
    /// 具体的任务执行（异步）
    /// </summary>
    /// <returns></returns>
    public abstract Task DoWorkAsync();
}
