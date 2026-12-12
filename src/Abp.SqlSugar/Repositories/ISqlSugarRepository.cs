using System.Linq.Expressions;
using Abp.Domain.Entities;
using Abp.Domain.Repositories;
using SqlSugar;

namespace Abp.SqlSugar.Repositories;

/// <summary>
/// SqlSugar 仓储接口
/// </summary>
/// <typeparam name="TEntity">实体类型</typeparam>
/// <typeparam name="TPrimaryKey">主键类型</typeparam>
public interface ISqlSugarRepository<TEntity, TPrimaryKey> : IRepository where TEntity : class, IEntity<TPrimaryKey>, new()
{
    /// <summary>
    /// 获取 SqlSugar 客户端实例
    /// </summary>
    ISqlSugarClient SqlSugarClient { get; }

    /// <summary>
    /// 获取 ADO 对象，用于执行原生 SQL 查询和存储过程
    /// </summary>
    IAdo Ado { get; }

    /// <summary>
    /// 获取 SqlSugar 查询对象
    /// </summary>
    ISugarQueryable<TEntity> Queryable();

    /// <summary>
    /// 获取 SqlSugar 更新对象
    /// </summary>
    IUpdateable<TEntity> Updateable();

    /// <summary>
    /// 获取 SqlSugar 删除对象
    /// </summary>
    IDeleteable<TEntity> Deleteable();

    /// <summary>
    /// 获取 SqlSugar 插入对象
    /// </summary>
    IInsertable<TEntity> Insertable(TEntity entity);

    /// <summary>
    /// 获取 SqlSugar 插入对象 (批量)
    /// </summary>
    IInsertable<TEntity> Insertable(List<TEntity> entities);

    /// <summary>
    /// 根据主键获取实体
    /// </summary>
    /// <param name="id">主键</param>
    /// <returns>实体</returns>
    TEntity Get(TPrimaryKey id);

    /// <summary>
    /// 根据主键获取实体（异步）
    /// </summary>
    /// <param name="id">主键</param>
    /// <returns>实体</returns>
    Task<TEntity> GetAsync(TPrimaryKey id);

    /// <summary>
    /// 根据主键获取实体，如果不存在则返回 null
    /// </summary>
    /// <param name="id">主键</param>
    /// <returns>实体或 null</returns>
    TEntity? FirstOrDefault(TPrimaryKey id);

    /// <summary>
    /// 根据主键获取实体，如果不存在则返回 null（异步）
    /// </summary>
    /// <param name="id">主键</param>
    /// <returns>实体或 null</returns>
    Task<TEntity?> FirstOrDefaultAsync(TPrimaryKey id);

    /// <summary>
    /// 根据条件获取第一个实体，如果不存在则返回 null
    /// </summary>
    /// <param name="predicate">查询条件</param>
    /// <returns>实体或 null</returns>
    TEntity? FirstOrDefault(Expression<Func<TEntity, bool>> predicate);

