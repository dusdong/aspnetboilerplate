using System;
using System.Collections.Generic;
using System.Linq;
using DapperExtensions;
using DapperExtensions.Sql;
using Classic = Abp.Dapper_Extensions.Predicate;

namespace Abp.Dapper.Filters.Query;

// 过滤器仍可由原应用实现。普通条件使用仓储当前的方言、列和动态表名。
internal sealed class RepositoryPredicate(Classic.IPredicate predicate) : IPredicate
{
    public static IPredicate Convert<TEntity>(Classic.IPredicate predicate) where TEntity : class
    {
        return predicate switch
        {
            null => null,
            Classic.IPredicateGroup group => new PredicateGroup
            {
                Operator = group.Operator == Classic.GroupOperator.And ? GroupOperator.And : GroupOperator.Or,
                Predicates = group.Predicates.Select(Convert<TEntity>).ToList()
            },
            Classic.FieldPredicate<TEntity> field when field.DatabaseFunction == Classic.DatabaseFunction.None &&
                Enum.TryParse<Operator>(field.Operator.ToString(), out var op) => new FieldPredicate<TEntity>
            {
                PropertyName = field.PropertyName,
                Value = field.Value,
                Operator = op,
                Not = field.Not
            },
            _ => new RepositoryPredicate(predicate)
        };
    }

    public string GetSql(ISqlGenerator generator, IDictionary<string, object> parameters)
        => predicate.GetSql(Abp.Dapper_Extensions.DapperExtensions.CreateGenerator(), parameters, isDml: true);
}
