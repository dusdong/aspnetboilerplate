using System;
using Abp.Domain.Entities;
using SqlSugar;

namespace Abp.Infrastructure.BackgroundJob
{
    [SugarTable("AbpBackgroundJobLog")]
    public class BackgroundJobLog : Entity, IMayHaveTenant
    {
        public string JobName { get; set; }

        public DateTime ExecuteTime { get; set; }

        public string Detail { get; set; }

        public bool Executed { get; set; }

        public int? TenantId { get; set; }
    }
}
