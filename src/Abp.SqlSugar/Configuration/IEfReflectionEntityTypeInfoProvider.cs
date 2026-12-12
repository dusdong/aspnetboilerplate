using Abp.Domain.Entities;
using Abp.Orm;

namespace Abp.SqlSugar.Configuration;

/// <summary>
/// EF 反射回退实体信息提供者
/// </summary>
public interface IEfReflectionEntityTypeInfoProvider
{
    /// <summary>
    /// 尝试从 ISecondaryOrmRegistrar 反射获取 DbContext 类型与实体信息
    /// </summary>
    bool TryGetEntityTypeInfos(
        ISecondaryOrmRegistrar registrar,
        out Type dbContextType,
        out IEnumerable<EntityTypeInfo> entityTypeInfos);
}
