using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Abp.Domain.Entities;
using Abp.MultiTenancy;
using Abp.Reflection.Extensions;
using Abp.SQLHelper;
using Abp.Data.Pagination;
using Dapper;

namespace Abp.Dapper.Repositories;

/// <summary>
///     Base class to implement <see cref="IDapperRepository{TEntity,TPrimaryKey}" />.
///     It implements some methods in most simple way.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
/// <typeparam name="TPrimaryKey">The type of the primary key.</typeparam>
/// <seealso cref="IDapperRepository{TEntity,TPrimaryKey}" />
public abstract class AbpDapperRepositoryBase<TEntity, TPrimaryKey> : IDapperRepository<TEntity, TPrimaryKey> where TEntity : class, IEntity<TPrimaryKey>
{
    public static MultiTenancySides? MultiTenancySide { get; private set; }

    static AbpDapperRepositoryBase()
    {
        var attr = typeof(TEntity).GetSingleAttributeOfTypeOrBaseTypesOrNull<MultiTenancySideAttribute>();
        if (attr != null)
        {
            MultiTenancySide = attr.Side;
        }
    }

    public abstract TEntity Single(TPrimaryKey id);

    public abstract IEnumerable<TEntity> GetAll();

    public virtual Task<TEntity> SingleAsync(TPrimaryKey id)
    {
        return Task.FromResult(Single(id));
    }

    public virtual Task<IEnumerable<TEntity>> GetAllAsync()
    {
        return Task.FromResult(GetAll());
    }

    public abstract IEnumerable<TEntity> Query(string query, object parameters = null);

    public virtual Task<IEnumerable<TEntity>> QueryAsync(string query, object parameters = null)
    {
        return Task.FromResult(Query(query, parameters));
    }

    public abstract IEnumerable<TAny> Query<TAny>(string query, object parameters = null) where TAny : class;

    public virtual Task<IEnumerable<TAny>> QueryAsync<TAny>(string query, object parameters = null) where TAny : class
    {
        return Task.FromResult(Query<TAny>(query, parameters));
    }

    public abstract int Execute(string query, object parameters = null, CommandType? commandType = null);

    public virtual Task<int> ExecuteAsync(string query, object parameters = null, CommandType? commandType = null)
    {
        return Task.FromResult(Execute(query, parameters, commandType));
    }

    /// <inheritdoc />
    public virtual Task<int> ExecuteAsync(string query, object parameters, CommandType? commandType,
        CancellationToken cancellationToken)
    {
        return cancellationToken.IsCancellationRequested
            ? Task.FromCanceled<int>(cancellationToken)
            : ExecuteAsync(query, parameters, commandType);
    }

    /// <inheritdoc />
    [OverloadResolutionPriority(-1)]
    public virtual Task<int> ExecuteAsync(string query, object parameters, CommandType? commandType, int? commandTimeout)
    {
        return ((IDapperRepository<TEntity, TPrimaryKey>)this)
            .ExecuteAsync(query, parameters, commandType, commandTimeout, CancellationToken.None);
    }

    public abstract IEnumerable<TEntity> GetAll(Expression<Func<TEntity, bool>> predicate);

    public virtual Task<IEnumerable<TEntity>> GetAllAsync(Expression<Func<TEntity, bool>> predicate)
    {
        return Task.FromResult(GetAll(predicate));
    }

    public virtual Task<IEnumerable<TEntity>> GetAllPagedAsync(Expression<Func<TEntity, bool>> predicate, int pageNumber, int itemsPerPage, string sortingProperty, bool ascending = true)
    {
        return Task.FromResult(GetAllPaged(predicate, pageNumber, itemsPerPage, sortingProperty, ascending));
    }

    public abstract IEnumerable<TEntity> GetAllPaged(Expression<Func<TEntity, bool>> predicate, int pageNumber, int itemsPerPage, string sortingProperty, bool ascending = true);

    public abstract int Count(Expression<Func<TEntity, bool>> predicate);

