using System;

namespace Abp.BackgroundWorker;

/// <summary>
/// 代替后台工作者类执行其DoWork方法，所有轮询调度类都应该实现该接口
/// http://www.cnblogs.com/94pm/p/6803829.html
/// </summary>
public interface IBackgroundWorkerProxy
{
    /// <summary>
    /// 执行
    /// </summary>
    /// <param name="method"></param>
    /// <param name="config"></param>
    void Execute<T>(Action method, WorkerConfig config) where T : IBackgroundWorkerDo;
}