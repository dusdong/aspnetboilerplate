using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using Dapper;
using Abp.Data.Pagination;
using Abp.SQLHelper;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

using Abp.Domain.Entities;
using Abp.Domain.Repositories;

using JetBrains.Annotations;

namespace Abp.Dapper.Repositories
{
    /// <summary>
    ///     Dapper repository abstraction interface.
    /// </summary>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <typeparam name="TPrimaryKey">The type of the primary key.</typeparam>
    /// <seealso cref="IDapperRepository{TEntity,TPrimaryKey}" />
    public interface IDapperRepository<TEntity, TPrimaryKey> : IRepository where TEntity : class, IEntity<TPrimaryKey>
    {
        /// <summary>
        ///     Gets the specified identifier.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns></returns>
        [NotNull]
        TEntity Single([NotNull] TPrimaryKey id);

        /// <summary>
        ///     Gets the Entity with specified predicate
        /// </summary>
        /// <param name="predicate"></param>
        /// <returns></returns>
        [NotNull]
        TEntity Single(Expression<Func<TEntity, bool>> predicate);

        /// <summary>
        ///     Gets the Entity with specified predicate
        /// </summary>
        /// <param name="predicate"></param>
        /// <returns></returns>
        Task<TEntity> SingleAsync(Expression<Func<TEntity, bool>> predicate);

        /// <summary>
        ///     Gets the asynchronous.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns></returns>
        [NotNull]
        Task<TEntity> SingleAsync([NotNull] TPrimaryKey id);

        /// <summary>
        ///     Gets the specified identifier.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns></returns>
        [NotNull]
        TEntity Get([NotNull] TPrimaryKey id);

        /// <summary>
        ///     Gets the asynchronous.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns></returns>
        [NotNull]
        Task<TEntity> GetAsync([NotNull] TPrimaryKey id);

        /// <summary>
        ///     Gets the specified identifier.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns></returns>
        [CanBeNull]
        TEntity FirstOrDefault([NotNull] TPrimaryKey id);

        /// <summary>
        ///     Gets the specified identifier.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns></returns>
        [CanBeNull]
        Task<TEntity> FirstOrDefaultAsync([NotNull] TPrimaryKey id);

        /// <summary>
        ///     Gets the Entity with specified predicate
        /// </summary>
        /// <param name="predicate"></param>
        /// <returns></returns>
        [CanBeNull]
        Task<TEntity> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate);

        /// <summary>
        ///     Gets the Entity with specified predicate
        /// </summary>
        /// <param name="predicate"></param>
        /// <returns></returns>
        [CanBeNull]
        TEntity FirstOrDefault(Expression<Func<TEntity, bool>> predicate);

        /// <summary>
        ///     Gets the list.
        /// </summary>
        /// <returns></returns>
        [NotNull]
        IEnumerable<TEntity> GetAll();

        /// <summary>
        ///     Gets the list asynchronous.
        /// </summary>
        /// <returns></returns>
        [NotNull]
        Task<IEnumerable<TEntity>> GetAllAsync();

        /// <summary>
        ///     Gets the list.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <returns></returns>
        [NotNull]
        IEnumerable<TEntity> GetAll([NotNull] Expression<Func<TEntity, bool>> predicate);

        /// <summary>
        ///     Gets the list asynchronous.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <returns></returns>
        [NotNull]
        Task<IEnumerable<TEntity>> GetAllAsync([NotNull] Expression<Func<TEntity, bool>> predicate);

        /// <summary>
        ///     Gets the list paged asynchronous.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <param name="pageNumber">The page number.</param>
        /// <param name="itemsPerPage">The items per page.</param>
        /// <param name="sortingProperty">The sorting property.</param>
        /// <param name="ascending">if set to <c>true</c> [ascending].</param>
        /// <returns></returns>
        [NotNull]
        Task<IEnumerable<TEntity>> GetAllPagedAsync([NotNull] Expression<Func<TEntity, bool>> predicate, int pageNumber, int itemsPerPage, [NotNull] string sortingProperty, bool ascending = true);

