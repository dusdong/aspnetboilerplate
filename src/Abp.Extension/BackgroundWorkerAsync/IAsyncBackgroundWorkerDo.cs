using System.Threading.Tasks;

namespace Abp.BackgroundWorkerAsync;

public interface IAsyncBackgroundWorkerDo
{
    /// <summary>
    /// 执行异步任务。
    /// </summary>
    /// <returns>异步任务。</returns>
    Task DoWorkAsync();
}
