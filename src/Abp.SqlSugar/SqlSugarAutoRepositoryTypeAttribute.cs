using Abp.Domain.Repositories;
using JetBrains.Annotations;

namespace Abp.SqlSugar;

/// <summary>
/// SqlSugar 自动仓储类型特性
/// </summary>
public class SqlSugarAutoRepositoryTypeAttribute : AutoRepositoryTypesAttribute
{
    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="repositoryInterface">仓储接口类型</param>
    /// <param name="repositoryInterfaceWithPrimaryKey">带主键的仓储接口类型</param>
    /// <param name="repositoryImplementation">仓储实现类型</param>
    /// <param name="repositoryImplementationWithPrimaryKey">带主键的仓储实现类型</param>
    public SqlSugarAutoRepositoryTypeAttribute(
        [NotNull] Type repositoryInterface,
        [NotNull] Type repositoryInterfaceWithPrimaryKey,
        [NotNull] Type repositoryImplementation,
        [NotNull] Type repositoryImplementationWithPrimaryKey)
        : base(repositoryInterface, repositoryInterfaceWithPrimaryKey, repositoryImplementation, repositoryImplementationWithPrimaryKey)
    {
    }
}
