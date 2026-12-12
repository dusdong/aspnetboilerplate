using System;
using Abp.SqlSugar.Repositories;
using Abp.Dependency;

namespace Abp.Infrastructure.BackgroundJob
{
    public class BackgroundJobService : IBackgroundJobService, ITransientDependency
    {
        #region ctor

        private readonly ISqlSugarRepository<BackgroundJobLog> _logRepository;

        public BackgroundJobService(ISqlSugarRepository<BackgroundJobLog> logRepository)
        {
            _logRepository = logRepository;
        }

        #endregion

        public void Insert(string jobName, string detail, bool executed = true)
        {
            Insert(new BackgroundJobLog()
            {
                JobName = jobName,
                Detail = detail,
                ExecuteTime = DateTime.Now,
                Executed = executed,
            });
        }

        public void Insert(BackgroundJobLog log)
        {
            _logRepository.Insert(log);
        }

        public bool CheckOnceADay(string jobName)
        {
            var time = _logRepository.Queryable()
                .Where(x => x.JobName == jobName)
                .Max(x => (DateTime?)x.ExecuteTime);
            if (!time.HasValue) return true;

            if (time.Value.Date != DateTime.Today) return true;

            _logRepository.Insert(new BackgroundJobLog()
            {
                JobName = jobName,
                ExecuteTime = DateTime.Now,
                Detail = "未通过『每天只运行一次』的检查",
                Executed = false,
            });

            return false;
        }
    }
}