        /// <summary>
        ///     Gets the list paged asynchronous.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <param name="pageNumber">The page number.</param>
        /// <param name="itemsPerPage">The items per page.</param>
        /// <param name="sortingExpression">The sorting expression.</param>
        /// <param name="ascending">if set to <c>true</c> [ascending].</param>
        /// <returns></returns>
        [NotNull]
        Task<IEnumerable<TEntity>> GetAllPagedAsync([NotNull] Expression<Func<TEntity, bool>> predicate, int pageNumber, int itemsPerPage, bool ascending = true, [NotNull] params Expression<Func<TEntity, object>>[] sortingExpression);

        /// <summary>
        ///     Gets the list paged.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <param name="pageNumber">The page number.</param>
        /// <param name="itemsPerPage">The items per page.</param>
        /// <param name="sortingProperty">The sorting property.</param>
        /// <param name="ascending">if set to <c>true</c> [ascending].</param>
        /// <returns></returns>
        [NotNull]
        IEnumerable<TEntity> GetAllPaged([NotNull] Expression<Func<TEntity, bool>> predicate, int pageNumber, int itemsPerPage, [NotNull] string sortingProperty, bool ascending = true);

        /// <summary>
        ///     Gets the list paged.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <param name="pageNumber">The page number.</param>
        /// <param name="itemsPerPage">The items per page.</param>
        /// <param name="sortingExpression">The sorting expression.</param>
        /// <param name="ascending">if set to <c>true</c> [ascending].</param>
        /// <returns></returns>
        [NotNull]
        IEnumerable<TEntity> GetAllPaged([NotNull] Expression<Func<TEntity, bool>> predicate, int pageNumber, int itemsPerPage, bool ascending = true, [NotNull] params Expression<Func<TEntity, object>>[] sortingExpression);

        /// <summary>
        ///     Counts the specified predicate.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <returns></returns>
        int Count([NotNull] Expression<Func<TEntity, bool>> predicate);

        /// <summary>
        ///     Counts the asynchronous.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <returns></returns>
        [NotNull]
        Task<int> CountAsync([NotNull] Expression<Func<TEntity, bool>> predicate);

        /// <summary>
        ///     Queries the specified query.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <param name="parameters">The parameters.</param>
        /// <returns></returns>
        [NotNull]
        IEnumerable<TEntity> Query([NotNull] string query, [CanBeNull] object parameters = null);

        /// <summary>
        ///     Queries the asynchronous.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <param name="parameters">The parameters.</param>
        /// <returns></returns>
        [NotNull]
        Task<IEnumerable<TEntity>> QueryAsync([NotNull] string query, [CanBeNull] object parameters = null);

        /// <summary>
        ///     Queries the specified query.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <param name="parameters">The parameters.</param>
        /// <returns></returns>
        [NotNull]
        IEnumerable<TAny> Query<TAny>([NotNull] string query, [CanBeNull] object parameters = null) where TAny : class;

        /// <summary>
        ///     Queries the specified query.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <param name="parameters">The parameters.</param>
        /// <returns></returns>
        [NotNull]
        Task<IEnumerable<TAny>> QueryAsync<TAny>([NotNull] string query, [CanBeNull] object parameters = null) where TAny : class;

        /// <summary>
        ///     Executes the given query text
        /// </summary>
        /// <param name="query">The query.</param>
        /// <param name="parameters">The parameters.</param>
        /// <param name="commandType">Command type.</param>
        /// <returns></returns>
        int Execute([NotNull] string query, [CanBeNull] object parameters = null, CommandType? commandType = null);

        /// <summary>
        /// 执行指定命令并将超时交给数据库驱动。自定义仓储可覆写以支持显式超时。
        /// </summary>
        [OverloadResolutionPriority(-1)]
        int Execute([NotNull] string query, [CanBeNull] object parameters = null, CommandType? commandType = null, int? commandTimeout = null)
        {
            if (commandTimeout.HasValue)
            {
                throw new NotSupportedException("当前仓储未实现按命令设置超时。");
            }

            return Execute(query, parameters, commandType);
        }

        /// <summary>
        ///     Executes as async the given query text
        /// </summary>
        /// <param name="query"></param>
        /// <param name="parameters"></param>
        /// <param name="commandType">Command type.</param>
        Task<int> ExecuteAsync([NotNull] string query, [CanBeNull] object parameters = null, CommandType? commandType = null);

