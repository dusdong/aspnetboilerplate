using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Abp.Dependency;

namespace Abp.Application.AuditLog;

/// <summary>
/// 审计日志历史数据查询接口的空实现
/// 当项目没有引入 Abp.ETL.Auditing 类库时使用此实现
/// </summary>
public class NullAuditLogArchiveRepository : IAuditLogArchiveRepository, ITransientDependency
{
    /// <summary>
    /// 获取归档的审计日志列表 - 空实现，返回空列表
    /// </summary>
    public Task<List<Auditing.AuditLog>> GetAuditLogsAsync(
        DateTime startDate,
        DateTime endDate,
        string userName = null,
        string serviceName = null,
        string methodName = null,
        string browserInfo = null,
        int? minExecutionDuration = null,
        int? maxExecutionDuration = null,
        bool? hasException = null,
        int? maxResultCount = null,
        int? skipCount = null,
        string sorting = null,
        CancellationToken cancellationToken = default)
    {
        // 返回空列表
        return Task.FromResult(new List<Auditing.AuditLog>());
    }

    /// <summary>
    /// 获取归档的审计日志数量 - 空实现，返回0
    /// </summary>
    public Task<int> GetAuditLogsCountAsync(
        DateTime startDate,
        DateTime endDate,
        string userName = null,
        string serviceName = null,
        string methodName = null,
        string browserInfo = null,
        int? minExecutionDuration = null,
        int? maxExecutionDuration = null,
        bool? hasException = null,
        CancellationToken cancellationToken = default)
    {
        // 返回0
        return Task.FromResult(0);
    }

    /// <summary>
    /// 获取审计日志保留月数 - 空实现，返回永久保留
    /// </summary>
    public int GetRetentionMonths()
    {
        return int.MaxValue;
    }
}
