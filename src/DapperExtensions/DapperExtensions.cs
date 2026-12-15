using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Reflection;
using DapperExtensions.Sql;
using DapperExtensions.Mapper;

namespace DapperExtensions
{
    public static class DapperExtensions
    {
        private readonly static object _lock = new object();

        private static Func<IDapperExtensionsConfiguration, IDapperImplementor> _instanceFactory;
        private static IDapperImplementor _instance;
        private static IDapperExtensionsConfiguration _configuration;

        /// <summary>
        /// Gets or sets the default class mapper to use when generating class maps. If not specified, AutoClassMapper<T> is used.
        /// DapperExtensions.Configure(Type, IList<Assembly>, ISqlDialect) can be used instead to set all values at once
        /// </summary>
        public static Type DefaultMapper
        {
            get { return _configuration.DefaultMapper; }

            set { Configure(value, _configuration.MappingAssemblies, _configuration.Dialect); }
        }

        /// <summary>
        /// Gets or sets the type of sql to be generated.
        /// DapperExtensions.Configure(Type, IList<Assembly>, ISqlDialect) can be used instead to set all values at once
        /// </summary>
        public static ISqlDialect SqlDialect
        {
            get { return _configuration.Dialect; }

            set { Configure(_configuration.DefaultMapper, _configuration.MappingAssemblies, value); }
        }

        /// <summary>
        /// 获取或设置 DapperExtensions 的实现工厂。
        /// </summary>
        public static Func<IDapperExtensionsConfiguration, IDapperImplementor> InstanceFactory
        {
            get
            {
                if (_instanceFactory == null)
                {
                    _instanceFactory = config => new DapperImplementor(new SqlGeneratorImpl(config));
                }

                return _instanceFactory;
            }
            set
            {
                _instanceFactory = value;
                Configure(_configuration.DefaultMapper, _configuration.MappingAssemblies, _configuration.Dialect);
            }
        }

