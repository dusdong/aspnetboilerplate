using SqlSugar;

namespace Abp.SqlSugar.Configuration
{
    /// <summary>
    /// Abp SqlSugar 配置接口
    /// </summary>
    public interface IAbpSqlSugarConfiguration
    {
        /// <summary>
        /// 是否记录 SQL 执行日志
        /// </summary>
        bool LogSqlExecution { get; set; }

        /// <summary>
        /// 是否启用软删除过滤器（默认启用）
        /// </summary>
        bool EnableSoftDeleteFilter { get; set; }

        /// <summary>
        /// 是否启用多租户过滤器（默认启用）
        /// </summary>
        bool EnableMultiTenantFilter { get; set; }

        /// <summary>
        /// 是否启用创建审计（默认启用）
        /// </summary>
        bool EnableCreationAudit { get; set; }

        /// <summary>
        /// 是否启用修改审计（默认启用）
        /// </summary>
        bool EnableModificationAudit { get; set; }

        /// <summary>
        /// 是否启用删除审计（默认启用）
        /// </summary>
        bool EnableDeletionAudit { get; set; }

        /// <summary>
        /// 数据库类型（默认 SqlServer）
        /// </summary>
        DbType DbType { get; set; }

        /// <summary>
        /// 命令超时时间（秒），默认 30 秒
        /// </summary>
        int CommandTimeout { get; set; }

        /// <summary>
        /// 是否启用 SQL 参数化（默认启用）
        /// </summary>
        bool EnableSqlParameterization { get; set; }

        /// <summary>
        /// 是否禁用 EF 私有字段反射回退（默认不禁用）
        /// 为 true 时，模块不会尝试通过 ISecondaryOrmRegistrar 反射获取实体信息，
        /// 需要项目端实现 ISqlSugarDbContextProvider。
        /// </summary>
        bool DisableEfReflectionFallback { get; set; }
    }
}
