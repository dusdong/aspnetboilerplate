using System.Reflection;
using Abp.Dependency;
using SqlSugar;

namespace Abp.SqlSugar.Repositories;

/// <summary>
/// 默认实体约定应用器
/// </summary>
public sealed class DefaultEntityConventionApplier : IEntityConventionApplier, ITransientDependency
{
    /// <summary>
    /// 默认实例（用于非 IoC 场景的回退）
    /// </summary>
    public static DefaultEntityConventionApplier Instance { get; } = new();

    /// <summary>
    /// 构造函数
    /// </summary>
    public DefaultEntityConventionApplier()
    {
    }

    /// <inheritdoc />
    public void ApplyPrimaryKeyConvention(
        Type entityType,
        PropertyInfo property,
        EntityColumnInfo column,
        Action<PropertyInfo, EntityColumnInfo> applyIdentityConvention)
    {
        // 如果已经通过特性标记为主键，则不再处理（仅处理自增逻辑）
        if (column.IsPrimarykey)
        {
            applyIdentityConvention(property, column);
            return;
        }

        // 约定1: 属性名为 "Id" 的属性作为主键
        if (property.Name == "Id")
        {
            column.IsPrimarykey = true;
            applyIdentityConvention(property, column);
            return;
        }

        // 约定2: 属性名为 "{EntityName}Id" 的属性作为主键
        var entityName = entityType.Name;
        if (property.Name == $"{entityName}Id")
        {
            column.IsPrimarykey = true;
            applyIdentityConvention(property, column);
        }
    }
}
