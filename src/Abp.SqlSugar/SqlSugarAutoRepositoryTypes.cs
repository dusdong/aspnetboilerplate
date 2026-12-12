using Abp.SqlSugar.Repositories;

namespace Abp.SqlSugar;

/// <summary>
/// SqlSugar 自动仓储类型
/// </summary>
public static class SqlSugarAutoRepositoryTypes
{
    static SqlSugarAutoRepositoryTypes()
    {
        Default = new SqlSugarAutoRepositoryTypeAttribute(
            typeof(ISqlSugarRepository<>),
            typeof(ISqlSugarRepository<,>),
            typeof(SqlSugarEfRepositoryBase<,>),
            typeof(SqlSugarEfRepositoryBase<,,>)
        );
    }

    /// <summary>
    /// 默认配置
    /// </summary>
    public static SqlSugarAutoRepositoryTypeAttribute Default { get; }
}
