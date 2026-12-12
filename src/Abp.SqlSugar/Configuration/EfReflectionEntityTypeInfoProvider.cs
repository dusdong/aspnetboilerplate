using System.Reflection;
using Abp.Dependency;
using Abp.Domain.Entities;
using Abp.Orm;

namespace Abp.SqlSugar.Configuration;

/// <summary>
/// 默认 EF 反射回退实体信息提供者
/// </summary>
public class EfReflectionEntityTypeInfoProvider : IEfReflectionEntityTypeInfoProvider, ITransientDependency
{
    /// <inheritdoc />
    public bool TryGetEntityTypeInfos(
        ISecondaryOrmRegistrar registrar,
        out Type dbContextType,
        out IEnumerable<EntityTypeInfo> entityTypeInfos)
    {
        dbContextType = null!;
        entityTypeInfos = Array.Empty<EntityTypeInfo>();

        var dbContextTypeField = GetPrivateField(registrar.GetType(), "_dbContextType");
        var dbContextEntityFinderField = GetPrivateField(registrar.GetType(), "_dbContextEntityFinder");

        if (dbContextTypeField == null || dbContextEntityFinderField == null)
        {
            return false;
        }

        var dbContextTypeObj = dbContextTypeField.GetValue(registrar);
        if (dbContextTypeObj is not Type contextType)
        {
            return false;
        }

        var dbContextEntityFinder = dbContextEntityFinderField.GetValue(registrar);
        if (dbContextEntityFinder == null)
        {
            return false;
        }

        var getEntityTypeInfosMethod = dbContextEntityFinder.GetType()
            .GetMethod("GetEntityTypeInfos", new[] { typeof(Type) });
        if (getEntityTypeInfosMethod == null)
        {
            return false;
        }

        var entityTypeInfosObj = getEntityTypeInfosMethod.Invoke(dbContextEntityFinder, new object[] { contextType });
        if (entityTypeInfosObj is not IEnumerable<EntityTypeInfo> infos)
        {
            return false;
        }

        dbContextType = contextType;
        entityTypeInfos = infos;
        return true;
    }

    private static FieldInfo? GetPrivateField(Type? type, string fieldName)
    {
        if (type == null) return null;
        var field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        return field ?? GetPrivateField(type.BaseType, fieldName);
    }
}
