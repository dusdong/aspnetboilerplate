using System;
using System.Collections.Generic;

namespace Abp.SQLHelper.Monitoring
{
    /// <summary>
    /// SQL执行监控接口
    /// </summary>
    public interface ISqlExecutionMonitor
    {
        /// <summary>
        /// 开始监控SQL执行
        /// </summary>
        /// <param name="sql">SQL语句</param>
        /// <param name="parameters">参数</param>
        /// <returns>监控上下文</returns>
        ISqlExecutionContext BeginExecution(string sql, object parameters = null);

        /// <summary>
        /// 结束SQL执行监控
        /// </summary>
        /// <param name="context">监控上下文</param>
        /// <param name="rowCount">影响的行数</param>
        /// <param name="exception">异常信息</param>
        void EndExecution(ISqlExecutionContext context, int rowCount = 0, Exception exception = null);

        /// <summary>
        /// 获取SQL执行统计信息
        /// </summary>
        /// <returns>执行统计信息列表</returns>
        IEnumerable<SqlExecutionInfo> GetExecutionInfos();

        /// <summary>
        /// 获取慢查询记录
        /// </summary>
        /// <param name="sql">SQL语句（可选）</param>
        /// <param name="top">返回记录数量</param>
        /// <returns>慢查询记录列表</returns>
        IEnumerable<SqlExecutionRecord> GetSlowQueries(string sql = null, int top = 100);

        /// <summary>
        /// 获取总执行次数
        /// </summary>
        /// <returns>总执行次数</returns>
        long GetTotalExecutions();

        /// <summary>
        /// 获取慢查询次数
        /// </summary>
        /// <returns>慢查询次数</returns>
        long GetSlowExecutions();

        /// <summary>
        /// 清除监控数据
        /// </summary>
        void Clear();

        /// <summary>
        /// 设置慢查询阈值
        /// </summary>
        /// <param name="thresholdMs">阈值（毫秒）</param>
        void SetSlowQueryThreshold(int thresholdMs);
    }

    /// <summary>
    /// SQL执行上下文接口
    /// </summary>
    public interface ISqlExecutionContext : IDisposable
    {
    }
}
