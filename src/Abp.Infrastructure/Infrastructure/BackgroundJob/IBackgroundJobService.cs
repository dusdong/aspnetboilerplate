namespace Abp.Infrastructure.BackgroundJob
{
    public interface IBackgroundJobService
    {
        void Insert(string jobName, string detail, bool executed = true);
        void Insert(BackgroundJobLog log);
        bool CheckOnceADay(string jobName);
    }
}
