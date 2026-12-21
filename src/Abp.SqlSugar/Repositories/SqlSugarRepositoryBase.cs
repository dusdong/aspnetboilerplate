using System.Data.Common;
using System.Linq.Expressions;
using Abp.Data;
using Abp.Dependency;
using Abp.Domain.Entities;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Uow;
using Abp.Events.Bus.Entities;
using Abp.MultiTenancy;
using Abp.Reflection.Extensions;
using Abp.SqlSugar.Filters.Action;
using Abp.SqlSugar.Filters.Query;
using Castle.Core.Logging;
using Abp.SqlSugar.Configuration;
using SqlSugar;
using System.Text.RegularExpressions;

namespace Abp.SqlSugar.Repositories;

/// <summary>
/// SqlSugar 仓储基类
/// </summary>
/// <typeparam name="TEntity">实体类型</typeparam>
/// <typeparam name="TPrimaryKey">主键类型</typeparam>
public class SqlSugarRepositoryBase<TEntity, TPrimaryKey> : ISqlSugarRepository<TEntity, TPrimaryKey>, ITransientDependency
    where TEntity : class, IEntity<TPrimaryKey>, new()
{
    /// <summary>
    /// 多租户侧（Host/Tenant）
    /// </summary>
    public static MultiTenancySides? MultiTenancySide { get; private set; }

    static SqlSugarRepositoryBase()
    {
        var attr = typeof(TEntity).GetSingleAttributeOfTypeOrBaseTypesOrNull<MultiTenancySideAttribute>();
        if (attr != null)
        {
            MultiTenancySide = attr.Side;
        }
    }

    private readonly IActiveTransactionProvider _activeTransactionProvider;
    private readonly ICurrentUnitOfWorkProvider _currentUnitOfWorkProvider;
    private readonly ISqlSugarActionFilterExecuter _actionFilterExecuter;
    private readonly ISqlSugarQueryFilterExecuter _queryFilterExecuter;
    private ISqlSugarClient? _sqlSugarClient;
    private DbConnection? _cachedConnection;
    private DbTransaction? _cachedTransaction;

    /// <summary>
    /// 日志记录器
    /// </summary>
    public ILogger Logger { get; set; }

    /// <summary>
    /// SqlSugar 配置
    /// </summary>
    public IAbpSqlSugarConfiguration? SqlSugarConfiguration { get; set; }

    /// <summary>
    /// SqlSugar 客户端工厂（可由外部替换）
    /// </summary>
    public ISqlSugarClientFactory? SqlSugarClientFactory { get; set; }

    /// <summary>
    /// 实体约定应用器（主键/自增约定）
    /// </summary>
    public IEntityConventionApplier? EntityConventionApplier { get; set; }

    /// <summary>
    /// 实体变更事件辅助器
    /// </summary>
    public IEntityChangeEventHelper EntityChangeEventHelper { get; set; }

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="activeTransactionProvider">活动事务提供者</param>
    /// <param name="currentUnitOfWorkProvider">当前工作单元提供者</param>
    /// <param name="actionFilterExecuter">操作过滤器执行器</param>
    /// <param name="queryFilterExecuter">查询过滤器执行器</param>
    public SqlSugarRepositoryBase(
        IActiveTransactionProvider activeTransactionProvider,
        ICurrentUnitOfWorkProvider currentUnitOfWorkProvider,
        ISqlSugarActionFilterExecuter actionFilterExecuter,
        ISqlSugarQueryFilterExecuter queryFilterExecuter)
    {
        _activeTransactionProvider = activeTransactionProvider;
        _currentUnitOfWorkProvider = currentUnitOfWorkProvider;
        _actionFilterExecuter = actionFilterExecuter;
        _queryFilterExecuter = queryFilterExecuter;

        EntityChangeEventHelper = NullEntityChangeEventHelper.Instance;
        Logger = NullLogger.Instance;
    }

    /// <summary>
    /// 获取 SqlSugar 客户端实例（延迟初始化，同一工作单元内复用）
    /// 当连接或事务发生变化时，会自动更新客户端的连接和事务
    /// </summary>
    public ISqlSugarClient SqlSugarClient
    {
        get
        {
            var args = CreateActiveTransactionProviderArgs();
            var connection = (DbConnection)_activeTransactionProvider.GetActiveConnection(args);
            var transaction = (DbTransaction?)_activeTransactionProvider.GetActiveTransaction(args);

            // 如果客户端不存在，或者连接/事务发生变化，需要重新创建或更新
            if (_sqlSugarClient == null)
            {
                _sqlSugarClient = CreateSqlSugarClient(connection, transaction);
                _cachedConnection = connection;
                _cachedTransaction = transaction;
            }
            else if (!ReferenceEquals(_cachedConnection, connection) || !ReferenceEquals(_cachedTransaction, transaction))
            {
                // 连接或事务发生变化，更新客户端的连接和事务
                _sqlSugarClient.Ado.Connection = connection;
                _sqlSugarClient.Ado.Transaction = transaction;
                _cachedConnection = connection;
                _cachedTransaction = transaction;
            }

            return _sqlSugarClient;
        }
    }

    /// <summary>
    /// 获取 ADO 对象，用于执行原生 SQL 查询和存储过程
    /// </summary>
    public IAdo Ado => SqlSugarClient.Ado;

    private ISqlSugarClient CreateSqlSugarClient(DbConnection connection, DbTransaction? transaction)
    {
        var factory = SqlSugarClientFactory ?? new SqlSugarClientFactory();
        return factory.CreateClient<TEntity, TPrimaryKey>(
            connection,
            transaction,
            SqlSugarConfiguration,
            Logger,
            (property, column) =>
            {
                // Skip ignored columns - setting IsPrimarykey on ignored columns causes NullReferenceException
                // because ignored columns have null DbColumnName, and GetPrimaryKeys().Select(it => it.ToLower()) fails
                if (column.IsIgnore)
                {
                    return;
                }

                ApplyPrimaryKeyConvention(property, column);
            },
            GetDbType,
            ApplyFilters);
    }

    /// <summary>
    /// 创建活动事务提供者参数
    /// </summary>
    /// <returns>参数</returns>
    protected virtual ActiveTransactionProviderArgs CreateActiveTransactionProviderArgs()
    {
        return new ActiveTransactionProviderArgs
        {
            {"ContextType", typeof(TEntity) },
            {"MultiTenancySide", MultiTenancySide ?? Abp.MultiTenancy.MultiTenancySides.Tenant }
        };
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, global::SqlSugar.DbType> _dbTypeCache
        = new System.Collections.Concurrent.ConcurrentDictionary<Type, global::SqlSugar.DbType>();

    /// <summary>
    /// 根据连接获取数据库类型
    /// </summary>
    /// <param name="connection">数据库连接</param>
    /// <returns>SqlSugar 数据库类型</returns>
    protected virtual global::SqlSugar.DbType GetDbType(DbConnection connection)
    {
        return _dbTypeCache.GetOrAdd(connection.GetType(), type =>
        {
            var name = type.Name;
            // NpgsqlConnection 也包含不区分大小写的 SqlConnection。
            if (name.Contains("Npgsql", StringComparison.OrdinalIgnoreCase)) return global::SqlSugar.DbType.PostgreSQL;
            if (name.Contains("SqlConnection", StringComparison.OrdinalIgnoreCase)) return global::SqlSugar.DbType.SqlServer;
            if (name.Contains("MySql", StringComparison.OrdinalIgnoreCase)) return global::SqlSugar.DbType.MySql;
            if (name.Contains("Oracle", StringComparison.OrdinalIgnoreCase)) return global::SqlSugar.DbType.Oracle;
            if (name.Contains("Sqlite", StringComparison.OrdinalIgnoreCase)) return global::SqlSugar.DbType.Sqlite;

            // Default fallback
            return global::SqlSugar.DbType.SqlServer;
        });
    }

    /// <summary>
    /// 应用过滤器
    /// </summary>
    /// <param name="client">SqlSugar 客户端</param>
    protected virtual void ApplyFilters(ISqlSugarClient client)
    {
        _queryFilterExecuter.ExecuteFilters<TEntity>(client);
    }

    /// <summary>
    /// 智能主键约定
    /// 支持以下约定：
    /// 1. 属性名为 "Id" 的属性作为主键
    /// 2. 属性名为 "{EntityName}Id" 的属性作为主键（如 DepartmentId）
    /// 3. int/long 类型的主键默认为自增
    /// 4. Guid 类型的主键不设置自增
    /// </summary>
    /// <param name="property">属性信息</param>
    /// <param name="column">列信息</param>
    protected virtual void ApplyPrimaryKeyConvention(System.Reflection.PropertyInfo property, EntityColumnInfo column)
    {
        var applier = EntityConventionApplier ?? DefaultEntityConventionApplier.Instance;
        applier.ApplyPrimaryKeyConvention(typeof(TEntity), property, column, ApplyIdentityConvention);
    }

    /// <summary>
    /// 应用自增约定
    /// 优先级：SugarColumn特性 > SugarTableEx.IsIdentity > 类型约定
    /// </summary>
    /// <param name="property">属性信息</param>
    /// <param name="column">列信息</param>
    protected virtual void ApplyIdentityConvention(System.Reflection.PropertyInfo property, EntityColumnInfo column)
    {
        // 如果已经通过 SugarColumn 特性设置了自增，则不再处理
        if (column.IsIdentity)
        {
            return;
        }

        // 检查 SugarTableEx 特性的 IsIdentity 设置（表级配置）
        var sugarTableExAttr = typeof(TEntity).GetCustomAttributes(typeof(Attributes.SugarTableExAttribute), true)
            .FirstOrDefault() as Attributes.SugarTableExAttribute;
        if (sugarTableExAttr?.IsIdentitySet == true)
        {
            column.IsIdentity = sugarTableExAttr.IsIdentity;
            return;
        }

        // 默认约定：int/long 类型的主键默认为自增
        if (property.PropertyType == typeof(int) || property.PropertyType == typeof(long))
        {
            column.IsIdentity = true;
        }
        // Guid 类型的主键不设置自增（由应用层生成）
        // string 类型的主键不设置自增（由应用层生成）
    }

    /// <summary>
    /// 获取当前租户ID
    /// </summary>
    /// <returns>租户ID</returns>
    protected virtual int? GetCurrentTenantId()
    {
        return _currentUnitOfWorkProvider.Current?.GetTenantId();
    }

    /// <summary>
    /// 获取 SqlSugar 查询对象
    /// </summary>
    /// <returns>查询对象</returns>
    public ISugarQueryable<TEntity> Queryable()
    {
        return SqlSugarClient.Queryable<TEntity>();
    }

    /// <summary>
    /// 获取 SqlSugar 更新对象
    /// </summary>
    /// <returns>更新对象</returns>
    public IUpdateable<TEntity> Updateable()
    {
        return SqlSugarClient.Updateable<TEntity>();
    }

    /// <summary>
    /// 获取 SqlSugar 删除对象
    /// </summary>
    /// <returns>删除对象</returns>
    public IDeleteable<TEntity> Deleteable()
    {
        return SqlSugarClient.Deleteable<TEntity>();
    }

    /// <summary>
    /// 获取 SqlSugar 插入对象
    /// </summary>
    /// <param name="entity">实体</param>
    /// <returns>插入对象</returns>
    public IInsertable<TEntity> Insertable(TEntity entity)
    {
        return SqlSugarClient.Insertable(entity);
    }

    /// <summary>
    /// 获取 SqlSugar 插入对象 (批量)
    /// </summary>
    /// <param name="entities">实体列表</param>
    /// <returns>插入对象</returns>
    public IInsertable<TEntity> Insertable(List<TEntity> entities)
    {
        return SqlSugarClient.Insertable(entities);
    }

    // IRepository Implementation
    /// <inheritdoc/>
    public TEntity Get(TPrimaryKey id) => GetAsync(id).GetAwaiter().GetResult();

    /// <inheritdoc/>
    public async Task<TEntity> GetAsync(TPrimaryKey id)
    {
        var entity = await FirstOrDefaultAsync(id);
        if (entity == null)
        {
            throw new EntityNotFoundException(typeof(TEntity), id);
        }
        return entity;
    }

    /// <inheritdoc/>
    public TEntity? FirstOrDefault(TPrimaryKey id) => FirstOrDefaultAsync(id).GetAwaiter().GetResult();

    /// <inheritdoc/>
    public async Task<TEntity?> FirstOrDefaultAsync(TPrimaryKey id)
    {
        if (EqualityComparer<TPrimaryKey>.Default.Equals(id, default))
        {
            return default;
        }
        return await SqlSugarClient.Queryable<TEntity>().Where(CreateIdEqualityExpression(id)).FirstAsync();
    }

    /// <inheritdoc/>
    public TEntity? FirstOrDefault(Expression<Func<TEntity, bool>> predicate) => FirstOrDefaultAsync(predicate).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate) => await SqlSugarClient.Queryable<TEntity>().Where(predicate).FirstAsync();

    private Expression<Func<TEntity, bool>> CreateIdEqualityExpression(TPrimaryKey id)
    {
        var parameter = Expression.Parameter(typeof(TEntity), "x");
        var property = Expression.Property(parameter, "Id");
        var constant = Expression.Constant(id, typeof(TPrimaryKey));
        var equal = Expression.Equal(property, constant);
        return Expression.Lambda<Func<TEntity, bool>>(equal, parameter);
    }


    /// <inheritdoc/>
    public TPrimaryKey InsertAndGetId(TEntity entity) => InsertAndGetIdAsync(entity).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task<TPrimaryKey> InsertAndGetIdAsync(TEntity entity)
    {
        EntityChangeEventHelper.TriggerEntityCreatingEvent(entity);
        _actionFilterExecuter.ExecuteCreationAuditFilter<TEntity, TPrimaryKey>(entity);
        var result = await SqlSugarClient.Insertable(entity).ExecuteReturnEntityAsync();
        EntityChangeEventHelper.TriggerEntityCreatedEventOnUowCompleted(entity);
        return result.Id;
    }

    /// <inheritdoc/>
    public TEntity InsertOrUpdate(TEntity entity) => InsertOrUpdateAsync(entity).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task<TEntity> InsertOrUpdateAsync(TEntity entity)
    {
        _actionFilterExecuter.ExecuteCreationAuditFilter<TEntity, TPrimaryKey>(entity);
        _actionFilterExecuter.ExecuteModificationAuditFilter<TEntity, TPrimaryKey>(entity);
        await SqlSugarClient.Storageable(entity).ExecuteCommandAsync();
        return entity;
    }

    /// <inheritdoc/>
    public TPrimaryKey InsertOrUpdateAndGetId(TEntity entity) => InsertOrUpdateAndGetIdAsync(entity).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task<TPrimaryKey> InsertOrUpdateAndGetIdAsync(TEntity entity)
    {
        _actionFilterExecuter.ExecuteCreationAuditFilter<TEntity, TPrimaryKey>(entity);
        _actionFilterExecuter.ExecuteModificationAuditFilter<TEntity, TPrimaryKey>(entity);
        await SqlSugarClient.Storageable(entity).ExecuteCommandAsync();
        return entity.Id;
    }

    /// <inheritdoc/>
    public TEntity Insert(TEntity entity) => InsertAsync(entity).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task<TEntity> InsertAsync(TEntity entity)
    {
        EntityChangeEventHelper.TriggerEntityCreatingEvent(entity);
        _actionFilterExecuter.ExecuteCreationAuditFilter<TEntity, TPrimaryKey>(entity);

        // 通过 SqlSugar 元数据检测主键是否为自增列
        var entityInfo = SqlSugarClient.EntityMaintenance.GetEntityInfo<TEntity>();
        var primaryKey = entityInfo.Columns.FirstOrDefault(c => c.IsPrimarykey);
        var isIdentity = primaryKey?.IsIdentity ?? false;

        if (isIdentity)
        {
            // 自增主键：使用 ExecuteReturnEntityAsync 获取数据库生成的 ID，并回填到实体中
            var result = await SqlSugarClient.Insertable(entity).ExecuteReturnEntityAsync();
            entity.Id = result.Id;
        }
        else
        {
            // 非自增主键（如雪花ID）：直接插入，包含 Id 列
            await SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        }

        EntityChangeEventHelper.TriggerEntityCreatedEventOnUowCompleted(entity);
        return entity;
    }

    /// <inheritdoc/>
    public TEntity InsertWithIdentity(TEntity entity) => InsertWithIdentityAsync(entity).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task<TEntity> InsertWithIdentityAsync(TEntity entity)
    {
        EntityChangeEventHelper.TriggerEntityCreatingEvent(entity);
        _actionFilterExecuter.ExecuteCreationAuditFilter<TEntity, TPrimaryKey>(entity);

        var tableName = SqlSugarClient.EntityMaintenance.GetTableName<TEntity>();

        try
        {
            // 启用 IDENTITY_INSERT，允许显式设置 identity 列的值
            await SqlSugarClient.Ado.ExecuteCommandAsync($"SET IDENTITY_INSERT {tableName} ON");

            // 使用 IgnoreColumns(false) 确保包含主键列
            await SqlSugarClient.Insertable(entity).IgnoreColumns(false).ExecuteCommandAsync();

            // 关闭 IDENTITY_INSERT
            await SqlSugarClient.Ado.ExecuteCommandAsync($"SET IDENTITY_INSERT {tableName} OFF");
        }
        catch
        {
            // 即使插入失败也确保关闭 IDENTITY_INSERT
            try
            {
                await SqlSugarClient.Ado.ExecuteCommandAsync($"SET IDENTITY_INSERT {tableName} OFF");
            }
            catch
            {
                // 忽略关闭时的错误，优先抛出原始异常
            }
            throw;
        }

        EntityChangeEventHelper.TriggerEntityCreatedEventOnUowCompleted(entity);
        return entity;
    }

    /// <inheritdoc/>
    public TEntity Update(TEntity entity) => UpdateAsync(entity).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task<TEntity> UpdateAsync(TEntity entity)
    {
        EntityChangeEventHelper.TriggerEntityUpdatingEvent(entity);
        _actionFilterExecuter.ExecuteModificationAuditFilter<TEntity, TPrimaryKey>(entity);
        await SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        EntityChangeEventHelper.TriggerEntityUpdatedEventOnUowCompleted(entity);
        return entity;
    }

    /// <inheritdoc/>
    public TEntity Update(TPrimaryKey id, Action<TEntity> updateAction)
    {
        var entity = Get(id);
        updateAction(entity);
        return Update(entity);
    }
    /// <inheritdoc/>
    public async Task<TEntity> UpdateAsync(TPrimaryKey id, Func<TEntity, Task> updateAction)
    {
        var entity = await GetAsync(id);
        await updateAction(entity);
        return await UpdateAsync(entity);
    }

    /// <inheritdoc/>
    public void Delete(TEntity entity) => DeleteAsync(entity).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task DeleteAsync(TEntity entity)
    {
        EntityChangeEventHelper.TriggerEntityDeletingEvent(entity);
        _actionFilterExecuter.ExecuteDeletionAuditFilter<TEntity, TPrimaryKey>(entity);
        if (entity is ISoftDelete)
        {
            // 优化：软删除时仅更新 IsDeleted 和审计字段，避免更新整个实体可能导致的映射错误（如 NullReferenceException）
            var columns = new List<string> { nameof(ISoftDelete.IsDeleted) };
            if (entity is IDeletionAudited)
            {
                columns.Add(nameof(IDeletionAudited.DeleterUserId));
                columns.Add(nameof(IDeletionAudited.DeletionTime));
            }
            await SqlSugarClient.Updateable(entity).UpdateColumns(columns.ToArray()).ExecuteCommandAsync();
        }
        else
        {
            await SqlSugarClient.Deleteable(entity).ExecuteCommandAsync();
        }
        EntityChangeEventHelper.TriggerEntityDeletedEventOnUowCompleted(entity);
    }

    /// <inheritdoc/>
    public void Delete(TPrimaryKey id) => DeleteAsync(id).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task DeleteAsync(TPrimaryKey id)
    {
        var entity = await GetAsync(id);
        if (entity != null)
        {
            await DeleteAsync(entity);
        }
    }

    /// <inheritdoc/>
    public void Delete(Expression<Func<TEntity, bool>> predicate) => DeleteAsync(predicate).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task DeleteAsync(Expression<Func<TEntity, bool>> predicate)
    {
        var entities = await GetAllListAsync(predicate);
        await DeleteRangeAsync(entities);
    }

    /// <inheritdoc/>
    public int Count() => CountAsync().GetAwaiter().GetResult();
    /// <inheritdoc/>
    public Task<int> CountAsync() => SqlSugarClient.Queryable<TEntity>().CountAsync();
    /// <inheritdoc/>
    public int Count(Expression<Func<TEntity, bool>> predicate) => CountAsync(predicate).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate) => SqlSugarClient.Queryable<TEntity>().Where(predicate).CountAsync();
    /// <inheritdoc/>
    public long LongCount() => LongCountAsync().GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task<long> LongCountAsync() => await SqlSugarClient.Queryable<TEntity>().CountAsync();
    /// <inheritdoc/>
    public long LongCount(Expression<Func<TEntity, bool>> predicate) => LongCountAsync(predicate).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task<long> LongCountAsync(Expression<Func<TEntity, bool>> predicate) => await SqlSugarClient.Queryable<TEntity>().Where(predicate).CountAsync();

    /// <inheritdoc/>
    public List<TEntity> GetAllList() => GetAllListAsync().GetAwaiter().GetResult();
    /// <inheritdoc/>
    public Task<List<TEntity>> GetAllListAsync() => SqlSugarClient.Queryable<TEntity>().ToListAsync();
    /// <inheritdoc/>
    public List<TEntity> GetAllList(Expression<Func<TEntity, bool>> predicate) => GetAllListAsync(predicate).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public Task<List<TEntity>> GetAllListAsync(Expression<Func<TEntity, bool>> predicate) => SqlSugarClient.Queryable<TEntity>().Where(predicate).ToListAsync();

    /// <inheritdoc/>
    public IEnumerable<TEntity> Query(string query, object? parameters = null) => QueryAsync(query, parameters).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task<IEnumerable<TEntity>> QueryAsync(string query, object? parameters = null)
    {
        WarnIfRawSqlMissingParameters(query, parameters);
        return await SqlSugarClient.Ado.SqlQueryAsync<TEntity>(query, parameters);
    }

    /// <inheritdoc/>
    public IEnumerable<TAny> Query<TAny>(string query, object? parameters = null) where TAny : class => QueryAsync<TAny>(query, parameters).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task<IEnumerable<TAny>> QueryAsync<TAny>(string query, object? parameters = null) where TAny : class
    {
        WarnIfRawSqlMissingParameters(query, parameters);
        return await SqlSugarClient.Ado.SqlQueryAsync<TAny>(query, parameters);
    }

    /// <inheritdoc/>
    public int Execute(string query, object? parameters = null) => ExecuteAsync(query, parameters).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task<int> ExecuteAsync(string query, object? parameters = null)
    {
        WarnIfRawSqlMissingParameters(query, parameters);
        return await SqlSugarClient.Ado.ExecuteCommandAsync(query, parameters);
    }

    private static readonly Regex _rawSqlParameterRegex =
        new Regex(@"(?<!@)@([A-Za-z_][A-Za-z0-9_]*|\d+)", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private void WarnIfRawSqlMissingParameters(string query, object? parameters)
    {
        if (SqlSugarConfiguration == null || !SqlSugarConfiguration.EnableSqlParameterization)
        {
            return;
        }

        if (parameters != null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(query))
        {
            return;
        }

        if (!_rawSqlParameterRegex.IsMatch(query))
        {
            return;
        }

        Logger.Warn($"SqlSugar: Raw SQL looks parameterized but parameters is null. Please pass a parameters object. SQL: {query}");
    }

    /// <inheritdoc/>
    public IEnumerable<TEntity> GetAllPaged(Expression<Func<TEntity, bool>> predicate, int pageNumber, int itemsPerPage, string sortingProperty, bool ascending = true)
        => GetAllPagedAsync(predicate, pageNumber, itemsPerPage, sortingProperty, ascending).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task<IEnumerable<TEntity>> GetAllPagedAsync(Expression<Func<TEntity, bool>> predicate, int pageNumber, int itemsPerPage, string sortingProperty, bool ascending = true)
    {
        return await SqlSugarClient.Queryable<TEntity>()
            .Where(predicate)
            .OrderBy(sortingProperty + (ascending ? " ASC" : " DESC"))
            .ToPageListAsync(pageNumber + 1, itemsPerPage);
    }

    /// <inheritdoc/>
    public IEnumerable<TEntity> GetSet(Expression<Func<TEntity, bool>> predicate, int firstResult, int maxResults, string sortingProperty, bool ascending = true)
        => GetSetAsync(predicate, firstResult, maxResults, sortingProperty, ascending).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task<IEnumerable<TEntity>> GetSetAsync(Expression<Func<TEntity, bool>> predicate, int firstResult, int maxResults, string sortingProperty, bool ascending = true)
    {
        return await SqlSugarClient.Queryable<TEntity>()
            .Where(predicate)
            .OrderBy(sortingProperty + (ascending ? " ASC" : " DESC"))
            .Skip(firstResult)
            .Take(maxResults)
            .ToListAsync();
    }

    /// <inheritdoc/>
    public void InsertRange(IEnumerable<TEntity> entities) => InsertRangeAsync(entities).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task InsertRangeAsync(IEnumerable<TEntity> entities)
    {
        var entityList = entities.ToList();
        foreach (var entity in entityList)
        {
            EntityChangeEventHelper.TriggerEntityCreatingEvent(entity);
            _actionFilterExecuter.ExecuteCreationAuditFilter<TEntity, TPrimaryKey>(entity);
        }
        await SqlSugarClient.Insertable(entityList).ExecuteCommandAsync();
        foreach (var entity in entityList)
        {
            EntityChangeEventHelper.TriggerEntityCreatedEventOnUowCompleted(entity);
        }
    }

    /// <inheritdoc/>
    public void UpdateRange(IEnumerable<TEntity> entities) => UpdateRangeAsync(entities).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task UpdateRangeAsync(IEnumerable<TEntity> entities)
    {
        var entityList = entities.ToList();
        foreach (var entity in entityList)
        {
            EntityChangeEventHelper.TriggerEntityUpdatingEvent(entity);
            _actionFilterExecuter.ExecuteModificationAuditFilter<TEntity, TPrimaryKey>(entity);
        }
        await SqlSugarClient.Updateable(entityList).ExecuteCommandAsync();
        foreach (var entity in entityList)
        {
            EntityChangeEventHelper.TriggerEntityUpdatedEventOnUowCompleted(entity);
        }
    }

    /// <inheritdoc/>
    public void DeleteRange(IEnumerable<TEntity> entities) => DeleteRangeAsync(entities).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task DeleteRangeAsync(IEnumerable<TEntity> entities)
    {
        var entityList = entities.ToList();
        foreach (var entity in entityList)
        {
            EntityChangeEventHelper.TriggerEntityDeletingEvent(entity);
            _actionFilterExecuter.ExecuteDeletionAuditFilter<TEntity, TPrimaryKey>(entity);
        }

        if (typeof(ISoftDelete).IsAssignableFrom(typeof(TEntity)))
        {
            if (entityList.Any())
            {
                var columns = new List<string> { nameof(ISoftDelete.IsDeleted) };
                if (typeof(IDeletionAudited).IsAssignableFrom(typeof(TEntity)))
                {
                    columns.Add(nameof(IDeletionAudited.DeleterUserId));
                    columns.Add(nameof(IDeletionAudited.DeletionTime));
                }
                await SqlSugarClient.Updateable(entityList).UpdateColumns(columns.ToArray()).ExecuteCommandAsync();
            }
        }
        else
        {
            await SqlSugarClient.Deleteable(entityList).ExecuteCommandAsync();
        }

        foreach (var entity in entityList)
        {
            EntityChangeEventHelper.TriggerEntityDeletedEventOnUowCompleted(entity);
        }
    }

    /// <inheritdoc/>
    public void DeleteRange(IEnumerable<TPrimaryKey> ids) => DeleteRangeAsync(ids).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task DeleteRangeAsync(IEnumerable<TPrimaryKey> ids)
    {
        var entities = await GetListByIdsAsync(ids);
        await DeleteRangeAsync(entities);
    }

    /// <inheritdoc/>
    public void BulkInsert(IEnumerable<TEntity> entities) => BulkInsertAsync(entities).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task BulkInsertAsync(IEnumerable<TEntity> entities)
    {
        var entityList = entities.ToList();
        foreach (var entity in entityList)
        {
            _actionFilterExecuter.ExecuteCreationAuditFilter<TEntity, TPrimaryKey>(entity);
        }
        await SqlSugarClient.Fastest<TEntity>().BulkCopyAsync(entityList);
    }

    /// <inheritdoc/>
    public void BulkUpdate(IEnumerable<TEntity> entities) => BulkUpdateAsync(entities).GetAwaiter().GetResult();
    /// <inheritdoc/>
    public async Task BulkUpdateAsync(IEnumerable<TEntity> entities)
    {
        var entityList = entities.ToList();
        foreach (var entity in entityList)
        {
            _actionFilterExecuter.ExecuteModificationAuditFilter<TEntity, TPrimaryKey>(entity);
        }
        await SqlSugarClient.Fastest<TEntity>().BulkUpdateAsync(entityList);
    }

    private List<TEntity> GetListByIds(IEnumerable<TPrimaryKey> ids)
    {
        return SqlSugarClient.Queryable<TEntity>().In(ids).ToList();
    }

    private Task<List<TEntity>> GetListByIdsAsync(IEnumerable<TPrimaryKey> ids)
    {
        return SqlSugarClient.Queryable<TEntity>().In(ids).ToListAsync();
    }

    #region ADO 便捷方法

    /// <inheritdoc/>
    public List<T> SqlQuery<T>(string sql, object? parameters = null, int? commandTimeout = null)
        => ExecuteWithTimeout(() => Ado.SqlQuery<T>(sql, parameters), commandTimeout);

    /// <inheritdoc/>
    public Task<List<T>> SqlQueryAsync<T>(string sql, object? parameters = null, int? commandTimeout = null)
        => ExecuteWithTimeoutAsync(() => Ado.SqlQueryAsync<T>(sql, parameters), commandTimeout);

    /// <inheritdoc/>
    public T? SqlQuerySingle<T>(string sql, object? parameters = null, int? commandTimeout = null)
        => ExecuteWithTimeout(() => Ado.SqlQuerySingle<T>(sql, parameters), commandTimeout);

    /// <inheritdoc/>
    public Task<T?> SqlQuerySingleAsync<T>(string sql, object? parameters = null, int? commandTimeout = null)
        => ExecuteWithTimeoutAsync(() => Ado.SqlQuerySingleAsync<T>(sql, parameters), commandTimeout);

    /// <inheritdoc/>
    public int ExecuteStoredProcedure(string procedureName, object? parameters = null, int? commandTimeout = null)
        => ExecuteWithTimeout(() => Ado.UseStoredProcedure().ExecuteCommand(procedureName, parameters), commandTimeout);

    /// <inheritdoc/>
    public Task<int> ExecuteStoredProcedureAsync(string procedureName, object? parameters = null, int? commandTimeout = null)
        => ExecuteWithTimeoutAsync(() => Ado.UseStoredProcedure().ExecuteCommandAsync(procedureName, parameters), commandTimeout);

    /// <inheritdoc/>
    public System.Data.DataTable GetDataTable(string sql, object? parameters = null, int? commandTimeout = null)
        => ExecuteWithTimeout(() => Ado.GetDataTable(sql, parameters), commandTimeout);

    /// <inheritdoc/>
    public Task<System.Data.DataTable> GetDataTableAsync(string sql, object? parameters = null, int? commandTimeout = null)
        => ExecuteWithTimeoutAsync(() => Ado.GetDataTableAsync(sql, parameters), commandTimeout);

    /// <summary>
    /// 执行带超时控制的操作
    /// </summary>
    private T ExecuteWithTimeout<T>(Func<T> action, int? commandTimeout)
    {
        if (!commandTimeout.HasValue)
        {
            return action();
        }

        var oldTimeout = Ado.CommandTimeOut;
        try
        {
            Ado.CommandTimeOut = commandTimeout.Value;
            return action();
        }
        finally
        {
            Ado.CommandTimeOut = oldTimeout;
        }
    }

    /// <summary>
    /// 执行带超时控制的异步操作
    /// </summary>
    private async Task<T> ExecuteWithTimeoutAsync<T>(Func<Task<T>> action, int? commandTimeout)
    {
        if (!commandTimeout.HasValue)
        {
            return await action();
        }

        var oldTimeout = Ado.CommandTimeOut;
        try
        {
            Ado.CommandTimeOut = commandTimeout.Value;
            return await action();
        }
        finally
        {
            Ado.CommandTimeOut = oldTimeout;
        }
    }

    #endregion

    #region 动态表名与元数据

    /// <inheritdoc/>
    public ISugarQueryable<T> QueryableAs<T>(string tableName) where T : class, new()
    {
        return SqlSugarClient.Queryable<T>().AS(tableName);
    }

    /// <inheritdoc/>
    public ISugarQueryable<T> QueryableAs<T>() where T : class, new()
    {
        return SqlSugarClient.Queryable<T>();
    }

    /// <inheritdoc/>
    public string GetTableName()
    {
        return SqlSugarClient.EntityMaintenance.GetTableName<TEntity>();
    }

    /// <inheritdoc/>
    public string GetTableName<T>() where T : class, new()
    {
        return SqlSugarClient.EntityMaintenance.GetTableName<T>();
    }

    /// <inheritdoc/>
    public EntityInfo GetEntityInfo()
    {
        return SqlSugarClient.EntityMaintenance.GetEntityInfo<TEntity>();
    }

    /// <inheritdoc/>
    public EntityInfo GetEntityInfo<T>()
    {
        return SqlSugarClient.EntityMaintenance.GetEntityInfo<T>();
    }

    #endregion
}

/// <summary>
/// SqlSugar 仓储基类（默认主键为 int）
/// </summary>
/// <typeparam name="TEntity">实体类型</typeparam>
public class SqlSugarRepositoryBase<TEntity> : SqlSugarRepositoryBase<TEntity, int>, ISqlSugarRepository<TEntity>
    where TEntity : class, IEntity<int>, new()
{
    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="activeTransactionProvider">活动事务提供者</param>
    /// <param name="currentUnitOfWorkProvider">当前工作单元提供者</param>
    /// <param name="actionFilterExecuter">操作过滤器执行器</param>
    /// <param name="queryFilterExecuter">查询过滤器执行器</param>
    public SqlSugarRepositoryBase(
        IActiveTransactionProvider activeTransactionProvider,
        ICurrentUnitOfWorkProvider currentUnitOfWorkProvider,
        ISqlSugarActionFilterExecuter actionFilterExecuter,
        ISqlSugarQueryFilterExecuter queryFilterExecuter)
        : base(activeTransactionProvider, currentUnitOfWorkProvider, actionFilterExecuter, queryFilterExecuter)
    {
    }
}
