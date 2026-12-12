using System.Data.Common;
using System.Reflection;
using Abp.Domain.Entities;
using Castle.Core.Logging;
using SqlSugar;

namespace Abp.SqlSugar.Configuration;

/// <summary>
/// SqlSugar 客户端创建工厂
/// </summary>
public interface ISqlSugarClientFactory
{
    /// <summary>
    /// 创建 SqlSugarClient
    /// </summary>
    /// <typeparam name="TEntity">实体类型</typeparam>
    /// <typeparam name="TPrimaryKey">主键类型</typeparam>
    /// <param name="connection">数据库连接</param>
    /// <param name="transaction">当前事务</param>
    /// <param name="configuration">SqlSugar 配置</param>
    /// <param name="logger">日志</param>
    /// <param name="entityService">实体列服务（约定/主键等）</param>
    /// <param name="getDbType">数据库类型推断函数</param>
    /// <param name="applyFilters">过滤器应用回调</param>
    /// <returns>SqlSugarClient</returns>
    ISqlSugarClient CreateClient<TEntity, TPrimaryKey>(
        DbConnection connection,
        DbTransaction? transaction,
        IAbpSqlSugarConfiguration? configuration,
        ILogger logger,
        Action<PropertyInfo, EntityColumnInfo> entityService,
        Func<DbConnection, DbType> getDbType,
        Action<ISqlSugarClient> applyFilters)
        where TEntity : class, IEntity<TPrimaryKey>, new();
}
