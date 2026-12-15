namespace Abp.BackgroundWorker;

/// <summary>
/// 工作任务配置
/// 每个后台工作者都应该有一个唯一的标识，执行间隔时间，这样轮询代理类才知道如何处理
/// http://www.cnblogs.com/94pm/p/6803829.html
/// </summary>
public class WorkerConfig
{
    /// <summary>
    /// Hangfire 队列名称。未配置的既有任务继续使用 default。
    /// </summary>
    public string QueueName { get; set; } = "default";

    /// <summary>
    /// 是否在应用启动时立即触发。默认关闭，避免长任务在 IIS 回收后重复启动。
    /// </summary>
    public bool TriggerOnStartup { get; set; }

    /// <summary>
    /// 轮询 Corn，用于 HangFire 后台
    /// </summary>
    public string Cron { get; set; }

    /// <summary>
    /// 轮询秒数，用于 Abp 后台
    /// </summary>
    public int IntervalSeconds { get; set; }

    /// <summary>
    /// 工作唯一编号
    /// </summary>
    public string WorkerId { get; set; }
}
