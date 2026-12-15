using System;
using System.Reflection;
using Abp.Dapper_Extensions.Sql;
using Engine = global::DapperExtensions;
using Mapping = global::DapperExtensions.Mapper;

namespace Abp.Dapper_Extensions;

// 经典入口登记的类型不实现新映射接口。读取其最终映射，交给同一套仓储执行。
internal static class RepositoryMapping
{
    public static void Configure(IDapperExtensionsConfiguration configuration)
    {
        Engine.Sql.ISqlDialect dialect = configuration.Dialect switch
        {
            SqliteDialect => new Engine.Sql.SqliteDialect(),
            SqlCeDialect => new Engine.Sql.SqlCeDialect(),
            SqlServerDialect => new Engine.Sql.SqlServerDialect(),
            MySqlDialect => new Engine.Sql.MySqlDialect(),
            PostgreSqlDialect => new Engine.Sql.PostgreSqlDialect(),
            OracleDialect => new Engine.Sql.OracleDialect(),
            DB2Dialect => new Engine.Sql.DB2Dialect(),
            _ => throw new NotSupportedException($"无法转换数据库方言 {configuration.Dialect.GetType()}。")
        };
        Engine.DapperExtensions.Configure(typeof(RepositoryMapper<>), configuration.MappingAssemblies, dialect);
    }
}

internal sealed class RepositoryMapper<T> : Mapping.ClassMapper<T> where T : class
{
    public RepositoryMapper()
    {
        var map = DapperExtensions.GetMap<T>();
        Schema(map.SchemaName);
        Table(map.TableName);
        foreach (var member in map.Properties)
        {
            if (member.MemberInfo is not PropertyInfo property)
            {
                if (member.Ignored) continue;
                throw new NotSupportedException($"仓储无法映射字段 {typeof(T)}.{member.Name}。");
            }

            var column = new Mapping.PropertyMap(property).Column(member.ColumnName);
            if (member.Ignored) column.Ignore();
            else if (member.IsReadOnly) column.ReadOnly();
            else column.Key(member.KeyType switch
            {
                Mapper.KeyType.Identity => Mapping.KeyType.Identity,
                Mapper.KeyType.TriggerIdentity => Mapping.KeyType.TriggerIdentity,
                Mapper.KeyType.Guid => Mapping.KeyType.Guid,
                Mapper.KeyType.Assigned => Mapping.KeyType.Assigned,
                Mapper.KeyType.SequenceIdentity => throw new NotSupportedException("仓储不支持序列标识列。"),
                _ => Mapping.KeyType.NotAKey
            });
            Properties.Add(column);
        }
    }
}