        /// <summary>
        /// 异步执行 SQL。框架仓储向数据库命令传递令牌，已有自定义实现默认在调用前响应取消。
        /// </summary>
        Task<int> ExecuteAsync([NotNull] string query, [CanBeNull] object parameters, CommandType? commandType,
            CancellationToken cancellationToken)
        {
            return cancellationToken.IsCancellationRequested
                ? Task.FromCanceled<int>(cancellationToken)
                : ExecuteAsync(query, parameters, commandType);
        }

        /// <summary>
        /// 使用显式命令超时执行 SQL。四个实参均为必填，未指定类型的 default 保留原取消重载的解析。
        /// </summary>
        [OverloadResolutionPriority(-1)]
        Task<int> ExecuteAsync([NotNull] string query, [CanBeNull] object parameters = null, CommandType? commandType = null, int? commandTimeout = null)
        {
            return ExecuteAsync(query, parameters, commandType, commandTimeout, CancellationToken.None);
        }

        /// <summary>
        /// 异步执行 SQL，并使用调用方指定的超时和取消令牌。
        /// </summary>
        Task<int> ExecuteAsync([NotNull] string query, [CanBeNull] object parameters, CommandType? commandType,
            int? commandTimeout, CancellationToken cancellationToken)
        {
            if (commandTimeout.HasValue)
            {
                throw new NotSupportedException("当前仓储未实现按命令设置异步超时。");
            }

            return ExecuteAsync(query, parameters, commandType, cancellationToken);
        }

        /// <summary>
        ///     Gets the set.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <param name="firstResult">The first result.</param>
        /// <param name="maxResults">The maximum results.</param>
        /// <param name="sortingProperty">The sorting property.</param>
        /// <param name="ascending">if set to <c>true</c> [ascending].</param>
        /// <returns></returns>
        [NotNull]
        IEnumerable<TEntity> GetSet([NotNull] Expression<Func<TEntity, bool>> predicate, int firstResult, int maxResults, [NotNull] string sortingProperty, bool ascending = true);

        /// <summary>
        ///     Gets the set.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <param name="firstResult">The first result.</param>
        /// <param name="maxResults">The maximum results.</param>
        /// <param name="sortingExpression">The sorting expression.</param>
        /// <param name="ascending">if set to <c>true</c> [ascending].</param>
        /// <returns></returns>
        [NotNull]
        IEnumerable<TEntity> GetSet([NotNull] Expression<Func<TEntity, bool>> predicate, int firstResult, int maxResults, bool ascending = true, [NotNull] params Expression<Func<TEntity, object>>[] sortingExpression);

        /// <summary>
        ///     Gets the set asynchronous.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <param name="firstResult">The first result.</param>
        /// <param name="maxResults">The maximum results.</param>
        /// <param name="sortingProperty">The sorting property.</param>
        /// <param name="ascending">if set to <c>true</c> [ascending].</param>
        /// <returns></returns>
        [NotNull]
        Task<IEnumerable<TEntity>> GetSetAsync([NotNull] Expression<Func<TEntity, bool>> predicate, int firstResult, int maxResults, [NotNull] string sortingProperty, bool ascending = true);

        /// <summary>
        ///     Gets the set asynchronous.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <param name="firstResult">The first result.</param>
        /// <param name="maxResults">The maximum results.</param>
        /// <param name="ascending">if set to <c>true</c> [ascending].</param>
        /// <param name="sortingExpression">The sorting expression.</param>
        /// <returns></returns>
        [NotNull]
        Task<IEnumerable<TEntity>> GetSetAsync([NotNull] Expression<Func<TEntity, bool>> predicate, int firstResult, int maxResults, bool ascending = true, [NotNull] params Expression<Func<TEntity, object>>[] sortingExpression);

        /// <summary>
        ///     Inserts the specified entity.
        /// </summary>
        /// <param name="entity">The entity.</param>
        void Insert([NotNull] TEntity entity);

        /// <summary>
        /// 插入实体。启用 SQL Server 标识列插入时保留调用方提供的键值。
        /// </summary>
        void Insert([NotNull] TEntity entity, bool setIdentityInsertOn)
        {
            if (setIdentityInsertOn)
            {
                throw new NotSupportedException("当前仓储未实现显式标识列插入。");
            }

            Insert(entity);
        }

