using System.Reflection;
using SqlSugar;

namespace Abp.SqlSugar.Repositories;

/// <summary>
/// 实体约定应用器（主键/自增约定）
/// </summary>
public interface IEntityConventionApplier
{
    /// <summary>
    /// 应用主键约定，并在需要时调用自增约定
    /// </summary>
    /// <param name="entityType">实体类型</param>
    /// <param name="property">属性信息</param>
    /// <param name="column">列信息</param>
    /// <param name="applyIdentityConvention">自增约定回调（通常指向 RepositoryBase.ApplyIdentityConvention）</param>
    void ApplyPrimaryKeyConvention(
        Type entityType,
        PropertyInfo property,
        EntityColumnInfo column,
        Action<PropertyInfo, EntityColumnInfo> applyIdentityConvention);
}
