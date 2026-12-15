using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Abp.Dapper.Extensions;
using Abp.Dapper.Filters.Action;
using Abp.Dapper.Filters.Query;
using Abp.Data;
using Abp.Domain.Entities;
using Abp.Events.Bus.Entities;
using Dapper;
using DapperExtensions;
using Abp.SQLHelper;
using Abp.Data.Pagination;

namespace Abp.Dapper.Repositories;

/// <summary>
/// 基于 Dapper 的仓储基础类，实现了常用的数据访问操作。
/// </summary>
/// <typeparam name="TEntity">实体类型</typeparam>
/// <typeparam name="TPrimaryKey">实体主键类型</typeparam>
public class DapperRepositoryBase<TEntity, TPrimaryKey> : AbpDapperRepositoryBase<TEntity, TPrimaryKey>, IDapperRepository<TEntity, TPrimaryKey>
    where TEntity : class, IEntity<TPrimaryKey>
{
    private readonly IActiveTransactionProvider _activeTransactionProvider;

    /// <summary>
    /// 构造函数，初始化依赖注入的事务提供者和事件过滤器。
    /// </summary>
    /// <param name="activeTransactionProvider">活动事务提供者</param>
    public DapperRepositoryBase(IActiveTransactionProvider activeTransactionProvider)
    {
        _activeTransactionProvider = activeTransactionProvider;

        EntityChangeEventHelper = NullEntityChangeEventHelper.Instance;
        DapperQueryFilterExecuter = NullDapperQueryFilterExecuter.Instance;
        DapperActionFilterExecuter = NullDapperActionFilterExecuter.Instance;
    }

    /// <summary>
    /// 查询过滤器执行器，用于执行查询过滤。
    /// </summary>
    public IDapperQueryFilterExecuter DapperQueryFilterExecuter { get; set; }

    private protected override IDapperRepository<TEntity, TPrimaryKey> CommandTarget => this;

    private IPredicate GetPredicate(Expression<Func<TEntity, bool>> predicate)
        => RepositoryPredicate.Convert<TEntity>(DapperQueryFilterExecuter.ExecuteFilter<TEntity, TPrimaryKey>(predicate));

    private IPredicate GetPredicate()
        => RepositoryPredicate.Convert<TEntity>(DapperQueryFilterExecuter.ExecuteFilter<TEntity, TPrimaryKey>());

    /// <summary>
    /// 实体变更事件辅助器，用于触发实体相关事件。
    /// </summary>
    public IEntityChangeEventHelper EntityChangeEventHelper { get; set; }

    /// <summary>
    /// 动作过滤器执行器，用于执行动作过滤。
    /// </summary>
    public IDapperActionFilterExecuter DapperActionFilterExecuter { get; set; }

    /// <summary>
    /// 创建活动事务提供者参数。非 EF 仓储默认不绑定特定 DbContext。
    /// </summary>
    /// <returns>活动事务提供者参数</returns>
    protected virtual ActiveTransactionProviderArgs CreateActiveTransactionProviderArgs()
    {
        return ActiveTransactionProviderArgs.Empty;
    }

    /// <summary>
    /// 获取当前活动的数据库连接。
    /// 返回的连接由活动工作单元拥有，调用方不得关闭或释放。
    /// </summary>
    /// <returns>数据库连接</returns>
    public new virtual DbConnection GetConnection()
    {
        return (DbConnection)_activeTransactionProvider.GetActiveConnection(CreateActiveTransactionProviderArgs());
    }

    /// <summary>
    /// 异步获取当前活动的数据库连接。
    /// 返回的连接由活动工作单元拥有，调用方不得关闭或释放。
    /// </summary>
    /// <returns>数据库连接任务</returns>
    public virtual async Task<DbConnection> GetConnectionAsync()
    {
        var connection = await _activeTransactionProvider.GetActiveConnectionAsync(CreateActiveTransactionProviderArgs());
        return (DbConnection)connection;
    }

    /// <summary>
    /// 获取当前活动的数据库事务。
    /// 如果 Dapper 活动，应该在此之前启动 <see cref="IUnitOfWork" /> 并存在活动事务。
    /// </summary>
    /// <returns>数据库事务任务</returns>
    public virtual async Task<DbTransaction> GetActiveTransactionAsync()
    {
        var connection =
            await _activeTransactionProvider.GetActiveTransactionAsync(CreateActiveTransactionProviderArgs());
        return (DbTransaction)connection;
    }

    /// <summary>
    /// 获取当前活动的数据库事务。
    /// 如果 Dapper 活动，应该在此之前启动 <see cref="IUnitOfWork" /> 并存在活动事务。
    /// </summary>
    /// <returns>数据库事务</returns>
    public virtual DbTransaction GetActiveTransaction()
    {
        DbTransaction tran;

        try
        {
            tran = (DbTransaction)_activeTransactionProvider.GetActiveTransaction(CreateActiveTransactionProviderArgs());
        }
        catch
        {
            tran = null;
        }

        return tran;
    }

    /// <summary>
    /// 获取命令超时时间。
    /// </summary>
    public virtual int? Timeout => null;

    /// <summary>
    /// 根据主键获取单个实体。
    /// </summary>
    /// <param name="id">主键</param>
    /// <returns>实体对象</returns>
    public override TEntity Single(TPrimaryKey id)
    {
        return Single(CreateEqualityExpressionForId(id));
    }

    /// <summary>
    /// 异步根据主键获取单个实体。
    /// </summary>
    /// <param name="id">主键</param>
    /// <returns>实体对象任务</returns>
    public override async Task<TEntity> SingleAsync(TPrimaryKey id)
    {
        return await SingleAsync(CreateEqualityExpressionForId(id));
    }

    /// <summary>
    /// 根据条件获取单个实体。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <returns>实体对象</returns>
    public override TEntity Single(Expression<Func<TEntity, bool>> predicate)
    {
        IPredicate pg = GetPredicate(predicate);
        return GetConnection().GetList<TEntity>(pg, transaction: GetActiveTransaction(), commandTimeout: Timeout)
            .Single();
    }

    /// <summary>
    /// 异步根据条件获取单个实体。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <returns>实体对象任务</returns>
    public override async Task<TEntity> SingleAsync(Expression<Func<TEntity, bool>> predicate)
    {
        IPredicate pg = GetPredicate(predicate);
        var connection = await GetConnectionAsync();
        var transaction = await GetActiveTransactionAsync();
        var result = await connection.GetListAsync<TEntity>(pg, transaction: transaction, commandTimeout: Timeout);
        return result.Single();
    }

    /// <summary>
    /// 异步根据主键获取实体，如果不存在则返回默认值。
    /// </summary>
    /// <param name="id">主键</param>
    /// <returns>实体对象任务</returns>
    public override async Task<TEntity> GetAsync(TPrimaryKey id)
    {
        return await FirstOrDefaultAsync(id);
    }

    /// <summary>
    /// 根据主键获取第一个实体，如果不存在则返回默认值。
    /// </summary>
    /// <param name="id">主键</param>
    /// <returns>实体对象</returns>
    public override TEntity FirstOrDefault(TPrimaryKey id)
    {
        return FirstOrDefault(CreateEqualityExpressionForId(id));
    }

    /// <summary>
    /// 异步根据主键获取第一个实体，如果不存在则返回默认值。
    /// </summary>
    /// <param name="id">主键</param>
    /// <returns>实体对象任务</returns>
    public override async Task<TEntity> FirstOrDefaultAsync(TPrimaryKey id)
    {
        return await FirstOrDefaultAsync(CreateEqualityExpressionForId(id));
    }

    /// <summary>
    /// 异步根据条件获取第一个实体，如果不存在则返回默认值。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <returns>实体对象任务</returns>
    public override async Task<TEntity> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate)
    {
        IPredicate pg = GetPredicate(predicate);
        var connection = await GetConnectionAsync();
        var transaction = await GetActiveTransactionAsync();
        var result = await connection.GetListAsync<TEntity>(pg, transaction: transaction, commandTimeout: Timeout);
        return result.FirstOrDefault();
    }

    /// <summary>
    /// 根据条件获取第一个实体，如果不存在则返回默认值。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <returns>实体对象</returns>
    public override TEntity FirstOrDefault(Expression<Func<TEntity, bool>> predicate)
    {
        IPredicate pg = GetPredicate(predicate);
        return GetConnection().GetList<TEntity>(pg, transaction: GetActiveTransaction(), commandTimeout: Timeout)
            .FirstOrDefault();
    }

    /// <summary>
    /// 根据主键获取实体，如果不存在则返回默认值。
    /// </summary>
    /// <param name="id">主键</param>
    /// <returns>实体对象</returns>
    public override TEntity Get(TPrimaryKey id)
    {
        TEntity item = FirstOrDefault(id);
        // 如果需要在未找到实体时抛出异常，可以取消注释以下代码
        // if (item == null) { throw new EntityNotFoundException(typeof(TEntity), id); }

        return item;
    }

    /// <summary>
    /// 获取所有实体集合。
    /// </summary>
    /// <returns>实体集合</returns>
    public override IEnumerable<TEntity> GetAll()
    {
        IPredicate predicateGroup = GetPredicate();
        return GetConnection().GetList<TEntity>(predicateGroup, transaction: GetActiveTransaction(),
            commandTimeout: Timeout, buffered: true);
    }

    /// <summary>
    /// 异步获取所有实体集合。
    /// </summary>
    /// <returns>实体集合任务</returns>
    public override async Task<IEnumerable<TEntity>> GetAllAsync()
    {
        IPredicate predicateGroup = GetPredicate();
        var connection = await GetConnectionAsync();
        var transaction = await GetActiveTransactionAsync();
        return await connection.GetListAsync<TEntity>(predicateGroup, transaction: transaction, commandTimeout: Timeout);
    }

    /// <summary>
    /// 根据条件统计实体数量。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <returns>符合条件的实体数量</returns>
    public override int Count(Expression<Func<TEntity, bool>> predicate)
    {
        IPredicate filteredPredicate = GetPredicate(predicate);
        return GetConnection().Count<TEntity>(filteredPredicate, GetActiveTransaction(), Timeout);
    }

    /// <summary>
    /// 异步根据条件统计实体数量。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <returns>符合条件的实体数量任务</returns>
    public override async Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate)
    {
        IPredicate filteredPredicate = GetPredicate(predicate);
        var connection = await GetConnectionAsync();
        return await connection.CountAsync<TEntity>(filteredPredicate, await GetActiveTransactionAsync(), Timeout);
    }

    /// <summary>
    /// 执行自定义查询并返回实体集合。
    /// </summary>
    /// <param name="query">SQL 查询语句</param>
    /// <param name="parameters">查询参数</param>
    /// <returns>实体集合</returns>
    public override IEnumerable<TEntity> Query(string query, object parameters = null)
    {
        return GetConnection().Query<TEntity>(query, parameters, GetActiveTransaction(), commandTimeout: Timeout);
    }

    /// <summary>
    /// 异步执行自定义查询并返回实体集合。
    /// </summary>
    /// <param name="query">SQL 查询语句</param>
    /// <param name="parameters">查询参数</param>
    /// <returns>实体集合任务</returns>
    public override async Task<IEnumerable<TEntity>> QueryAsync(string query, object parameters = null)
    {
        return await QueryAsync(query, parameters, CancellationToken.None).ConfigureAwait(false);
    }

    /// <summary>
    /// 使用取消令牌异步执行自定义查询并返回实体集合。
    /// </summary>
    /// <param name="query">SQL 查询语句</param>
    /// <param name="parameters">查询参数</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>实体集合任务</returns>
    public override async Task<IEnumerable<TEntity>> QueryAsync(
        string query,
        object parameters,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var connection = await GetConnectionAsync().ConfigureAwait(false);
        var activeTransaction = await GetActiveTransactionAsync().ConfigureAwait(false);
        var command = new CommandDefinition(
            query,
            parameters,
            activeTransaction,
            Timeout,
            cancellationToken: cancellationToken);
        return await connection.QueryAsync<TEntity>(command).ConfigureAwait(false);
    }

    /// <summary>
    /// 执行自定义查询并返回指定类型的集合。
    /// </summary>
    /// <typeparam name="TAny">返回的类型</typeparam>
    /// <param name="query">SQL 查询语句</param>
    /// <param name="parameters">查询参数</param>
    /// <returns>指定类型的集合</returns>
    public override IEnumerable<TAny> Query<TAny>(string query, object parameters = null)
    {
        return GetConnection().Query<TAny>(query, parameters, GetActiveTransaction(), commandTimeout: Timeout);
    }

    /// <summary>
    /// 执行自定义查询并返回数据字典集合。
    /// </summary>
    /// <param name="query">SQL 查询语句</param>
    /// <param name="parameters">查询参数</param>
    /// <returns>数据字典集合</returns>
    public override IEnumerable<IDictionary<string, object>> QueryData(string query, object parameters = null)
    {
        var result = GetConnection().Query(query, parameters, GetActiveTransaction(), commandTimeout: Timeout);

        return result.Select(item => (IDictionary<string, object>)item).ToList();
    }

    /// <summary>
    /// 异步执行自定义查询并返回指定类型的集合。
    /// </summary>
    /// <typeparam name="TAny">返回的类型</typeparam>
    /// <param name="query">SQL 查询语句</param>
    /// <param name="parameters">查询参数</param>
    /// <returns>指定类型的集合任务</returns>
    public override async Task<IEnumerable<TAny>> QueryAsync<TAny>(string query, object parameters = null)
    {
        return await QueryAsync<TAny>(query, parameters, CancellationToken.None).ConfigureAwait(false);
    }

    /// <summary>
    /// 使用取消令牌异步执行自定义查询并返回指定类型的集合。
    /// </summary>
    /// <typeparam name="TAny">返回的类型</typeparam>
    /// <param name="query">SQL 查询语句</param>
    /// <param name="parameters">查询参数</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>指定类型的集合任务</returns>
    public override async Task<IEnumerable<TAny>> QueryAsync<TAny>(
        string query,
        object parameters,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var connection = await GetConnectionAsync().ConfigureAwait(false);
        var activeTransaction = await GetActiveTransactionAsync().ConfigureAwait(false);
        var command = new CommandDefinition(
            query,
            parameters,
            activeTransaction,
            Timeout,
            cancellationToken: cancellationToken);
        return await connection.QueryAsync<TAny>(command).ConfigureAwait(false);
    }

    /// <summary>
    /// 执行非查询命令，如 INSERT、UPDATE、DELETE。
    /// </summary>
    /// <param name="query">SQL 命令语句</param>
    /// <param name="parameters">命令参数</param>
    /// <param name="commandType">命令类型（可选）</param>
    /// <param name="commandTimeout">命令超时时间（可选）</param>
    /// <returns>受影响的行数</returns>
    public override int Execute(string query, object parameters = null, CommandType? commandType = null)
        => Execute(query, parameters, commandType, null);

    [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
    public new virtual int Execute(string query, object parameters = null, CommandType? commandType = null, int? commandTimeout = null)
    {
        return GetConnection().Execute(query, parameters, GetActiveTransaction(), commandTimeout, commandType);
    }

    /// <summary>
    /// 异步执行非查询命令，如 INSERT、UPDATE、DELETE。
    /// </summary>
    /// <param name="query">SQL 命令语句</param>
    /// <param name="parameters">命令参数</param>
    /// <param name="commandType">命令类型（可选）</param>
    /// <param name="commandTimeout">命令超时时间（可选）</param>
    /// <returns>受影响的行数任务</returns>
    public override Task<int> ExecuteAsync(string query, object parameters = null, CommandType? commandType = null)
        => ExecuteAsync(query, parameters, commandType, null, CancellationToken.None);

    public override Task<int> ExecuteAsync(string query, object parameters, CommandType? commandType, CancellationToken cancellationToken)
        => ExecuteAsync(query, parameters, commandType, null, cancellationToken);

    public override async Task<int> ExecuteAsync(string query, object parameters = null, CommandType? commandType = null, int? commandTimeout = null)
    {
        return await ExecuteAsync(
                query,
                parameters,
                commandType,
                commandTimeout,
                CancellationToken.None)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// 使用取消令牌异步执行非查询命令。
    /// </summary>
    /// <param name="query">SQL 命令语句</param>
    /// <param name="parameters">命令参数</param>
    /// <param name="commandType">命令类型（可选）</param>
    /// <param name="commandTimeout">命令超时时间（可选）</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>受影响的行数任务</returns>
    public new virtual async Task<int> ExecuteAsync(
        string query,
        object parameters,
        CommandType? commandType,
        int? commandTimeout,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var connection = await GetConnectionAsync().ConfigureAwait(false);
        var activeTransaction = await GetActiveTransactionAsync().ConfigureAwait(false);
        var command = new CommandDefinition(
            query,
            parameters,
            activeTransaction,
            commandTimeout ?? Timeout,
            commandType,
            cancellationToken: cancellationToken);
        return await connection.ExecuteAsync(command).ConfigureAwait(false);
    }

    /// <summary>
    /// 根据条件获取所有符合条件的实体集合。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <returns>实体集合</returns>
    public override IEnumerable<TEntity> GetAll(Expression<Func<TEntity, bool>> predicate)
    {
        IPredicate filteredPredicate = GetPredicate(predicate);
        return GetConnection().GetList<TEntity>(filteredPredicate, transaction: GetActiveTransaction(),
            commandTimeout: Timeout, buffered: true);
    }

    /// <summary>
    /// 异步根据条件获取所有符合条件的实体集合。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <returns>实体集合任务</returns>
    public override async Task<IEnumerable<TEntity>> GetAllAsync(Expression<Func<TEntity, bool>> predicate)
    {
        IPredicate filteredPredicate = GetPredicate(predicate);
        var connection = await GetConnectionAsync();
        return await connection.GetListAsync<TEntity>(filteredPredicate, transaction: await GetActiveTransactionAsync(), commandTimeout: Timeout);
    }

    /// <summary>
    /// 根据条件和分页参数获取分页后的实体集合，并支持排序。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <param name="pageNumber">页码</param>
    /// <param name="itemsPerPage">每页条数</param>
    /// <param name="ascending">是否升序排序</param>
    /// <param name="sortingExpression">排序表达式</param>
    /// <returns>分页后的实体集合</returns>
    public override IEnumerable<TEntity> GetAllPaged(Expression<Func<TEntity, bool>> predicate, int pageNumber, int itemsPerPage, bool ascending = true, params Expression<Func<TEntity, object>>[] sortingExpression)
    {
        IPredicate filteredPredicate = GetPredicate(predicate);
        return GetConnection().GetPage<TEntity>(filteredPredicate, sortingExpression.ToSortable(ascending),
            pageNumber, itemsPerPage, GetActiveTransaction(), Timeout, buffered: true);
    }

    /// <summary>
    /// 异步根据条件和分页参数获取分页后的实体集合，并支持排序。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <param name="pageNumber">页码</param>
    /// <param name="itemsPerPage">每页条数</param>
    /// <param name="ascending">是否升序排序</param>
    /// <param name="sortingExpression">排序表达式</param>
    /// <returns>分页后的实体集合任务</returns>
    public override async Task<IEnumerable<TEntity>> GetAllPagedAsync(Expression<Func<TEntity, bool>> predicate, int pageNumber, int itemsPerPage, bool ascending = true, params Expression<Func<TEntity, object>>[] sortingExpression)
    {
        IPredicate filteredPredicate = GetPredicate(predicate);
        var connection = await GetConnectionAsync();
        return await connection.GetPageAsync<TEntity>(
            filteredPredicate,
            sortingExpression.ToSortable(ascending),
            pageNumber,
            itemsPerPage,
            await GetActiveTransactionAsync(),
            Timeout);
    }

    /// <summary>
    /// 根据条件和分页参数获取分页后的实体集合，并支持按指定属性排序。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <param name="pageNumber">页码</param>
    /// <param name="itemsPerPage">每页条数</param>
    /// <param name="sortingProperty">排序属性名称</param>
    /// <param name="ascending">是否升序排序</param>
    /// <returns>分页后的实体集合</returns>
    public override IEnumerable<TEntity> GetAllPaged(Expression<Func<TEntity, bool>> predicate, int pageNumber, int itemsPerPage, string sortingProperty, bool ascending = true)
    {
        IPredicate filteredPredicate = GetPredicate(predicate);

        return GetConnection().GetPage<TEntity>(
            filteredPredicate,
            new List<ISort> { new Sort { Ascending = ascending, PropertyName = sortingProperty } },
            pageNumber,
            itemsPerPage,
            GetActiveTransaction(),
            Timeout, buffered: true);
    }

    /// <summary>
    /// 异步根据条件和分页参数获取分页后的实体集合，并支持按指定属性排序。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <param name="pageNumber">页码</param>
    /// <param name="itemsPerPage">每页条数</param>
    /// <param name="sortingProperty">排序属性名称</param>
    /// <param name="ascending">是否升序排序</param>
    /// <returns>分页后的实体集合任务</returns>
    public override async Task<IEnumerable<TEntity>> GetAllPagedAsync(Expression<Func<TEntity, bool>> predicate, int pageNumber, int itemsPerPage, string sortingProperty, bool ascending = true)
    {
        IPredicate filteredPredicate = GetPredicate(predicate);
        var connection = await GetConnectionAsync();
        return await connection.GetPageAsync<TEntity>(
            filteredPredicate,
            new List<ISort> { new Sort { Ascending = ascending, PropertyName = sortingProperty } },
            pageNumber,
            itemsPerPage,
            await GetActiveTransactionAsync(),
            Timeout);
    }

    /// <summary>
    /// 根据条件和分页参数获取指定范围的实体集合，并支持按指定属性排序。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <param name="firstResult">起始结果索引</param>
    /// <param name="maxResults">最大结果数</param>
    /// <param name="sortingProperty">排序属性名称</param>
    /// <param name="ascending">是否升序排序</param>
    /// <returns>实体集合</returns>
    public override IEnumerable<TEntity> GetSet(Expression<Func<TEntity, bool>> predicate, int firstResult,
        int maxResults, string sortingProperty, bool ascending = true)
    {
        IPredicate filteredPredicate = GetPredicate(predicate);
        return GetConnection().GetSet<TEntity>(
            filteredPredicate,
            new List<ISort> { new Sort { Ascending = ascending, PropertyName = sortingProperty } },
            firstResult,
            maxResults,
            GetActiveTransaction(),
            Timeout, buffered: true);
    }

    /// <summary>
    /// 异步根据条件和分页参数获取指定范围的实体集合，并支持按指定属性排序。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <param name="firstResult">起始结果索引</param>
    /// <param name="maxResults">最大结果数</param>
    /// <param name="sortingProperty">排序属性名称</param>
    /// <param name="ascending">是否升序排序</param>
    /// <returns>实体集合任务</returns>
    public override async Task<IEnumerable<TEntity>> GetSetAsync(Expression<Func<TEntity, bool>> predicate, int firstResult, int maxResults, string sortingProperty, bool ascending = true)
    {
        IPredicate filteredPredicate = GetPredicate(predicate);
        var connection = await GetConnectionAsync();
        return await connection.GetSetAsync<TEntity>(
            filteredPredicate,
            new List<ISort> { new Sort { Ascending = ascending, PropertyName = sortingProperty } },
            firstResult,
            maxResults,
            await GetActiveTransactionAsync(),
            Timeout);
    }

    /// <summary>
    /// 异步根据条件和分页参数获取指定范围的实体集合，并支持多属性排序。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <param name="firstResult">起始结果索引</param>
    /// <param name="maxResults">最大结果数</param>
    /// <param name="ascending">是否升序排序</param>
    /// <param name="sortingExpression">多属性排序表达式</param>
    /// <returns>实体集合任务</returns>
    public override async Task<IEnumerable<TEntity>> GetSetAsync(Expression<Func<TEntity, bool>> predicate, int firstResult, int maxResults, bool ascending = true, params Expression<Func<TEntity, object>>[] sortingExpression)
    {
        IPredicate filteredPredicate = GetPredicate(predicate);
        var connection = await GetConnectionAsync();
        return await connection.GetSetAsync<TEntity>(
            filteredPredicate,
            sortingExpression.ToSortable(ascending),
            firstResult,
            maxResults,
            await GetActiveTransactionAsync(),
            Timeout);
    }

    /// <summary>
    /// 根据条件和分页参数获取指定范围的实体集合，并支持多属性排序。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <param name="firstResult">起始结果索引</param>
    /// <param name="maxResults">最大结果数</param>
    /// <param name="ascending">是否升序排序</param>
    /// <param name="sortingExpression">多属性排序表达式</param>
    /// <returns>实体集合</returns>
    public override IEnumerable<TEntity> GetSet(Expression<Func<TEntity, bool>> predicate, int firstResult,
        int maxResults, bool ascending = true, params Expression<Func<TEntity, object>>[] sortingExpression)
    {
        IPredicate filteredPredicate = GetPredicate(predicate);
        return GetConnection().GetSet<TEntity>(filteredPredicate, sortingExpression.ToSortable(ascending),
            firstResult, maxResults, GetActiveTransaction(), Timeout, buffered: true);
    }

    /// <summary>
    /// 插入一个实体，并可选择设置身份插入。
    /// </summary>
    /// <param name="entity">实体对象</param>
    /// <param name="setIdentityInsertOn">是否设置身份插入</param>
    public override void Insert(TEntity entity) => Insert(entity, false);

    public new virtual void Insert(TEntity entity, bool setIdentityInsertOn)
    {
        InsertAndGetId(entity, setIdentityInsertOn);
    }

    /// <summary>
    /// 插入多个实体。
    /// </summary>
    /// <param name="entities">实体集合</param>
    public override void Insert(IEnumerable<TEntity> entities)
    {
        GetConnection().Insert(entities, GetActiveTransaction(), Timeout);
    }

    /// <summary>
    /// 批量插入多个实体。
    /// </summary>
    /// <param name="entities">实体集合</param>
    public override void InsertBulk(IEnumerable<TEntity> entities)
    {
        GetConnection().InsertBulk(entities, GetActiveTransaction());
    }

    /// <summary>
    /// 异步插入一个实体。
    /// </summary>
    /// <param name="entity">实体对象</param>
    /// <returns>任务</returns>
    public override async Task InsertAsync(TEntity entity)
    {
        Insert(entity);
        await Task.CompletedTask;
    }

    /// <summary>
    /// 更新一个实体。
    /// </summary>
    /// <param name="entity">实体对象</param>
    public override void Update(TEntity entity)
    {
        EntityChangeEventHelper.TriggerEntityUpdatingEvent(entity);
        DapperActionFilterExecuter.ExecuteModificationAuditFilter<TEntity, TPrimaryKey>(entity);
        GetConnection().Update(entity, GetActiveTransaction(), Timeout);
        EntityChangeEventHelper.TriggerEntityUpdatedEventOnUowCompleted(entity);
    }

    /// <summary>
    /// 异步更新一个实体。
    /// </summary>
    /// <param name="entity">实体对象</param>
    /// <returns>任务</returns>
    public override async Task UpdateAsync(TEntity entity)
    {
        Update(entity);
        await Task.CompletedTask;
    }

    /// <summary>
    /// 删除一个实体。
    /// </summary>
    /// <param name="entity">实体对象</param>
    public override void Delete(TEntity entity)
    {
        EntityChangeEventHelper.TriggerEntityDeletingEvent(entity);
        if (entity is ISoftDelete)
        {
            // 如果实体支持软删除，执行更新操作
            DapperActionFilterExecuter.ExecuteDeletionAuditFilter<TEntity, TPrimaryKey>(entity);
            GetConnection().Update(entity, GetActiveTransaction(), Timeout);
        }
        else
        {
            // 否则执行物理删除
            GetConnection().Delete(entity, GetActiveTransaction(), Timeout);
        }

        EntityChangeEventHelper.TriggerEntityDeletedEventOnUowCompleted(entity);
    }

    /// <summary>
    /// 异步删除一个实体。
    /// </summary>
    /// <param name="entity">实体对象</param>
    /// <returns>任务</returns>
    public override Task DeleteAsync(TEntity entity)
    {
        Delete(entity);
        return Task.CompletedTask;
    }

    /// <summary>
    /// 异步根据条件删除实体。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    /// <returns>任务</returns>
    public override Task DeleteAsync(Expression<Func<TEntity, bool>> predicate)
    {
        Delete(predicate);
        return Task.CompletedTask;
    }

    /// <summary>
    /// 根据条件删除实体。
    /// </summary>
    /// <param name="predicate">条件表达式</param>
    public override void Delete(Expression<Func<TEntity, bool>> predicate)
    {
        IEnumerable<TEntity> items = GetAll(predicate);
        foreach (TEntity entity in items)
        {
            Delete(entity);
        }
    }

    /// <summary>
    /// 插入一个实体并返回其主键。
    /// </summary>
    /// <param name="entity">实体对象</param>
    /// <param name="setIdentityInsertOn">是否设置身份插入</param>
    /// <returns>实体主键</returns>
    public override TPrimaryKey InsertAndGetId(TEntity entity) => InsertAndGetId(entity, false);

    public override TPrimaryKey InsertAndGetId(TEntity entity, bool setIdentityInsertOn)
    {
        EntityChangeEventHelper.TriggerEntityCreatingEvent(entity);
        DapperActionFilterExecuter.ExecuteCreationAuditFilter<TEntity, TPrimaryKey>(entity);

        TPrimaryKey primaryKey = GetConnection().Insert(entity, GetActiveTransaction(), Timeout, setIdentityInsertOn);

        EntityChangeEventHelper.TriggerEntityCreatedEventOnUowCompleted(entity);
        return primaryKey;
    }

    /// <summary>
    /// 异步插入一个实体并返回其主键。
    /// </summary>
    /// <param name="entity">实体对象</param>
    /// <returns>实体主键任务</returns>
    public override async Task<TPrimaryKey> InsertAndGetIdAsync(TEntity entity)
    {
        EntityChangeEventHelper.TriggerEntityCreatingEvent(entity);
        DapperActionFilterExecuter.ExecuteCreationAuditFilter<TEntity, TPrimaryKey>(entity);

        var connection = await GetConnectionAsync();
        TPrimaryKey primaryKey = await connection.InsertAsync(entity, await GetActiveTransactionAsync(), Timeout);

        EntityChangeEventHelper.TriggerEntityCreatedEventOnUowCompleted(entity);

        return primaryKey;
    }

    #region 扩展

    /// <summary>
    /// 根据自定义 SQL 查询获取实体列表。
    /// </summary>
    /// <param name="sql">自定义 SQL 对象</param>
    /// <returns>实体列表</returns>
    public override List<TEntity> GetList(Sql sql)
    {
        //使用 DapperExtensions 查询，支持 属性映射，即：Map(x => x.Djlbno).Column("CGQGD1_DJLBNO"); 属性
        return GetConnection().GetList<TEntity>(sql.SQL, "", sql.GetDictionary(), GetActiveTransaction(), Timeout).ToList();

        // 使用 Dapper 查询，不支持 属性映射
        // return GetConnection().Query<TEntity>(sql.GetSql<TEntity>(), sql.GetParams(), GetActiveTransaction()).ToList();
    }

    /// <summary>
    /// 根据自定义 SQL 查询获取指定类型的列表。
    /// </summary>
    /// <typeparam name="TAny">返回的类型</typeparam>
    /// <param name="sql">自定义 SQL 查询语句</param>
    /// <returns>指定类型的列表</returns>
    public override List<TAny> GetList<TAny>(string sql)
    {
        return GetConnection().Query<TAny>(sql, transaction: GetActiveTransaction(), commandTimeout: Timeout).ToList();
    }

    /// <summary>
    /// 根据自定义 SQL 对象获取指定类型的列表。
    /// </summary>
    /// <typeparam name="TAny">返回的类型</typeparam>
    /// <param name="sql">自定义 SQL 对象</param>
    /// <returns>指定类型的列表</returns>
    public override List<TAny> GetList<TAny>(Sql sql)
    {
        return GetConnection().Query<TAny>(sql.GetSql<TEntity>(), sql.GetParams(), GetActiveTransaction(), commandTimeout: Timeout).ToList();
    }

    /// <summary>
    /// 根据自定义 SQL 对象获取数据字典集合。
    /// </summary>
    /// <param name="sql">自定义 SQL 对象</param>
    /// <returns>数据字典集合</returns>
    public override IEnumerable<IDictionary<string, object>> GetData(Sql sql)
    {
        return QueryData(sql.GetSql<TEntity>(), sql.GetParams());
    }

    /// <summary>
    /// 根据自定义 SQL 和排序条件获取分页数据。
    /// </summary>
    /// <param name="pageIndex">当前页码</param>
    /// <param name="pageSize">每页条数</param>
    /// <param name="sql">自定义 SQL 对象</param>
    /// <param name="orderBy">排序条件</param>
    /// <returns>分页结果</returns>
    public override Page<TEntity> GetPage(int pageIndex, int pageSize, Sql sql, string orderBy)
    {
        var result = GetConnection().GetPage<TEntity>(sql.SQL, orderBy, pageIndex - 1, pageSize, sql.GetDictionary(), GetActiveTransaction(), Timeout);

        var count = Count(sql);

        if (result == null)
            return new Page<TEntity>();
        else
            return new Page<TEntity>(result.ToList(), pageIndex, pageSize, count);
    }

    /// <summary>
    /// 用于 Group By 语句的分页。
    /// </summary>
    /// <typeparam name="TAny">返回的类型</typeparam>
    /// <param name="pageIndex">当前页码</param>
    /// <param name="pageSize">每页条数</param>
    /// <param name="tableName">表名</param>
    /// <param name="selectColumns">选择的列</param>
    /// <param name="sql">自定义 SQL 对象</param>
    /// <param name="orderBy">排序条件</param>
    /// <returns>分页结果</returns>
    public override Page<TAny> GetPage<TAny>(int pageIndex, int pageSize, string tableName, string selectColumns, Sql sql, string orderBy)
    {
        var result = GetConnection().GetPage<TAny>(tableName, selectColumns, sql.SQL, orderBy, pageIndex - 1, pageSize, sql.GetDictionary(), GetActiveTransaction(), Timeout);

        var count = CountForGroup(tableName, sql);

        if (result == null)
            return new Page<TAny>();
        else
            return new Page<TAny>(result.ToList(), pageIndex, pageSize, count);
    }

    /// <summary>
    /// 根据 Group By 的 SQL 获取总记录数。
    /// </summary>
    /// <param name="tableName">表名</param>
    /// <param name="sql">自定义 SQL 对象</param>
    /// <returns>记录总数</returns>
    private int CountForGroup(string tableName, Sql sql)
    {
        return GetConnection().ExecuteScalar<int>(sql.GetCountSqlForGroup(tableName), sql.GetParams(), GetActiveTransaction(), Timeout);
    }

    /// <summary>
    /// 根据自定义 SQL 和表名统计记录数。
    /// </summary>
    /// <param name="tableName">表名</param>
    /// <param name="sql">自定义 SQL 对象</param>
    /// <returns>记录总数</returns>
    public override int Count(string tableName, Sql sql)
    {
        return GetConnection().ExecuteScalar<int>(sql.GetCountSql<TEntity>(tableName, "*"), sql.GetParams(), GetActiveTransaction(), Timeout);
    }

    /// <summary>
    /// 根据自定义 SQL 统计记录数。
    /// </summary>
    /// <param name="sql">自定义 SQL 对象</param>
    /// <returns>记录总数</returns>
    public override int Count(Sql sql)
    {
        return GetConnection().ExecuteScalar<int>(sql.GetCountSql<TEntity>("", "*"), sql.GetParams(), GetActiveTransaction(), Timeout);
    }

    /// <summary>
    /// 根据自定义 SQL 和列名计算总和。
    /// </summary>
    /// <typeparam name="TResult">返回结果类型</typeparam>
    /// <param name="tableName">表名</param>
    /// <param name="sumBy">需要求和的列名</param>
    /// <param name="sql">自定义 SQL 对象</param>
    /// <returns>总和结果</returns>
    public override TResult Sum<TResult>(string tableName, string sumBy, Sql sql)
    {
        return GetConnection().ExecuteScalar<TResult>(sql.GetSumSql<TEntity>(tableName, sumBy), sql.GetParams(), GetActiveTransaction(), Timeout);
    }

    /// <summary>
    /// 根据自定义 SQL 和列名计算总和。
    /// </summary>
    /// <typeparam name="TResult">返回结果类型</typeparam>
    /// <param name="sumBy">需要求和的列名</param>
    /// <param name="sql">自定义 SQL 对象</param>
    /// <returns>总和结果</returns>
    public override TResult Sum<TResult>(string sumBy, Sql sql)
    {
        return GetConnection().ExecuteScalar<TResult>(sql.GetSumSql<TEntity>("", sumBy), sql.GetParams(), GetActiveTransaction(), Timeout);
    }

    /// <summary>
    /// 根据自定义 SQL 和列名计算最小值。
    /// </summary>
    /// <typeparam name="TResult">返回结果类型</typeparam>
    /// <param name="minBy">需要计算最小值的列名</param>
    /// <param name="sql">自定义 SQL 对象</param>
    /// <returns>最小值结果</returns>
    public override TResult Min<TResult>(string minBy, Sql sql)
    {
        return GetConnection().ExecuteScalar<TResult>(sql.GetMinSql<TEntity>(minBy), sql.GetParams(), GetActiveTransaction(), Timeout);
    }

    /// <summary>
    /// 根据自定义 SQL 和列名计算最大值。
    /// </summary>
    /// <typeparam name="TResult">返回结果类型</typeparam>
    /// <param name="maxBy">需要计算最大值的列名</param>
    /// <param name="sql">自定义 SQL 对象</param>
    /// <returns>最大值结果</returns>
    public override TResult Max<TResult>(string maxBy, Sql sql)
    {
        return GetConnection().ExecuteScalar<TResult>(sql.GetMaxSql<TEntity>(maxBy), sql.GetParams(), GetActiveTransaction(), Timeout);
    }

    /// <summary>
    /// 根据自定义 SQL 更新记录。
    /// </summary>
    /// <param name="sql">自定义 SQL 对象</param>
    public override void Update(Sql sql)
    {
        GetConnection().Execute(sql.GetUpdateSql<TEntity>(), sql.GetParams(), GetActiveTransaction(), Timeout);
    }


    /// <summary>
    /// 根据自定义 SQL 删除记录。
    /// </summary>
    /// <param name="sql">自定义 SQL 对象</param>
    public override void Delete(Sql sql)
    {
        GetConnection().Execute(sql.GetDeleteSql<TEntity>(), sql.GetParams(), GetActiveTransaction(), Timeout);
    }

    /// <summary>
    /// 执行存储过程。
    /// </summary>
    /// <param name="storedProcedure">存储过程名称</param>
    /// <param name="parameters">动态参数</param>
    /// <param name="commandTimeout">命令超时时间（可选）</param>
    public override void ExecuteStoredProcedure(string storedProcedure, DynamicParameters parameters, int? commandTimeout = null)
    {
        GetConnection().Execute(storedProcedure, parameters, GetActiveTransaction(), commandTimeout, CommandType.StoredProcedure);
    }

    /// <summary>
    /// 异步执行存储过程。
    /// </summary>
    /// <param name="storedProcedure">存储过程名称</param>
    /// <param name="parameters">动态参数</param>
    /// <param name="commandTimeout">命令超时时间（可选）</param>
    /// <returns>任务</returns>
    public override async Task ExecuteStoredProcedureAsync(string storedProcedure, DynamicParameters parameters, int? commandTimeout = null)
    {
        var connection = await GetConnectionAsync();
        var transaction = await GetActiveTransactionAsync();
        await connection.ExecuteAsync(storedProcedure, parameters, transaction, commandTimeout, CommandType.StoredProcedure);
    }

    /// <summary>
    /// 执行存储过程并返回指定类型的结果列表。
    /// </summary>
    /// <typeparam name="TAny">返回的类型</typeparam>
    /// <param name="storedProcedure">存储过程名称</param>
    /// <param name="parameters">动态参数</param>
    /// <param name="commandTimeout">命令超时时间（可选）</param>
    /// <returns>指定类型的结果列表</returns>
    public override List<TAny> ExecuteStoredProcedure<TAny>(string storedProcedure, DynamicParameters parameters, int? commandTimeout = null)
    {
        return GetConnection()
            .Query<TAny>(
                storedProcedure,
                parameters,
                GetActiveTransaction(),
                true,
                commandTimeout,
                CommandType.StoredProcedure)
            .ToList();
    }

    /// <summary>
    /// 异步执行存储过程并返回指定类型的结果列表。
    /// </summary>
    /// <typeparam name="TAny">返回的类型</typeparam>
    /// <param name="storedProcedure">存储过程名称</param>
    /// <param name="parameters">动态参数</param>
    /// <param name="commandTimeout">命令超时时间（可选）</param>
    /// <returns>指定类型的结果列表任务</returns>
    public override async Task<List<TAny>> ExecuteStoredProcedureAsync<TAny>(string storedProcedure, DynamicParameters parameters, int? commandTimeout = null)
    {
        var connection = await GetConnectionAsync();
        var transaction = await GetActiveTransactionAsync();
        var result = await connection.QueryAsync<TAny>(
            storedProcedure,
            parameters,
            transaction,
            commandTimeout,
            CommandType.StoredProcedure);
        return result.ToList();
    }

    /// <summary>
    /// 执行不带参数的存储过程。
    /// </summary>
    /// <param name="storedProcedure">存储过程名称</param>
    /// <param name="commandTimeout">命令超时时间（可选）</param>
    public override void ExecuteStoredProcedure(string storedProcedure, int? commandTimeout = null)
    {
        GetConnection().Execute(storedProcedure, null, GetActiveTransaction(), commandTimeout, CommandType.StoredProcedure);
    }

    /// <summary>
    /// 异步执行不带参数的存储过程。
    /// </summary>
    /// <param name="storedProcedure">存储过程名称</param>
    /// <param name="commandTimeout">命令超时时间（可选）</param>
    /// <returns>任务</returns>
    public override async Task ExecuteStoredProcedureAsync(string storedProcedure, int? commandTimeout = null)
    {
        var connection = await GetConnectionAsync();
        var transaction = await GetActiveTransactionAsync();
        await connection.ExecuteAsync(storedProcedure, null, transaction, commandTimeout, CommandType.StoredProcedure);
    }

    #endregion
}
