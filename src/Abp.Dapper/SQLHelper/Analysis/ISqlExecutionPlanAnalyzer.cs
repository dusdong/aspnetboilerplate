using System;
using System.Collections.Generic;
using System.Data;

namespace Abp.SQLHelper.Analysis
{
    /// <summary>
    /// SQL执行计划分析器接口
    /// </summary>
    public interface ISqlExecutionPlanAnalyzer
    {
        /// <summary>
        /// 获取SQL执行计划
        /// </summary>
        /// <param name="connection">数据库连接</param>
        /// <param name="sql">SQL语句</param>
        /// <param name="parameters">参数</param>
        /// <param name="dialectName">方言名称</param>
        /// <returns>执行计划</returns>
        SqlExecutionPlan GetExecutionPlan(IDbConnection connection, string sql, object parameters = null, string dialectName = null);

        /// <summary>
        /// 分析SQL执行计划
        /// </summary>
        /// <param name="plan">执行计划</param>
        /// <returns>分析结果</returns>
        SqlExecutionPlanAnalysisResult AnalyzePlan(SqlExecutionPlan plan);

        /// <summary>
        /// 获取优化建议
        /// </summary>
        /// <param name="analysisResult">分析结果</param>
        /// <returns>优化建议</returns>
        IEnumerable<string> GetOptimizationSuggestions(SqlExecutionPlanAnalysisResult analysisResult);
    }

    /// <summary>
    /// SQL执行计划
    /// </summary>
    public class SqlExecutionPlan
    {
        /// <summary>
        /// SQL语句
        /// </summary>
        public string Sql { get; set; }

        /// <summary>
        /// 参数
        /// </summary>
        public object Parameters { get; set; }

        /// <summary>
        /// 方言名称
        /// </summary>
        public string DialectName { get; set; }

        /// <summary>
        /// 执行计划文本
        /// </summary>
        public string PlanText { get; set; }

        /// <summary>
        /// 错误信息
        /// </summary>
        public string Error { get; set; }
    }

    /// <summary>
    /// SQL执行计划分析结果
    /// </summary>
    public class SqlExecutionPlanAnalysisResult
    {
        /// <summary>
        /// 执行计划
        /// </summary>
        public SqlExecutionPlan Plan { get; set; }

        /// <summary>
        /// 问题列表
        /// </summary>
        public List<SqlExecutionPlanIssue> Issues { get; set; }
    }

    /// <summary>
    /// SQL执行计划问题
    /// </summary>
    public class SqlExecutionPlanIssue
    {
        /// <summary>
        /// 问题类型
        /// </summary>
        public SqlExecutionPlanIssueType Type { get; set; }

        /// <summary>
        /// 严重程度
        /// </summary>
        public SqlExecutionPlanIssueSeverity Severity { get; set; }

        /// <summary>
        /// 问题描述
        /// </summary>
        public string Message { get; set; }
    }

    /// <summary>
    /// SQL执行计划问题类型
    /// </summary>
    public enum SqlExecutionPlanIssueType
    {
        /// <summary>
        /// 缺少索引
        /// </summary>
        MissingIndex,

        /// <summary>
        /// 表扫描
        /// </summary>
        TableScan,

        /// <summary>
        /// 高成本操作
        /// </summary>
        HighCost,

        /// <summary>
        /// 排序操作
        /// </summary>
        Sorting,

        /// <summary>
        /// 嵌套循环
        /// </summary>
        NestedLoops,

        /// <summary>
        /// 其他问题
        /// </summary>
        Other
    }

    /// <summary>
    /// SQL执行计划问题严重程度
    /// </summary>
    public enum SqlExecutionPlanIssueSeverity
    {
        /// <summary>
        /// 信息
        /// </summary>
        Info,

        /// <summary>
        /// 警告
        /// </summary>
        Warning,

        /// <summary>
        /// 错误
        /// </summary>
        Error
    }
}
