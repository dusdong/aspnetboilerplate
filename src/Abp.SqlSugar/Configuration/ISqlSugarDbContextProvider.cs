using Abp.Domain.Entities;

namespace Abp.SqlSugar.Configuration;

/// <summary>
/// SqlSugar DbContext 提供者接口
/// 项目端实现此接口以提供 DbContext 类型和实体信息，避免使用反射
/// </summary>
public interface ISqlSugarDbContextProvider
{
    /// <summary>
    /// 获取 DbContext 类型
    /// </summary>
    Type DbContextType { get; }

    /// <summary>
    /// 获取所有实体类型信息
    /// </summary>
    /// <returns>实体类型信息集合</returns>
    IEnumerable<EntityTypeInfo> GetEntityTypeInfos();
}