        /// <summary>
        ///     Inserts the and get identifier.
        /// </summary>
        /// <param name="entity">The entity.</param>
        TPrimaryKey InsertAndGetId([NotNull] TEntity entity);

        /// <summary>
        ///     Inserts the asynchronous.
        /// </summary>
        /// <param name="entity">The entity.</param>
        /// <returns></returns>
        [NotNull]
        Task InsertAsync([NotNull] TEntity entity);

        /// <summary>
        ///     Inserts the and get identifier asynchronous.
        /// </summary>
        /// <param name="entity">The entity.</param>
        /// <returns></returns>
        [NotNull]
        Task<TPrimaryKey> InsertAndGetIdAsync([NotNull] TEntity entity);

        /// <summary>
        ///     Updates the specified entity.
        /// </summary>
        /// <param name="entity">The entity.</param>
        void Update([NotNull] TEntity entity);

        /// <summary>
        ///     Updates the asynchronous.
        /// </summary>
        /// <param name="entity">The entity.</param>
        [NotNull]
        Task UpdateAsync([NotNull] TEntity entity);

        /// <summary>
        ///     Deletes the specified entity.
        /// </summary>
        /// <param name="entity">The entity.</param>
        void Delete([NotNull] TEntity entity);

        /// <summary>
        ///     Deletes the specified entity.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        void Delete([NotNull] Expression<Func<TEntity, bool>> predicate);

        /// <summary>
        ///     Deletes the specified entity.
        /// </summary>
        /// <param name="entity">The entity.</param>
        /// <returns></returns>
        [NotNull]
        Task DeleteAsync([NotNull] TEntity entity);

        /// <summary>
        ///     Deletes the asynchronous.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <returns></returns>
        [NotNull]
        Task DeleteAsync([NotNull] Expression<Func<TEntity, bool>> predicate);

        // 原有第三方实现只需提供经典契约。内置仓储覆盖所有扩展，避免给旧实现增加抽象成员。
        private static NotSupportedException Unsupported([CallerMemberName] string operation = null)
            => new($"此仓储未实现 {operation}。");

        DbConnection GetConnection() => throw Unsupported();

        IEnumerable<IDictionary<string, object>> QueryData(string query, object parameters = null)
            => throw Unsupported();

        /// <summary>
        ///     使用取消令牌异步查询实体集合。
        /// </summary>
        /// <param name="query">SQL 查询语句。</param>
        /// <param name="parameters">查询参数。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        /// <returns>实体集合任务。</returns>
        [NotNull]
        Task<IEnumerable<TEntity>> QueryAsync(
            [NotNull] string query,
            [CanBeNull] object parameters,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return QueryAsync(query, parameters);
        }

        /// <summary>
        ///     使用取消令牌异步查询指定类型的集合。
        /// </summary>
        /// <typeparam name="TAny">返回类型。</typeparam>
        /// <param name="query">SQL 查询语句。</param>
        /// <param name="parameters">查询参数。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        /// <returns>指定类型的集合任务。</returns>
        [NotNull]
        Task<IEnumerable<TAny>> QueryAsync<TAny>(
            [NotNull] string query,
            [CanBeNull] object parameters,
            CancellationToken cancellationToken) where TAny : class
        {
            cancellationToken.ThrowIfCancellationRequested();
            return QueryAsync<TAny>(query, parameters);
        }

        void Insert(IEnumerable<TEntity> entities)
        {
            foreach (var entity in entities) Insert(entity);
        }

        void InsertBulk(IEnumerable<TEntity> entities) => throw Unsupported();

        TPrimaryKey InsertAndGetId(TEntity entity, bool setIdentityInsertOn)
            => setIdentityInsertOn ? throw Unsupported() : InsertAndGetId(entity);

        #region 扩展

        string GetTableName() => throw Unsupported();

        Sql GetSelect() => throw Unsupported();

        Sql GetSelect(string sql, params object[] args) => throw Unsupported();

        Sql GetSelectBy(string selectBy) => throw Unsupported();

        Sql GetSelectBy(string selectBy, string sql, params object[] args) => throw Unsupported();