    public virtual Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate)
    {
        return Task.FromResult(Count(predicate));
    }

    public abstract IEnumerable<TEntity> GetSet(Expression<Func<TEntity, bool>> predicate, int firstResult, int maxResults, string sortingProperty, bool ascending = true);

    public virtual Task<IEnumerable<TEntity>> GetSetAsync(Expression<Func<TEntity, bool>> predicate, int firstResult, int maxResults, string sortingProperty, bool ascending = true)
    {
        return Task.FromResult(GetSet(predicate, firstResult, maxResults, sortingProperty, ascending));
    }

    public virtual Task<IEnumerable<TEntity>> GetAllPagedAsync(Expression<Func<TEntity, bool>> predicate, int pageNumber, int itemsPerPage, bool ascending = true, params Expression<Func<TEntity, object>>[] sortingExpression)
    {
        return Task.FromResult(GetAllPaged(predicate, pageNumber, itemsPerPage, ascending, sortingExpression));
    }

    public abstract IEnumerable<TEntity> GetAllPaged(Expression<Func<TEntity, bool>> predicate, int pageNumber, int itemsPerPage, bool ascending = true, params Expression<Func<TEntity, object>>[] sortingExpression);

    public abstract IEnumerable<TEntity> GetSet(Expression<Func<TEntity, bool>> predicate, int firstResult, int maxResults, bool ascending = true, params Expression<Func<TEntity, object>>[] sortingExpression);

    public virtual Task<IEnumerable<TEntity>> GetSetAsync(Expression<Func<TEntity, bool>> predicate, int firstResult, int maxResults, bool ascending = true, params Expression<Func<TEntity, object>>[] sortingExpression)
    {
        return Task.FromResult(GetSet(predicate, firstResult, maxResults, ascending, sortingExpression));
    }

    public abstract void Insert(TEntity entity);

    public virtual Task InsertAsync(TEntity entity)
    {
        Insert(entity);
        return Task.FromResult(0);
    }

    public abstract void Update(TEntity entity);

    public virtual Task UpdateAsync(TEntity entity)
    {
        Update(entity);
        return Task.FromResult(0);
    }

    public abstract void Delete(TEntity entity);

    public virtual Task DeleteAsync(TEntity entity)
    {
        Delete(entity);
        return Task.FromResult(0);
    }

    public abstract void Delete(Expression<Func<TEntity, bool>> predicate);

    public virtual Task DeleteAsync(Expression<Func<TEntity, bool>> predicate)
    {
        Delete(predicate);
        return Task.FromResult(0);
    }

    public abstract TPrimaryKey InsertAndGetId(TEntity entity);

    public virtual Task<TPrimaryKey> InsertAndGetIdAsync(TEntity entity)
    {
        return Task.FromResult(InsertAndGetId(entity));
    }

    public abstract TEntity Single(Expression<Func<TEntity, bool>> predicate);

    public virtual Task<TEntity> SingleAsync(Expression<Func<TEntity, bool>> predicate)
    {
        return Task.FromResult(Single(predicate));
    }

    public abstract TEntity FirstOrDefault(TPrimaryKey id);

    public virtual Task<TEntity> FirstOrDefaultAsync(TPrimaryKey id)
    {
        return Task.FromResult(FirstOrDefault(id));
    }

    public virtual Task<TEntity> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate)
    {
        return Task.FromResult(FirstOrDefault(predicate));
    }

    public abstract TEntity FirstOrDefault(Expression<Func<TEntity, bool>> predicate);

    public abstract TEntity Get(TPrimaryKey id);

    public virtual Task<TEntity> GetAsync(TPrimaryKey id)
    {
        return Task.FromResult(Get(id));
    }

    protected static Expression<Func<TEntity, bool>> CreateEqualityExpressionForId(TPrimaryKey id)
    {
        ParameterExpression lambdaParam = Expression.Parameter(typeof(TEntity));

        var value = Convert.ChangeType(id, typeof(TPrimaryKey));
        var valueExpression = Expression.Constant(value, typeof(TPrimaryKey));

        BinaryExpression lambdaBody = Expression.Equal(
            Expression.PropertyOrField(lambdaParam, "Id"),
            valueExpression
        );

        return Expression.Lambda<Func<TEntity, bool>>(lambdaBody, lambdaParam);
    }

    // 经典仓的自定义基类无需补写 SQL 辅助操作。内置仓储实现下列扩展入口。
    private static NotSupportedException Unsupported([CallerMemberName] string operation = null)
        => new($"此仓储未实现 {operation}。");

    // 业务程序集曾通过本基类调用以下四个方法。经典程序集则从具体仓储开始覆写。
    // 内置仓储重新实现接口，将两种入口分派到同一组可覆写方法。
    private protected virtual IDapperRepository<TEntity, TPrimaryKey> CommandTarget => null;

    public virtual DbConnection GetConnection()
        => CommandTarget?.GetConnection() ?? throw Unsupported();

    [OverloadResolutionPriority(-1)]
    public virtual int Execute(string query, object parameters = null, CommandType? commandType = null, int? commandTimeout = null)
    {
        if (CommandTarget is { } target) return target.Execute(query, parameters, commandType, commandTimeout);
        if (commandTimeout.HasValue) throw Unsupported();
        return Execute(query, parameters, commandType);
    }

    public virtual Task<int> ExecuteAsync(string query, object parameters, CommandType? commandType,
        int? commandTimeout, CancellationToken cancellationToken)
    {
        if (CommandTarget is { } target) return target.ExecuteAsync(query, parameters, commandType, commandTimeout, cancellationToken);
        if (commandTimeout.HasValue) throw Unsupported();
        return ExecuteAsync(query, parameters, commandType, cancellationToken);
    }

    public virtual void Insert(TEntity entity, bool setIdentityInsertOn)
    {
        if (CommandTarget is { } target) target.Insert(entity, setIdentityInsertOn);
        else if (setIdentityInsertOn) throw Unsupported();
        else Insert(entity);
    }

    public virtual IEnumerable<IDictionary<string, object>> QueryData(string query, object parameters = null)
        => throw Unsupported();

    public virtual Task<IEnumerable<TEntity>> QueryAsync(
        string query,
        object parameters,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return QueryAsync(query, parameters);
    }

    public virtual Task<IEnumerable<TAny>> QueryAsync<TAny>(
        string query,
        object parameters,
        CancellationToken cancellationToken) where TAny : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        return QueryAsync<TAny>(query, parameters);
    }

    public virtual void Insert(IEnumerable<TEntity> entities)
    {
        foreach (var entity in entities) Insert(entity);
    }

    public virtual void InsertBulk(IEnumerable<TEntity> entities) => throw Unsupported();

    public virtual TPrimaryKey InsertAndGetId(TEntity entity, bool setIdentityInsertOn)
        => setIdentityInsertOn ? throw Unsupported() : InsertAndGetId(entity);

    #region 扩展

    public string GetTableName()
    {
        return DapperExtensions.DapperExtensions.GetTableName<TEntity>();
    }

    public Sql GetSelect()
    {
        return GetSelect("");
    }

    public Sql GetSelect(string sql, params object[] args)
    {
        //取得表名称
        var tableName = GetTableName();

        var select = new StringBuilder("Select * from ");

        select.AppendFormat("{0} {1}", tableName, sql);

        return Sql.Builder.Append(select.ToString(), args);
    }

    public Sql GetSelectBy(string selectBy)
    {
        return GetSelectBy(selectBy, "");
    }

    public Sql GetSelectBy(string selectBy, string sql, params object[] args)
    {
        //取得表名称
        var tableName = GetTableName();

        sql = "Select " + selectBy + " from " + tableName + " " + sql;

        return Sql.Builder.Append(sql, args);
    }

    public virtual List<TEntity> GetList(Sql sql) => throw Unsupported();

    public List<TEntity> GetList(string sql = "", params object[] args)
    {
        return GetList(new Sql(sql, args));
    }

    public virtual List<TAny> GetList<TAny>(string sql) => throw Unsupported();

    public virtual List<TAny> GetList<TAny>(Sql sql) => throw Unsupported();

    public List<TAny> GetList<TAny>(string columns, string sql, params object[] args)
    {
        return GetList<TAny>(new Sql(sql, args) { Columns = columns });
    }

    public List<TAny> GetList<TAny>(string columns, Sql sql)
    {
        sql.Columns = columns;

        return GetList<TAny>(sql);
    }

    public virtual IEnumerable<IDictionary<string, object>> GetData(Sql sql) => throw Unsupported();

    public IEnumerable<IDictionary<string, object>> GetData(string sql, params object[] args)
    {
        return GetData(new Sql(sql, args));
    }

    public TEntity SingleOrDefault(Sql sql)
    {
        return GetList(sql).SingleOrDefault();
    }

    public TEntity SingleOrDefault(string sql, params object[] args)
    {
        return SingleOrDefault(new Sql(sql, args));
    }

    public TAny SingleOrDefault<TAny>(string sql, params object[] args)
    {
        return SingleOrDefault<TAny>(new Sql(sql, args));
    }

    public TAny SingleOrDefault<TAny>(Sql sql)
    {
        return GetList<TAny>(sql).SingleOrDefault();
    }

    public TAny SingleOrDefault<TAny>(string columns, string sql, params object[] args)
    {
        return SingleOrDefault<TAny>(new Sql(sql, args) { Columns = columns });
    }

    public TAny SingleOrDefault<TAny>(string columns, Sql sql)
    {
        sql.Columns = columns;
        return SingleOrDefault<TAny>(sql);
    }

    public Page<TEntity> GetPage(int pageIndex, int pageSize, string sql, string orderBy, params object[] args)
    {
        return GetPage(pageIndex, pageSize, new Sql(sql, args), orderBy);
    }

    public virtual Page<TEntity> GetPage(int pageIndex, int pageSize, Sql sql, string orderBy) => throw Unsupported();

    public Page<TAny> GetPage<TAny>(int pageIndex, int pageSize, string tableName, string selectColumns, string sql, string orderBy, params object[] args)
    {
        return GetPage<TAny>(pageIndex, pageSize, tableName, selectColumns, new Sql(sql, args), orderBy);
    }

    public virtual Page<TAny> GetPage<TAny>(int pageIndex, int pageSize, string tableName, string selectColumns, Sql sql, string orderBy) => throw Unsupported();

    public Page<TAny> GetPage<TAny>(int pageIndex, int pageSize, string tableName, Sql sql, string orderBy)
    {
        return GetPage<TAny>(pageIndex, pageSize, tableName, "*", sql, orderBy);
    }

    public int Count()
    {
        return Count("");
    }

    public int Count(string sql, params object[] args)
    {
        return Count(new Sql(sql, args));
    }

    public virtual int Count(string tableName, Sql sql) => throw Unsupported();

    public virtual int Count(Sql sql) => throw Unsupported();

    public TResult Sum<TResult>(string sumBy)
    {
        return Sum<TResult>(sumBy, "");
    }

    public TResult Sum<TResult>(string sumBy, string sql, params object[] args)
    {
        return Sum<TResult>(sumBy, new Sql(sql, args));
    }

    public virtual TResult Sum<TResult>(string tableName, string sumBy, Sql sql) => throw Unsupported();

    public virtual TResult Sum<TResult>(string sumBy, Sql sql) => throw Unsupported();

    public TResult Min<TResult>(string minBy)
    {
        return Min<TResult>(minBy, "");
    }

    public TResult Min<TResult>(string minBy, string sql, params object[] args)
    {
        return Min<TResult>(minBy, new Sql(sql, args));
    }

    public virtual TResult Min<TResult>(string minBy, Sql sql) => throw Unsupported();

    public TResult Max<TResult>(string maxBy)
    {
        return Max<TResult>(maxBy, "");
    }

    public TResult Max<TResult>(string maxBy, string sql, params object[] args)
    {
        return Max<TResult>(maxBy, new Sql(sql, args));
    }

    public virtual TResult Max<TResult>(string maxBy, Sql sql) => throw Unsupported();

    public void Update(string sql, params object[] args)
    {
        Update(new Sql(sql, args));
    }

    public virtual void Update(Sql sql) => throw Unsupported();

    public void Delete()
    {
        Delete("");
    }

    public void Delete(string sql, params object[] args)
    {
        Delete(new Sql(sql, args));
    }

    public virtual void Delete(Sql sql) => throw Unsupported();

    public virtual void ExecuteStoredProcedure(string storedProcedure, DynamicParameters parameters, int? commandTimeout = null) => throw Unsupported();

    public virtual Task ExecuteStoredProcedureAsync(string storedProcedure, DynamicParameters parameters, int? commandTimeout = null) => throw Unsupported();

    public virtual List<TAny> ExecuteStoredProcedure<TAny>(string storedProcedure, DynamicParameters parameters, int? commandTimeout = null) => throw Unsupported();

    public virtual Task<List<TAny>> ExecuteStoredProcedureAsync<TAny>(string storedProcedure, DynamicParameters parameters, int? commandTimeout = null) => throw Unsupported();

    public virtual void ExecuteStoredProcedure(string storedProcedure, int? commandTimeout = null) => throw Unsupported();

    public virtual Task ExecuteStoredProcedureAsync(string storedProcedure, int? commandTimeout = null) => throw Unsupported();

    #endregion
}
