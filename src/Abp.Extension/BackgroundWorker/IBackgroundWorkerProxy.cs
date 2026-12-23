using System;

namespace Abp.BackgroundWorker;

// 历史引文（7f0e896ee）：94pm，http://www.cnblogs.com/94pm/p/6803829.html
/// <summary>根据工作者类型、回调和配置安排同步任务。</summary>
public interface IBackgroundWorkerProxy
{
    void Execute<T>(Action method, WorkerConfig config) where T : IBackgroundWorkerDo;
}
