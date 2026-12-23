namespace Abp.BackgroundWorker;

// 历史引文（7f0e896ee）：94pm，http://www.cnblogs.com/94pm/p/6803829.html
/// <summary>周期代理使用秒数，Hangfire 代理使用作业标识、计划和队列。</summary>
public class WorkerConfig
{
    public string QueueName { get; set; } = "default";
    public bool TriggerOnStartup { get; set; }
    public string Cron { get; set; }
    public int IntervalSeconds { get; set; }
    public string WorkerId { get; set; }
}
