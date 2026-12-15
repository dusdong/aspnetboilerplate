using System.Threading.Tasks;
using Abp.BackgroundWorker;

namespace Abp.BackgroundWorkerAsync;

/// <summary>
/// 异步后台工作者代理接口
/// </summary>
public interface IAsyncBackgroundWorkerProxy
{
    /// <summary>
    /// 异步执行任务的方法
    /// </summary>
    /// <typeparam name="T">后台工作者类型</typeparam>
    /// <param name="worker">具体的后台工作者实例</param>
    /// <param name="config">任务配置</param>
    /// <returns>任务执行的任务</returns>
    Task ExecuteAsync<T>(T worker, WorkerConfig config) where T : IAsyncBackgroundWorkerDo;
}
