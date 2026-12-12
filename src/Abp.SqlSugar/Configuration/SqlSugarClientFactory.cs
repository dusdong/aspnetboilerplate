using System.Data.Common;
using System.Linq;
using System.Reflection;
using Abp.Dependency;
using Abp.Domain.Entities;
using Castle.Core.Logging;
using SqlSugar;

namespace Abp.SqlSugar.Configuration;

/// <summary>
/// 默认 SqlSugarClient 创建工厂
/// </summary>
public class SqlSugarClientFactory : ISqlSugarClientFactory, ITransientDependency
{
    /// <inheritdoc />
    public ISqlSugarClient CreateClient<TEntity, TPrimaryKey>(
        DbConnection connection,
        DbTransaction? transaction,
        IAbpSqlSugarConfiguration? configuration,
        ILogger logger,
        Action<PropertyInfo, EntityColumnInfo> entityService,
        Func<DbConnection, DbType> getDbType,
        Action<ISqlSugarClient> applyFilters)
        where TEntity : class, IEntity<TPrimaryKey>, new()
    {
        var effectiveDbType = ResolveDbType(connection, configuration, getDbType);

        var config = new ConnectionConfig
        {
            DbType = effectiveDbType,
            IsAutoCloseConnection = false,
            InitKeyType = InitKeyType.Attribute,
            ConnectionString = connection.ConnectionString,
            ConfigureExternalServices = new ConfigureExternalServices
            {
                EntityService = entityService
            }
        };

        var client = new SqlSugarClient(config);
        client.Ado.Connection = connection;
        if (transaction != null)
        {
            client.Ado.Transaction = transaction;
        }

        if (configuration != null && configuration.CommandTimeout > 0)
        {
            client.Ado.CommandTimeOut = configuration.CommandTimeout;
        }

        if (configuration != null && configuration.LogSqlExecution)
        {
            client.Aop.OnLogExecuting = (sql, pars) =>
            {
                if (pars != null)
                {
                    logger.Debug(sql + "\r\n" +
                                 client.Utilities.SerializeObject(pars.ToDictionary(it => it.ParameterName, it => it.Value)));
                }
                else
                {
                    logger.Debug(sql);
                }
            };
        }

        applyFilters(client);

        return client;
    }

    private static DbType ResolveDbType(
        DbConnection connection,
        IAbpSqlSugarConfiguration? configuration,
        Func<DbConnection, DbType> getDbType)
    {
        if (configuration != null && configuration.DbType != DbType.SqlServer)
        {
            return configuration.DbType;
        }

        return getDbType(connection);
    }
}
