using SqlSugar;

namespace Abp.SqlSugar.Configuration
{
    /// <summary>
    /// Abp SqlSugar 配置实现
    /// </summary>
    public class AbpSqlSugarConfiguration : IAbpSqlSugarConfiguration
    {
        /// <summary>
        /// 是否记录 SQL 执行日志
        /// </summary>
        public bool LogSqlExecution { get; set; }

        /// <summary>
        /// 是否启用软删除过滤器（默认启用）
        /// </summary>
        public bool EnableSoftDeleteFilter { get; set; } = true;

        /// <summary>
        /// 是否启用多租户过滤器（默认启用）
        /// </summary>
        public bool EnableMultiTenantFilter { get; set; } = true;

        /// <summary>
        /// 是否启用创建审计（默认启用）
        /// </summary>
        public bool EnableCreationAudit { get; set; } = true;

        /// <summary>
        /// 是否启用修改审计（默认启用）
        /// </summary>
        public bool EnableModificationAudit { get; set; } = true;

        /// <summary>
        /// 是否启用删除审计（默认启用）
        /// </summary>
        public bool EnableDeletionAudit { get; set; } = true;

        /// <summary>
        /// 数据库类型（默认 SqlServer）
        /// </summary>
        public DbType DbType { get; set; } = DbType.SqlServer;

        /// <summary>
        /// 命令超时时间（秒），默认 30 秒
        /// </summary>
        public int CommandTimeout { get; set; } = 30;

        /// <summary>
        /// 是否启用 SQL 参数化（默认启用）
        /// </summary>
        public bool EnableSqlParameterization { get; set; } = true;

        /// <summary>
        /// 是否禁用 EF 私有字段反射回退（默认不禁用）
        /// </summary>
        public bool DisableEfReflectionFallback { get; set; } = false;
    }
}
