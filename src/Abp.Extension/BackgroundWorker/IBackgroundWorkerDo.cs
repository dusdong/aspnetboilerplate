namespace Abp.BackgroundWorker;

// 历史引文（7f0e896ee）：94pm，http://www.cnblogs.com/94pm/p/6803829.html
/// <summary>供同步调度器调用的单次工作。</summary>
public interface IBackgroundWorkerDo
{
    void DoWork();
}