        /// <summary>
        /// 获取 DapperExtensions 的实现实例
        /// </summary>
        private static IDapperImplementor Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = InstanceFactory(_configuration);
                        }
                    }
                }

                return _instance;
            }
        }

        static DapperExtensions()
        {
            Configure(typeof(AutoClassMapper<>), new List<Assembly>(), new SqlServerDialect());
        }

        /// <summary>
        /// 添加映射程序集：当 POCO 所在程序集未找到映射时，会在这些程序集内继续搜索。
        /// </summary>
        /// <param name="assemblies">包含映射的程序集列表</param>
        public static void SetMappingAssemblies(IList<Assembly> assemblies)
        {
            Configure(_configuration.DefaultMapper, assemblies, _configuration.Dialect);
        }

        /// <summary>
        /// 配置 DapperExtensions。
        /// </summary>
        /// <param name="configuration">配置对象</param>
        public static void Configure(IDapperExtensionsConfiguration configuration)
        {
            _instance = null;
            _configuration = configuration;
            // 一次配置同时用于同步和异步仓储，避免异步操作回到默认方言。
            DapperAsyncExtensions.Configure(configuration);
        }

        /// <summary>
        /// 配置或替换“动态表名解析器”。
        /// </summary>
        public static void UseTableNameResolver(ITableNameResolver resolver)
        {
            if (_configuration is DapperExtensionsConfiguration cfg)
            {
                cfg.UseTableNameResolver(resolver);
                _instance = null; // rebuild Instance to pick the resolver
            }
        }

        /// <summary>
        /// 配置 DapperExtensions。
        /// </summary>
        /// <param name="defaultMapper">默认的 ClassMapper 类型</param>
        /// <param name="mappingAssemblies">包含映射的程序集列表</param>
        /// <param name="sqlDialect">SQL 方言</param>
        public static void Configure(Type defaultMapper, IList<Assembly> mappingAssemblies, ISqlDialect sqlDialect)
        {
            // 保留已设置的 TableNameResolver，避免后续调用 SetMappingAssemblies/Configure 时被重置
            var existingResolver = _configuration is null ? null : _configuration.TableNameResolver;
            var config = new DapperExtensionsConfiguration(defaultMapper, mappingAssemblies, sqlDialect);
            if (existingResolver != null)
            {
                config.UseTableNameResolver(existingResolver);
            }
            Configure(config);
        }

        /// <summary>
        /// Executes a query for the specified id, returning the data typed as per T
        /// </summary>
        public static T Get<T>(this IDbConnection connection, dynamic id, IDbTransaction transaction = null, int? commandTimeout = null) where T : class
        {
            var result = Instance.Get<T>(connection, id, transaction, commandTimeout);
            return (T)result;
        }

        /// <summary>
        /// Executes an insert query for the specified entity.
        /// </summary>
        public static void Insert<T>(this IDbConnection connection, IEnumerable<T> entities, IDbTransaction transaction = null, int? commandTimeout = null) where T : class
        {
            Instance.Insert<T>(connection, entities, transaction, commandTimeout);
        }

        /// <summary>
        /// Executes an insert query for the specified entity, returning the primary key.
        /// If the entity has a single key, just the value is returned.
        /// If the entity has a composite key, an IDictionary&lt;string, object&gt; is returned with the key values.
        /// The key value for the entity will also be updated if the KeyType is a Guid or Identity.
        /// </summary>
        public static dynamic Insert<T>(this IDbConnection connection, T entity, IDbTransaction transaction = null, int? commandTimeout = null, bool setIdentityInsertOn = false) where T : class
        {
            return Instance.Insert<T>(connection, entity, transaction, commandTimeout, setIdentityInsertOn);
        }

        /// <summary>
        /// Executes an update query for the specified entity.
        /// </summary>
        public static bool Update<T>(this IDbConnection connection, T entity, IDbTransaction transaction = null, int? commandTimeout = null, bool ignoreAllKeyProperties = false) where T : class
        {
            return Instance.Update<T>(connection, entity, transaction, commandTimeout, ignoreAllKeyProperties);
        }

        /// <summary>
        /// Executes a delete query for the specified entity.
        /// </summary>
        public static bool Delete<T>(this IDbConnection connection, T entity, IDbTransaction transaction = null, int? commandTimeout = null) where T : class
        {
            return Instance.Delete<T>(connection, entity, transaction, commandTimeout);
        }

        /// <summary>
        /// Executes a delete query using the specified predicate.
        /// </summary>
        public static bool Delete<T>(this IDbConnection connection, object predicate, IDbTransaction transaction = null, int? commandTimeout = null) where T : class
        {
            return Instance.Delete<T>(connection, predicate, transaction, commandTimeout);
        }

        /// <summary>
        /// Executes a select query using the specified predicate, returning an IEnumerable data typed as per T.
        /// </summary>
        public static IEnumerable<T> GetList<T>(this IDbConnection connection, object predicate = null, IList<ISort> sort = null, IDbTransaction transaction = null, int? commandTimeout = null, bool buffered = false) where T : class
        {
            return Instance.GetList<T>(connection, predicate, sort, transaction, commandTimeout, buffered);
        }

        public static IEnumerable<T> GetList<T>(this IDbConnection connection, string whereBy, string orderBy, IDictionary<string, object> parameters, IDbTransaction transaction = null, int? commandTimeout = null, bool buffered = false) where T : class
        {
            return Instance.GetList<T>(connection, whereBy, orderBy, parameters, transaction, commandTimeout, buffered);
        }

        public static IEnumerable<TAny> GetList<TAny>(this IDbConnection connection, string tableName, string selectColumns, string whereBy, string orderBy, IDictionary<string, object> parameters, IDbTransaction transaction = null, int? commandTimeout = null, bool buffered = false)
        {
            return Instance.GetList<TAny>(connection, tableName, selectColumns, whereBy, orderBy, parameters, transaction, commandTimeout, buffered);
        }

        /// <summary>
        /// Executes a select query using the specified predicate, returning an IEnumerable data typed as per T.
        /// Data returned is dependent upon the specified page and resultsPerPage.
        /// </summary>
        public static IEnumerable<T> GetPage<T>(this IDbConnection connection, object predicate, IList<ISort> sort, int page, int resultsPerPage, IDbTransaction transaction = null, int? commandTimeout = null, bool buffered = false) where T : class
        {
            return Instance.GetPage<T>(connection, predicate, sort, page, resultsPerPage, transaction, commandTimeout, buffered);
        }

        public static IEnumerable<T> GetPage<T>(this IDbConnection connection, string whereBy, string orderBy, int page, int resultsPerPage, IDictionary<string, object> parameters, IDbTransaction transaction = null, int? commandTimeout = null, bool buffered = false) where T : class
        {
            return Instance.GetPage<T>(connection, whereBy, orderBy, page, resultsPerPage, parameters, transaction, commandTimeout, buffered);
        }

        public static IEnumerable<TAny> GetPage<TAny>(this IDbConnection connection, string tableName, string selectColumns, string whereBy, string orderBy, int page, int resultsPerPage, IDictionary<string, object> parameters, IDbTransaction transaction = null, int? commandTimeout = null, bool buffered = false)
        {
            return Instance.GetPage<TAny>(connection, tableName, selectColumns, whereBy, orderBy, page, resultsPerPage, parameters, transaction, commandTimeout, buffered);
        }

        /// <summary>
        /// Executes a select query using the specified predicate, returning an IEnumerable data typed as per T.
        /// Data returned is dependent upon the specified firstResult and maxResults.
        /// </summary>
        public static IEnumerable<T> GetSet<T>(this IDbConnection connection, object predicate, IList<ISort> sort, int firstResult, int maxResults, IDbTransaction transaction = null, int? commandTimeout = null, bool buffered = false) where T : class
        {
            return Instance.GetSet<T>(connection, predicate, sort, firstResult, maxResults, transaction, commandTimeout, buffered);
        }

        /// <summary>
        /// Executes a query using the specified predicate, returning an integer that represents the number of rows that match the query.
        /// </summary>
        public static int Count<T>(this IDbConnection connection, object predicate, IDbTransaction transaction = null, int? commandTimeout = null) where T : class
        {
            return Instance.Count<T>(connection, predicate, transaction, commandTimeout);
        }

        /// <summary>
        /// Executes a select query for multiple objects, returning IMultipleResultReader for each predicate.
        /// </summary>
        public static IMultipleResultReader GetMultiple(this IDbConnection connection, GetMultiplePredicate predicate, IDbTransaction transaction = null, int? commandTimeout = null)
        {
            return Instance.GetMultiple(connection, predicate, transaction, commandTimeout);
        }

        /// <summary>
        /// Gets the appropriate mapper for the specified type T.
        /// If the mapper for the type is not yet created, a new mapper is generated from the mapper type specifed by DefaultMapper.
        /// </summary>
        public static IClassMapper GetMap<T>() where T : class
        {
            return Instance.SqlGenerator.Configuration.GetMap<T>();
        }

        /// <summary>
        /// Clears the ClassMappers for each type.
        /// </summary>
        public static void ClearCache()
        {
            Instance.SqlGenerator.Configuration.ClearCache();
        }

        /// <summary>
        /// Generates a COMB Guid which solves the fragmented index issue.
        /// </summary>
        public static Guid GetNextGuid()
        {
            return Instance.SqlGenerator.Configuration.GetNextGuid();
        }

        #region 扩展

        public static string GetTableName<T>() where T : class
        {
            var classMap = Instance.SqlGenerator.Configuration.GetMap<T>();

            return Instance.SqlGenerator.GetTableName(classMap);
        }

        /// <summary>
        /// 批量插入功能
        /// </summary>
        public static void InsertBulk<T>(this IDbConnection conn, IEnumerable<T> entityList, IDbTransaction transaction = null) where T : class
        {
            var tran = (SqlTransaction)transaction;
            using (var bulkCopy = new SqlBulkCopy(conn as SqlConnection, SqlBulkCopyOptions.TableLock, tran))
            {
                var classMap = Instance.SqlGenerator.Configuration.GetMap<T>();

                bulkCopy.BatchSize = entityList.Count();
                bulkCopy.DestinationTableName = Instance.SqlGenerator.GetTableName(classMap);

                var table = new DataTable();

                var props = classMap.Properties.Where(x => x.Ignored == false).ToArray();
                foreach (var propertyInfo in props)
                {
                    bulkCopy.ColumnMappings.Add(propertyInfo.Name, propertyInfo.Name);
                    table.Columns.Add(propertyInfo.Name, Nullable.GetUnderlyingType(propertyInfo.PropertyInfo.PropertyType) ?? propertyInfo.PropertyInfo.PropertyType);
                }

                var values = new object[props.Count()];
                foreach (var itemm in entityList)
                {
                    for (var i = 0; i < values.Length; i++)
                    {
                        values[i] = props[i].PropertyInfo.GetValue(itemm, null);
                    }

                    table.Rows.Add(values);
                }

                bulkCopy.WriteToServer(table);
            }
        }

        #endregion

        /// <summary>
        /// 根据映射类生成 SELECT 语句的列部分
        /// </summary>
        /// <typeparam name="T">映射的实体类型</typeparam>
        /// <returns>生成的列选择部分字符串</returns>
        public static string BuildSelectColumns<T>() where T : class
        {
            // 获取实体类的映射配置
            var classMap = GetMap<T>();

            // 使用 SqlGeneratorImpl 的 BuildSelectColumns 方法
            return Instance.SqlGenerator.BuildSelectColumns(classMap);
        }
    }
}