        List<TEntity> GetList(Sql sql) => throw Unsupported();

        List<TEntity> GetList(string sql = "", params object[] args) => throw Unsupported();

        List<TAny> GetList<TAny>(string sql) => throw Unsupported();

        List<TAny> GetList<TAny>(Sql sql) => throw Unsupported();

        List<TAny> GetList<TAny>(string columns, string sql, params object[] args) => throw Unsupported();

        List<TAny> GetList<TAny>(string columns, Sql sql) => throw Unsupported();

        IEnumerable<IDictionary<string, object>> GetData(Sql sql) => throw Unsupported();

        IEnumerable<IDictionary<string, object>> GetData(string sql, params object[] args) => throw Unsupported();

        TEntity SingleOrDefault(Sql sql) => throw Unsupported();

        TEntity SingleOrDefault(string sql, params object[] args) => throw Unsupported();

        TAny SingleOrDefault<TAny>(string sql, params object[] args) => throw Unsupported();

        TAny SingleOrDefault<TAny>(Sql sql) => throw Unsupported();

        TAny SingleOrDefault<TAny>(string columns, string sql, params object[] args) => throw Unsupported();

        TAny SingleOrDefault<TAny>(string columns, Sql sql) => throw Unsupported();

        Page<TEntity> GetPage(int pageIndex, int pageSize, string sql, string orderBy, params object[] args) => throw Unsupported();

        Page<TEntity> GetPage(int pageIndex, int pageSize, Sql sql, string orderBy) => throw Unsupported();

        Page<TAny> GetPage<TAny>(int pageIndex, int pageSize, string tableName, string selectColumns, string sql, string orderBy, params object[] args) => throw Unsupported();

        Page<TAny> GetPage<TAny>(int pageIndex, int pageSize, string tableName, string selectColumns, Sql sql, string orderBy) => throw Unsupported();

        Page<TAny> GetPage<TAny>(int pageIndex, int pageSize, string tableName, Sql sql, string orderBy) => throw Unsupported();

        int Count(string sql, params object[] args) => throw Unsupported();

        int Count(string tableName, Sql sql) => throw Unsupported();

        int Count(Sql sql) => throw Unsupported();

        int Count() => throw Unsupported();

        TResult Sum<TResult>(string sumBy) => throw Unsupported();

        TResult Sum<TResult>(string tableName, string sumBy, Sql sql) => throw Unsupported();

        TResult Sum<TResult>(string sumBy, Sql sql) => throw Unsupported();

        TResult Sum<TResult>(string sumBy, string sql, params object[] args) => throw Unsupported();

        TResult Min<TResult>(string minBy) => throw Unsupported();

        TResult Min<TResult>(string minBy, Sql sql) => throw Unsupported();

        TResult Min<TResult>(string minBy, string sql, params object[] args) => throw Unsupported();

        TResult Max<TResult>(string maxBy) => throw Unsupported();

        TResult Max<TResult>(string maxBy, Sql sql) => throw Unsupported();

        TResult Max<TResult>(string maxBy, string sql, params object[] args) => throw Unsupported();

        void Update(string sql, params object[] args) => throw Unsupported();

        void Update(Sql sql) => throw Unsupported();

        void Delete() => throw Unsupported();

        void Delete(string sql, params object[] args) => throw Unsupported();

        void Delete(Sql sql) => throw Unsupported();

        void ExecuteStoredProcedure(string storedProcedure, DynamicParameters parameters, int? commandTimeout = null) => throw Unsupported();

        Task ExecuteStoredProcedureAsync(string storedProcedure, DynamicParameters parameters, int? commandTimeout = null) => throw Unsupported();

        List<TAny> ExecuteStoredProcedure<TAny>(string storedProcedure, DynamicParameters parameters, int? commandTimeout = null) => throw Unsupported();

        Task<List<TAny>> ExecuteStoredProcedureAsync<TAny>(string storedProcedure, DynamicParameters parameters, int? commandTimeout = null) => throw Unsupported();

        void ExecuteStoredProcedure(string storedProcedure, int? commandTimeout = null) => throw Unsupported();

        Task ExecuteStoredProcedureAsync(string storedProcedure, int? commandTimeout = null) => throw Unsupported();

        #endregion
    }
}
