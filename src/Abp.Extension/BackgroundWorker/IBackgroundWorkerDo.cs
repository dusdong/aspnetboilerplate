namespace Abp.BackgroundWorker;

/// <summary>
/// 所有的后台工作者类都应实现该接口
/// http://www.cnblogs.com/94pm/p/6803829.html
/// </summary>
public interface IBackgroundWorkerDo
{
    /// <summary>
    /// 执行具体的任务
    /// </summary>
    void DoWork();
}