    /// <summary>
    /// 根据条件获取第一个实体，如果不存在则返回 null（异步）
    /// </summary>
    /// <param name="predicate">查询条件</param>
    /// <returns>实体或 null</returns>
    Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate);

    /// <summary>
    /// 插入实体
    /// </summary>
    /// <param name="entity">实体</param>
    /// <returns>插入后的实体</returns>
    TEntity Insert(TEntity entity);

    /// <summary>
    /// 插入实体（异步）
    /// </summary>
    /// <param name="entity">实体</param>
    /// <returns>插入后的实体</returns>
    Task<TEntity> InsertAsync(TEntity entity);

    /// <summary>
    /// 插入实体（启用 IDENTITY_INSERT，允许显式设置 identity 列的值）
    /// </summary>
    /// <param name="entity">实体</param>
    /// <returns>插入后的实体</returns>
    TEntity InsertWithIdentity(TEntity entity);

    /// <summary>
    /// 插入实体（启用 IDENTITY_INSERT，允许显式设置 identity 列的值）（异步）
    /// </summary>
    /// <param name="entity">实体</param>
    /// <returns>插入后的实体</returns>
    Task<TEntity> InsertWithIdentityAsync(TEntity entity);

    /// <summary>
    /// 插入实体并返回主键
    /// </summary>
    /// <param name="entity">实体</param>
    /// <returns>主键</returns>
    TPrimaryKey InsertAndGetId(TEntity entity);

    /// <summary>
    /// 插入实体并返回主键（异步）
    /// </summary>
    /// <param name="entity">实体</param>
    /// <returns>主键</returns>
    Task<TPrimaryKey> InsertAndGetIdAsync(TEntity entity);

    /// <summary>
    /// 插入或更新实体
    /// </summary>
    /// <param name="entity">实体</param>
    /// <returns>实体</returns>
    TEntity InsertOrUpdate(TEntity entity);

    /// <summary>
    /// 插入或更新实体（异步）
    /// </summary>
    /// <param name="entity">实体</param>
    /// <returns>实体</returns>
    Task<TEntity> InsertOrUpdateAsync(TEntity entity);

    /// <summary>
    /// 插入或更新实体并返回主键
    /// </summary>
    /// <param name="entity">实体</param>
    /// <returns>主键</returns>
    TPrimaryKey InsertOrUpdateAndGetId(TEntity entity);

    /// <summary>
    /// 插入或更新实体并返回主键（异步）
    /// </summary>
    /// <param name="entity">实体</param>
    /// <returns>主键</returns>
    Task<TPrimaryKey> InsertOrUpdateAndGetIdAsync(TEntity entity);

    /// <summary>
    /// 更新实体
    /// </summary>
    /// <param name="entity">实体</param>
    /// <returns>更新后的实体</returns>
    TEntity Update(TEntity entity);

    /// <summary>
    /// 更新实体（异步）
    /// </summary>
    /// <param name="entity">实体</param>
    /// <returns>更新后的实体</returns>
    Task<TEntity> UpdateAsync(TEntity entity);

    /// <summary>
    /// 根据主键更新实体
    /// </summary>
    /// <param name="id">主键</param>
    /// <param name="updateAction">更新操作</param>
    /// <returns>更新后的实体</returns>
    TEntity Update(TPrimaryKey id, Action<TEntity> updateAction);

    /// <summary>
    /// 根据主键更新实体（异步）
    /// </summary>
    /// <param name="id">主键</param>
    /// <param name="updateAction">更新操作</param>
    /// <returns>更新后的实体</returns>
    Task<TEntity> UpdateAsync(TPrimaryKey id, Func<TEntity, Task> updateAction);

    /// <summary>
    /// 删除实体
    /// </summary>
    /// <param name="entity">实体</param>
    void Delete(TEntity entity);

    /// <summary>
    /// 删除实体（异步）
    /// </summary>
    /// <param name="entity">实体</param>
    Task DeleteAsync(TEntity entity);

    /// <summary>
    /// 根据主键删除实体
    /// </summary>
    /// <param name="id">主键</param>
    void Delete(TPrimaryKey id);

    /// <summary>
    /// 根据主键删除实体（异步）
    /// </summary>
    /// <param name="id">主键</param>
    Task DeleteAsync(TPrimaryKey id);

    /// <summary>
    /// 根据条件删除实体
    /// </summary>
    /// <param name="predicate">条件</param>
    void Delete(Expression<Func<TEntity, bool>> predicate);

    /// <summary>
    /// 根据条件删除实体（异步）
    /// </summary>
    /// <param name="predicate">条件</param>
    Task DeleteAsync(Expression<Func<TEntity, bool>> predicate);

    /// <summary>
    /// 获取总数
    /// </summary>
    /// <returns>总数</returns>
    int Count();

    /// <summary>
    /// 获取总数（异步）
    /// </summary>
    /// <returns>总数</returns>
    Task<int> CountAsync();

    /// <summary>
    /// 根据条件获取总数
    /// </summary>
    /// <param name="predicate">条件</param>
    /// <returns>总数</returns>
    int Count(Expression<Func<TEntity, bool>> predicate);

    /// <summary>
    /// 根据条件获取总数（异步）
    /// </summary>
    /// <param name="predicate">条件</param>
    /// <returns>总数</returns>
    Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate);

    /// <summary>
    /// 获取长整型总数
    /// </summary>
    /// <returns>总数</returns>
    long LongCount();

    /// <summary>
    /// 获取长整型总数（异步）
    /// </summary>
    /// <returns>总数</returns>
    Task<long> LongCountAsync();

    /// <summary>
    /// 根据条件获取长整型总数
    /// </summary>
    /// <param name="predicate">条件</param>
    /// <returns>总数</returns>
    long LongCount(Expression<Func<TEntity, bool>> predicate);

    /// <summary>
    /// 根据条件获取长整型总数（异步）
    /// </summary>
    /// <param name="predicate">条件</param>
    /// <returns>总数</returns>
    Task<long> LongCountAsync(Expression<Func<TEntity, bool>> predicate);

    /// <summary>
    /// 获取所有实体列表
    /// </summary>
    /// <returns>实体列表</returns>
    List<TEntity> GetAllList();

    /// <summary>
    /// 获取所有实体列表（异步）
    /// </summary>
    /// <returns>实体列表</returns>
    Task<List<TEntity>> GetAllListAsync();

    /// <summary>
    /// 根据条件获取实体列表
    /// </summary>
    /// <param name="predicate">条件</param>
    /// <returns>实体列表</returns>
    List<TEntity> GetAllList(Expression<Func<TEntity, bool>> predicate);

    /// <summary>
    /// 根据条件获取实体列表（异步）
    /// </summary>
    /// <param name="predicate">条件</param>
    /// <returns>实体列表</returns>
    Task<List<TEntity>> GetAllListAsync(Expression<Func<TEntity, bool>> predicate);

    // Raw SQL
    /// <summary>
    /// 执行 SQL 查询
    /// </summary>
    /// <param name="query">SQL 语句</param>
    /// <param name="parameters">参数</param>
    /// <returns>实体集合</returns>
    IEnumerable<TEntity> Query(string query, object? parameters = null);

    /// <summary>
    /// 执行 SQL 查询（异步）
    /// </summary>
    /// <param name="query">SQL 语句</param>
    /// <param name="parameters">参数</param>
    /// <returns>实体集合</returns>
    Task<IEnumerable<TEntity>> QueryAsync(string query, object? parameters = null);

    /// <summary>
    /// 执行 SQL 查询并返回指定类型
    /// </summary>
    /// <typeparam name="TAny">返回类型</typeparam>
    /// <param name="query">SQL 语句</param>
    /// <param name="parameters">参数</param>
    /// <returns>指定类型的集合</returns>
    IEnumerable<TAny> Query<TAny>(string query, object? parameters = null) where TAny : class;

    /// <summary>
    /// 执行 SQL 查询并返回指定类型（异步）
    /// </summary>
    /// <typeparam name="TAny">返回类型</typeparam>
    /// <param name="query">SQL 语句</param>
    /// <param name="parameters">参数</param>
    /// <returns>指定类型的集合</returns>
    Task<IEnumerable<TAny>> QueryAsync<TAny>(string query, object? parameters = null) where TAny : class;

    /// <summary>
    /// 执行 SQL 命令
    /// </summary>
    /// <param name="query">SQL 语句</param>
    /// <param name="parameters">参数</param>
    /// <returns>受影响行数</returns>
    int Execute(string query, object? parameters = null);

    /// <summary>
    /// 执行 SQL 命令（异步）
    /// </summary>
    /// <param name="query">SQL 语句</param>
    /// <param name="parameters">参数</param>
    /// <returns>受影响行数</returns>
    Task<int> ExecuteAsync(string query, object? parameters = null);

    // Paging & Set
    /// <summary>
    /// 分页获取实体列表
    /// </summary>
    /// <param name="predicate">条件</param>
    /// <param name="pageNumber">页码（0开始）</param>
    /// <param name="itemsPerPage">每页数量</param>
    /// <param name="sortingProperty">排序字段</param>
    /// <param name="ascending">是否升序</param>
    /// <returns>实体集合</returns>
    IEnumerable<TEntity> GetAllPaged(Expression<Func<TEntity, bool>> predicate, int pageNumber, int itemsPerPage, string sortingProperty, bool ascending = true);

    /// <summary>
    /// 分页获取实体列表（异步）
    /// </summary>
    /// <param name="predicate">条件</param>
    /// <param name="pageNumber">页码（0开始）</param>
    /// <param name="itemsPerPage">每页数量</param>
    /// <param name="sortingProperty">排序字段</param>
    /// <param name="ascending">是否升序</param>
    /// <returns>实体集合</returns>
    Task<IEnumerable<TEntity>> GetAllPagedAsync(Expression<Func<TEntity, bool>> predicate, int pageNumber, int itemsPerPage, string sortingProperty, bool ascending = true);

    /// <summary>
    /// 获取指定范围的实体列表
    /// </summary>
    /// <param name="predicate">条件</param>
    /// <param name="firstResult">起始位置</param>
    /// <param name="maxResults">最大数量</param>
    /// <param name="sortingProperty">排序字段</param>
    /// <param name="ascending">是否升序</param>
    /// <returns>实体集合</returns>
    IEnumerable<TEntity> GetSet(Expression<Func<TEntity, bool>> predicate, int firstResult, int maxResults, string sortingProperty, bool ascending = true);

    /// <summary>
    /// 获取指定范围的实体列表（异步）
    /// </summary>
    /// <param name="predicate">条件</param>
    /// <param name="firstResult">起始位置</param>
    /// <param name="maxResults">最大数量</param>
    /// <param name="sortingProperty">排序字段</param>
    /// <param name="ascending">是否升序</param>
    /// <returns>实体集合</returns>
    Task<IEnumerable<TEntity>> GetSetAsync(Expression<Func<TEntity, bool>> predicate, int firstResult, int maxResults, string sortingProperty, bool ascending = true);

    // Batch Operations
    /// <summary>
    /// 批量插入
    /// </summary>
    /// <param name="entities">实体集合</param>
    void InsertRange(IEnumerable<TEntity> entities);

    /// <summary>
    /// 批量插入（异步）
    /// </summary>
    /// <param name="entities">实体集合</param>
    Task InsertRangeAsync(IEnumerable<TEntity> entities);

    /// <summary>
    /// 批量更新
    /// </summary>
    /// <param name="entities">实体集合</param>
    void UpdateRange(IEnumerable<TEntity> entities);

    /// <summary>
    /// 批量更新（异步）
    /// </summary>
    /// <param name="entities">实体集合</param>
    Task UpdateRangeAsync(IEnumerable<TEntity> entities);

    /// <summary>
    /// 批量删除
    /// </summary>
    /// <param name="entities">实体集合</param>
    void DeleteRange(IEnumerable<TEntity> entities);

    /// <summary>
    /// 批量删除（异步）
    /// </summary>
    /// <param name="entities">实体集合</param>
    Task DeleteRangeAsync(IEnumerable<TEntity> entities);

    /// <summary>
    /// 根据主键批量删除
    /// </summary>
    /// <param name="ids">主键集合</param>
    void DeleteRange(IEnumerable<TPrimaryKey> ids);

    /// <summary>
    /// 根据主键批量删除（异步）
    /// </summary>
    /// <param name="ids">主键集合</param>
    Task DeleteRangeAsync(IEnumerable<TPrimaryKey> ids);

    // High Performance Bulk Operations (Fastest)
    /// <summary>
    /// 高性能批量插入 (BulkCopy)
    /// </summary>
    /// <param name="entities">实体集合</param>
    void BulkInsert(IEnumerable<TEntity> entities);

    /// <summary>
    /// 高性能批量插入 (BulkCopy)（异步）
    /// </summary>
    /// <param name="entities">实体集合</param>
    Task BulkInsertAsync(IEnumerable<TEntity> entities);

    /// <summary>
    /// 高性能批量更新
    /// </summary>
    /// <param name="entities">实体集合</param>
    void BulkUpdate(IEnumerable<TEntity> entities);

    /// <summary>
    /// 高性能批量更新（异步）
    /// </summary>
    /// <param name="entities">实体集合</param>
    Task BulkUpdateAsync(IEnumerable<TEntity> entities);

    #region ADO 便捷方法

    /// <summary>
    /// 执行 SQL 查询，返回对象列表
    /// </summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="sql">SQL 语句</param>
    /// <param name="parameters">参数</param>
    /// <param name="commandTimeout">命令超时时间（秒），null 使用默认值</param>
    /// <returns>对象列表</returns>
    List<T> SqlQuery<T>(string sql, object? parameters = null, int? commandTimeout = null);

    /// <summary>
    /// 执行 SQL 查询，返回对象列表（异步）
    /// </summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="sql">SQL 语句</param>
    /// <param name="parameters">参数</param>
    /// <param name="commandTimeout">命令超时时间（秒），null 使用默认值</param>
    /// <returns>对象列表</returns>
    Task<List<T>> SqlQueryAsync<T>(string sql, object? parameters = null, int? commandTimeout = null);

    /// <summary>
    /// 执行 SQL 查询，返回单个对象
    /// </summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="sql">SQL 语句</param>
    /// <param name="parameters">参数</param>
    /// <param name="commandTimeout">命令超时时间（秒），null 使用默认值</param>
    /// <returns>单个对象或 null</returns>
    T? SqlQuerySingle<T>(string sql, object? parameters = null, int? commandTimeout = null);

    /// <summary>
    /// 执行 SQL 查询，返回单个对象（异步）
    /// </summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="sql">SQL 语句</param>
    /// <param name="parameters">参数</param>
    /// <param name="commandTimeout">命令超时时间（秒），null 使用默认值</param>
    /// <returns>单个对象或 null</returns>
    Task<T?> SqlQuerySingleAsync<T>(string sql, object? parameters = null, int? commandTimeout = null);

    /// <summary>
    /// 执行存储过程
    /// </summary>
    /// <param name="procedureName">存储过程名</param>
    /// <param name="parameters">参数</param>
    /// <param name="commandTimeout">命令超时时间（秒），null 使用默认值</param>
    /// <returns>受影响行数</returns>
    int ExecuteStoredProcedure(string procedureName, object? parameters = null, int? commandTimeout = null);

    /// <summary>
    /// 执行存储过程（异步）
    /// </summary>
    /// <param name="procedureName">存储过程名</param>
    /// <param name="parameters">参数</param>
    /// <param name="commandTimeout">命令超时时间（秒），null 使用默认值</param>
    /// <returns>受影响行数</returns>
    Task<int> ExecuteStoredProcedureAsync(string procedureName, object? parameters = null, int? commandTimeout = null);

    /// <summary>
    /// 执行 SQL 查询，返回 DataTable
    /// </summary>
    /// <param name="sql">SQL 语句</param>
    /// <param name="parameters">参数</param>
    /// <param name="commandTimeout">命令超时时间（秒），null 使用默认值</param>
    /// <returns>DataTable</returns>
    System.Data.DataTable GetDataTable(string sql, object? parameters = null, int? commandTimeout = null);

    /// <summary>
    /// 执行 SQL 查询，返回 DataTable（异步）
    /// </summary>
    /// <param name="sql">SQL 语句</param>
    /// <param name="parameters">参数</param>
    /// <param name="commandTimeout">命令超时时间（秒），null 使用默认值</param>
    /// <returns>DataTable</returns>
    Task<System.Data.DataTable> GetDataTableAsync(string sql, object? parameters = null, int? commandTimeout = null);

    #endregion

    #region 动态表名与元数据

    /// <summary>
    /// 创建指定表名的查询对象（用于动态表名/历史表场景）
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="tableName">表名</param>
    /// <returns>查询对象</returns>
    ISugarQueryable<T> QueryableAs<T>(string tableName) where T : class, new();

    /// <summary>
    /// 创建指定表名的查询对象（用于动态表名/历史表场景）- 异步
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <returns>查询对象</returns>
    ISugarQueryable<T> QueryableAs<T>() where T : class, new();

    /// <summary>
    /// 获取当前实体的表名
    /// </summary>
    /// <returns>表名</returns>
    string GetTableName();

    /// <summary>
    /// 获取指定实体类型的表名
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <returns>表名</returns>
    string GetTableName<T>() where T : class, new();

    /// <summary>
    /// 获取当前实体的元数据信息
    /// </summary>
    /// <returns>实体信息</returns>
    EntityInfo GetEntityInfo();

    /// <summary>
    /// 获取指定实体类型的元数据信息
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <returns>实体信息</returns>
    EntityInfo GetEntityInfo<T>();

    #endregion
}

/// <summary>
/// SqlSugar 仓储接口（默认主键为 int）
/// </summary>
/// <typeparam name="TEntity">实体类型</typeparam>
public interface ISqlSugarRepository<TEntity> : ISqlSugarRepository<TEntity, int>
    where TEntity : class, IEntity<int>, new()
{
}
