using System;
using SqlSugar;

namespace Abp.SqlSugar.Attributes;

/// <summary>
/// SqlSugar 表映射特性扩展，支持表级主键配置
/// 继承自 SugarTable，额外支持 IsIdentity 表级设置
/// </summary>
/// <example>
/// // 使用示例：雪花ID（非自增主键）
/// [SugarTableEx("CrmBankStatement", IsIdentity = false)]
/// public class BankStatement : Entity&lt;long&gt; { }
///
/// // 使用示例：自增主键
/// [SugarTableEx("AbpUsers", IsIdentity = true)]
/// public class User : Entity&lt;int&gt; { }
///
/// // 使用示例：使用默认约定（int/long 默认自增）
/// [SugarTableEx("AbpRoles")]
/// public class Role : Entity&lt;int&gt; { }
/// </example>
[AttributeUsage(AttributeTargets.Class, Inherited = true)]
public class SugarTableExAttribute : SugarTable
{
    private bool _isIdentity;
    private bool _isIdentitySet;

    /// <summary>
    /// 主键是否为自增列（表级设置，应用于主键列）
    /// 未设置时使用默认约定（int/long 默认自增）
    /// true = 主键为自增列
    /// false = 主键为非自增列（如雪花ID）
    /// </summary>
    public bool IsIdentity
    {
        get => _isIdentity;
        set
        {
            _isIdentity = value;
            _isIdentitySet = true;
        }
    }

    /// <summary>
    /// 是否已显式设置 IsIdentity 属性
    /// </summary>
    public bool IsIdentitySet => _isIdentitySet;

    /// <summary>
    /// 初始化 SugarTableEx 特性
    /// </summary>
    /// <param name="tableName">数据库表名</param>
    public SugarTableExAttribute(string tableName) : base(tableName)
    {
    }

    /// <summary>
    /// 初始化 SugarTableEx 特性
    /// </summary>
    /// <param name="tableName">数据库表名</param>
    /// <param name="tableDescription">表描述</param>
    public SugarTableExAttribute(string tableName, string tableDescription) : base(tableName, tableDescription)
    {
    }
}
