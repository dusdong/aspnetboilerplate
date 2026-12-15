using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Abp.Application.AuditLog;

/// <summary>
/// 审计日志历史数据查询接口
/// </summary>
public interface IAuditLogArchiveRepository
{
    /// <summary>
    /// 获取归档的审计日志列表
    /// </summary>
    Task<List<Auditing.AuditLog>> GetAuditLogsAsync(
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
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 获取归档的审计日志数量
    /// </summary>
    Task<int> GetAuditLogsCountAsync(
        DateTime startDate,
        DateTime endDate,
        string userName = null,
        string serviceName = null,
        string methodName = null,
        string browserInfo = null,
        int? minExecutionDuration = null,
        int? maxExecutionDuration = null,
        bool? hasException = null,
        CancellationToken cancellationToken = default);

        /// <summary>
        /// 获取审计日志保留月数
        /// </summary>
        int GetRetentionMonths();
    }
