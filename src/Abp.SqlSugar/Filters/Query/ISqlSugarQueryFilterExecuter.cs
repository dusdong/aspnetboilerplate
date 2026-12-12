using Abp.Dependency;
using SqlSugar;

namespace Abp.SqlSugar.Filters.Query;

/// <summary>
/// SqlSugar 查询过滤器执行器接口
/// </summary>
public interface ISqlSugarQueryFilterExecuter : ITransientDependency
{
    /// <summary>
    /// 执行过滤器
    /// </summary>
    /// <typeparam name="TEntity">实体类型</typeparam>
    /// <param name="client">SqlSugar 客户端</param>
    void ExecuteFilters<TEntity>(ISqlSugarClient client) where TEntity : class;
}
