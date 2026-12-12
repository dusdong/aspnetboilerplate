using System.Linq.Expressions;
using Abp.Data.Pagination;
using Abp.Data.SelectList;
using Abp.Domain.Entities;
using Abp.SqlSugar.Repositories;
using SqlSugar;

namespace Abp.SqlSugar.Extensions;

/// <summary>
/// SqlSugar 查询扩展方法
/// </summary>
public static class SugarQueryableExtensions
{
    #region 条件查询扩展

    /// <summary>
    /// 条件 Where（当 condition 为 true 时应用 predicate）
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="condition">条件</param>
    /// <param name="predicate">过滤表达式</param>
    /// <returns>查询对象</returns>
    public static ISugarQueryable<T> WhereIf<T>(this ISugarQueryable<T> query, bool condition, Expression<Func<T, bool>> predicate)
    {
        return condition ? query.Where(predicate) : query;
    }

    /// <summary>
    /// 条件 Where（当 value 不为 null 或空时应用 predicate）
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="value">检查的值</param>
    /// <param name="predicate">过滤表达式</param>
    /// <returns>查询对象</returns>
    public static ISugarQueryable<T> WhereIfNotEmpty<T>(this ISugarQueryable<T> query, string value, Expression<Func<T, bool>> predicate)
    {
        return !string.IsNullOrWhiteSpace(value) ? query.Where(predicate) : query;
    }

    /// <summary>
    /// 条件 Where（当 value 不为 null 时应用 predicate）
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <typeparam name="TValue">值类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="value">检查的值</param>
    /// <param name="predicate">过滤表达式</param>
    /// <returns>查询对象</returns>
    public static ISugarQueryable<T> WhereIfNotNull<T, TValue>(this ISugarQueryable<T> query, TValue? value, Expression<Func<T, bool>> predicate)
        where TValue : struct
    {
        return value.HasValue ? query.Where(predicate) : query;
    }

    /// <summary>
    /// 条件 Where（当 value 不为 null 时应用 predicate）
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <typeparam name="TValue">引用类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="value">检查的值</param>
    /// <param name="predicate">过滤表达式</param>
    /// <returns>查询对象</returns>
    public static ISugarQueryable<T> WhereIfNotNull<T, TValue>(this ISugarQueryable<T> query, TValue? value, Expression<Func<T, bool>> predicate)
        where TValue : class
    {
        return value != null ? query.Where(predicate) : query;
    }

    /// <summary>
    /// 根据 int? 参数过滤布尔字段（1=true, 0=false）
    /// <para>用于解决在 Lambda 表达式中直接进行 (intValue.Value == 1) 计算导致的 SqlSugar 解析错误</para>
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="intValue">int? 参数值（1 表示 true，0 表示 false）</param>
    /// <param name="boolPropertySelector">布尔字段选择器（如：x => x.IsActive）</param>
    /// <returns>查询对象</returns>
    /// <example>
    /// <code>
    /// // 错误写法（会导致 SQL 语法错误）：
    /// query.WhereIfNotNull(isActive, x => x.IsActive == (isActive!.Value == 1))
    ///
    /// // 正确写法（使用本扩展方法）：
    /// query.WhereIfBool(isActive, x => x.IsActive)
    /// </code>
    /// </example>
    public static ISugarQueryable<T> WhereIfBool<T>(
        this ISugarQueryable<T> query,
        int? intValue,
        Expression<Func<T, bool>> boolPropertySelector)
    {
        if (!intValue.HasValue) return query;

        var isTrue = intValue.Value == 1;
        var parameter = boolPropertySelector.Parameters[0];
        var body = Expression.Equal(boolPropertySelector.Body, Expression.Constant(isTrue));
        var lambda = Expression.Lambda<Func<T, bool>>(body, parameter);

        return query.Where(lambda);
    }

    /// <summary>
    /// 条件 In 查询（当 values 不为 null 且非空时应用 In）
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <typeparam name="TValue">值类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="values">In 值集合</param>
    /// <param name="fieldExpression">字段表达式</param>
    /// <returns>查询对象</returns>
    public static ISugarQueryable<T> WhereIfIn<T, TValue>(this ISugarQueryable<T> query, IEnumerable<TValue>? values, Expression<Func<T, object>> fieldExpression)
    {
        if (values == null) return query;

        var list = values as IList<TValue> ?? values.ToList();
        if (list.Count == 0) return query;

        return query.In(fieldExpression, list.ToList());
    }

    /// <summary>
    /// 条件 Between 查询（当 min/max 任一有值时应用）
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <typeparam name="TValue">值类型（支持数值/日期等可比较类型）</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="min">最小值</param>
    /// <param name="max">最大值</param>
    /// <param name="selector">字段选择表达式</param>
    /// <returns>查询对象</returns>
    public static ISugarQueryable<T> WhereIfBetween<T, TValue>(this ISugarQueryable<T> query, TValue? min, TValue? max, Expression<Func<T, TValue>> selector)
        where TValue : struct
    {
        if (!min.HasValue && !max.HasValue) return query;

        var parameter = selector.Parameters[0];
        var member = selector.Body;

        Expression? condition = null;

        if (min.HasValue)
        {
            var minValue = Expression.Constant(min.Value, typeof(TValue));
            condition = Expression.GreaterThanOrEqual(member, minValue);
        }

        if (max.HasValue)
        {
            var maxValue = Expression.Constant(max.Value, typeof(TValue));
            var upper = Expression.LessThanOrEqual(member, maxValue);
            condition = condition == null ? upper : Expression.AndAlso(condition, upper);
        }

        var lambda = Expression.Lambda<Func<T, bool>>(condition!, parameter);
        return query.Where(lambda);
    }

    /// <summary>
    /// 条件 Like 查询（当 keyword 非空时，对指定字段做 Contains OR 拼接）
    /// 等价于 Dapper 的 AppendLike(columns, keyword)。
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="keyword">关键字</param>
    /// <param name="fields">参与 Like 的字段（string 属性表达式）</param>
    /// <returns>查询对象</returns>
    public static ISugarQueryable<T> WhereIfLike<T>(this ISugarQueryable<T> query, string? keyword, params Expression<Func<T, string?>>[] fields)
    {
        if (string.IsNullOrWhiteSpace(keyword) || fields == null || fields.Length == 0)
        {
            return query;
        }

        var trimmed = keyword.Trim();
        var parameter = fields[0].Parameters[0];
        Expression? body = null;
        var containsMethod = typeof(string).GetMethod(nameof(string.Contains), new[] { typeof(string) })!;

        foreach (var field in fields)
        {
            if (field == null) continue;

            var replacedBody = ReplaceParameter(field.Body, field.Parameters[0], parameter);
            var contains = Expression.Call(replacedBody, containsMethod, Expression.Constant(trimmed));
            body = body == null ? contains : Expression.OrElse(body, contains);
        }

        if (body == null) return query;

        var predicate = Expression.Lambda<Func<T, bool>>(body, parameter);
        return query.Where(predicate);
    }

    /// <summary>
    /// 条件 Any/In 查询（当 values 非空时应用 In）
    /// 便于从 Dapper 的 in/appendIn 迁移。
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <typeparam name="TValue">值类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="values">值集合</param>
    /// <param name="selector">字段表达式</param>
    /// <returns>查询对象</returns>
    public static ISugarQueryable<T> WhereIfAny<T, TValue>(this ISugarQueryable<T> query, IEnumerable<TValue>? values, Expression<Func<T, TValue>> selector)
    {
        if (values == null) return query;

        var list = values as IList<TValue> ?? values.ToList();
        if (list.Count == 0) return query;

        var parameter = selector.Parameters[0];
        var body = Expression.Convert(selector.Body, typeof(object));
        var objectSelector = Expression.Lambda<Func<T, object>>(body, parameter);

        return query.In(objectSelector, list.ToList());
    }

    /// <summary>
    /// 条件日期范围查询（当 begin/end 任一有值时应用）
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="beginTime">开始时间</param>
    /// <param name="endTime">结束时间</param>
    /// <param name="selector">日期字段</param>
    /// <returns>查询对象</returns>
    public static ISugarQueryable<T> WhereIfDateRange<T>(this ISugarQueryable<T> query, DateTime? beginTime, DateTime? endTime, Expression<Func<T, DateTime>> selector)
    {
        return query.WhereIfBetween(beginTime, endTime, selector);
    }

    #endregion

    #region 迁移辅助扩展

    /// <summary>
    /// 全表聚合（不分组）辅助方法：避免写 <c>GroupBy(x =&gt; 1)</c>（在某些版本/场景下 SQL 生成不稳定）。
    /// <para>示例：<c>query.SelectAggregateSingle(x =&gt; new { Sum = SqlFunc.AggregateSumNoNull(x.Amount) })</c></para>
    /// </summary>
    public static TResult? SelectAggregateSingle<T, TResult>(this ISugarQueryable<T> query, Expression<Func<T, TResult>> selector)
    {
        return query.Select(selector).ToList().FirstOrDefault();
    }

    #endregion

    #region 排序扩展

    /// <summary>
    /// 动态排序（对 orderBy 进行 NormalizeOrderBy，并提供默认排序）
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="orderBy">排序字符串（可能包含 Order by 前缀）</param>
    /// <param name="defaultOrderBy">默认排序</param>
    /// <returns>查询对象</returns>
    public static ISugarQueryable<T> OrderByNormalized<T>(this ISugarQueryable<T> query, string? orderBy, string defaultOrderBy)
    {
        return query.OrderBy(orderBy.NormalizeOrderBy(defaultOrderBy));
    }

    /// <summary>
    /// 安全动态排序：只允许 allowedFields 中的字段参与排序。
    /// 当传入的 orderBy 无有效字段时回退 defaultOrderBy。
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="orderBy">排序字符串（可能包含 Order by 前缀，逗号分隔）</param>
    /// <param name="defaultOrderBy">默认排序</param>
    /// <param name="allowedFields">允许排序的字段白名单（大小写不敏感）</param>
    /// <returns>查询对象</returns>
    public static ISugarQueryable<T> OrderBySafe<T>(this ISugarQueryable<T> query, string? orderBy, string defaultOrderBy, params string[] allowedFields)
    {
        if (allowedFields == null || allowedFields.Length == 0)
        {
            return query.OrderBy(defaultOrderBy.NormalizeOrderBy(defaultOrderBy));
        }

        var normalized = orderBy.NormalizeOrderBy(defaultOrderBy);
        var allowed = new HashSet<string>(allowedFields.Where(x => !string.IsNullOrWhiteSpace(x)), StringComparer.OrdinalIgnoreCase);
        var safeSegments = new List<string>();

        foreach (var segment in normalized.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var trimmed = segment.Trim();
            if (trimmed.Length == 0) continue;

            var parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) continue;

            var field = parts[0];
            if (!allowed.Contains(field)) continue;

            var direction = parts.Length > 1 && parts[1].Equals("DESC", StringComparison.OrdinalIgnoreCase)
                ? "DESC"
                : "ASC";

            safeSegments.Add($"{field} {direction}");
        }

        var orderToApply = safeSegments.Count > 0
            ? string.Join(", ", safeSegments)
            : defaultOrderBy.NormalizeOrderBy(defaultOrderBy);

        return query.OrderBy(orderToApply);
    }

    /// <summary>
    /// 条件排序（当 condition 为 true 时应用排序）
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="condition">条件</param>
    /// <param name="orderByExpression">排序表达式</param>
    /// <param name="orderByType">排序类型</param>
    /// <returns>查询对象</returns>
    public static ISugarQueryable<T> OrderByIf<T>(this ISugarQueryable<T> query, bool condition, Expression<Func<T, object>> orderByExpression, OrderByType orderByType = OrderByType.Asc)
    {
        return condition ? query.OrderBy(orderByExpression, orderByType) : query;
    }

    /// <summary>
    /// 条件排序（当 condition 为 true 时应用字符串排序）
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="condition">条件</param>
    /// <param name="orderBy">排序字符串（如 "Name ASC"）</param>
    /// <returns>查询对象</returns>
    public static ISugarQueryable<T> OrderByIf<T>(this ISugarQueryable<T> query, bool condition, string orderBy)
    {
        return condition && !string.IsNullOrWhiteSpace(orderBy) ? query.OrderBy(orderBy) : query;
    }

    /// <summary>
    /// 动态排序（根据排序字段和方向）
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="sortField">排序字段</param>
    /// <param name="ascending">是否升序</param>
    /// <returns>查询对象</returns>
    public static ISugarQueryable<T> OrderByDynamic<T>(this ISugarQueryable<T> query, string sortField, bool ascending = true)
    {
        if (string.IsNullOrWhiteSpace(sortField))
            return query;

        return query.OrderBy($"{sortField} {(ascending ? "ASC" : "DESC")}");
    }

    #endregion

    #region 分页扩展

    /// <summary>
    /// 分页（跳过指定数量后取指定数量）
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="skipCount">跳过数量</param>
    /// <param name="takeCount">获取数量</param>
    /// <returns>查询对象</returns>
    public static ISugarQueryable<T> PageBy<T>(this ISugarQueryable<T> query, int skipCount, int takeCount)
    {
        return query.Skip(skipCount).Take(takeCount);
    }

    /// <summary>
    /// 分页（根据页码和每页大小）
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="pageIndex">页码（从1开始）</param>
    /// <param name="pageSize">每页大小</param>
    /// <returns>查询对象</returns>
    public static ISugarQueryable<T> PageByIndex<T>(this ISugarQueryable<T> query, int pageIndex, int pageSize)
    {
        return query.Skip((pageIndex - 1) * pageSize).Take(pageSize);
    }

    /// <summary>
    /// 分页查询并返回 <see cref="Page{T}"/>
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="pageIndex">页码（从1开始）</param>
    /// <param name="pageSize">每页大小</param>
    /// <returns>分页结果</returns>
    public static async Task<Page<T>> ToPageAsync<T>(this ISugarQueryable<T> query, int pageIndex, int pageSize)
    {
        // 当 pageSize <= 0 时，返回所有数据（兼容旧 Dapper 行为）
        if (pageSize <= 0)
        {
            var all = await query.ToListAsync();
            return new Page<T>(all, 1, all.Count, all.Count);
        }

        // 参数校验：确保页码有效
        if (pageIndex < 1) pageIndex = 1;

        RefAsync<int> total = 0;
        var list = await query.ToPageListAsync(pageIndex, pageSize, total);
        return new Page<T>(list, pageIndex, pageSize, total.Value);
    }

    /// <summary>
    /// 分页查询并返回 <see cref="Page{T}"/>（直接使用 GridParam）
    /// </summary>
    public static Task<Page<T>> ToPageAsync<T>(this ISugarQueryable<T> query, GridParam param)
    {
        if (param == null) throw new ArgumentNullException(nameof(param));
        return query.ToPageAsync(param.CurrentPage, param.PageSize);
    }

    /// <summary>
    /// 分页查询并返回 <see cref="Page{T}"/> (同步)
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="pageIndex">页码（从1开始）</param>
    /// <param name="pageSize">每页大小</param>
    /// <returns>分页结果</returns>
    public static Page<T> ToPage<T>(this ISugarQueryable<T> query, int pageIndex, int pageSize)
    {
        // 当 pageSize <= 0 时，返回所有数据（兼容旧 Dapper 行为）
        if (pageSize <= 0)
        {
            var all = query.ToList();
            return new Page<T>(all, 1, all.Count, all.Count);
        }

        // 参数校验：确保页码有效
        if (pageIndex < 1) pageIndex = 1;

        int total = 0;
        var list = query.ToPageList(pageIndex, pageSize, ref total);
        return new Page<T>(list, pageIndex, pageSize, total);
    }

    /// <summary>
    /// 分页查询并返回 <see cref="Page{T}"/>（直接使用 GridParam，同步）
    /// </summary>
    public static Page<T> ToPage<T>(this ISugarQueryable<T> query, GridParam param)
    {
        if (param == null) throw new ArgumentNullException(nameof(param));
        return query.ToPage(param.CurrentPage, param.PageSize);
    }

    #endregion

    #region 仓储扩展

    /// <summary>
    /// 获取 SqlSugar 更新对象 (简化写法)
    /// </summary>
    /// <typeparam name="TEntity">实体类型</typeparam>
    /// <typeparam name="TPrimaryKey">主键类型</typeparam>
    /// <param name="repository">仓储</param>
    /// <returns>更新对象</returns>
    public static IUpdateable<TEntity> Updateable<TEntity, TPrimaryKey>(this ISqlSugarRepository<TEntity, TPrimaryKey> repository)
        where TEntity : class, IEntity<TPrimaryKey>, new()
    {
        return repository.SqlSugarClient.Updateable<TEntity>();
    }

    /// <summary>
    /// 获取 SqlSugar 删除对象 (简化写法)
    /// </summary>
    /// <typeparam name="TEntity">实体类型</typeparam>
    /// <typeparam name="TPrimaryKey">主键类型</typeparam>
    /// <param name="repository">仓储</param>
    /// <returns>删除对象</returns>
    public static IDeleteable<TEntity> Deleteable<TEntity, TPrimaryKey>(this ISqlSugarRepository<TEntity, TPrimaryKey> repository)
        where TEntity : class, IEntity<TPrimaryKey>, new()
    {
        return repository.SqlSugarClient.Deleteable<TEntity>();
    }

    /// <summary>
    /// 获取 SqlSugar 插入对象 (简化写法)
    /// </summary>
    /// <typeparam name="TEntity">实体类型</typeparam>
    /// <typeparam name="TPrimaryKey">主键类型</typeparam>
    /// <param name="repository">仓储</param>
    /// <param name="entity">要插入的实体</param>
    /// <returns>插入对象</returns>
    public static IInsertable<TEntity> Insertable<TEntity, TPrimaryKey>(this ISqlSugarRepository<TEntity, TPrimaryKey> repository, TEntity entity)
        where TEntity : class, IEntity<TPrimaryKey>, new()
    {
        return repository.SqlSugarClient.Insertable(entity);
    }

    /// <summary>
    /// 获取 SqlSugar 批量插入对象 (简化写法)
    /// </summary>
    /// <typeparam name="TEntity">实体类型</typeparam>
    /// <typeparam name="TPrimaryKey">主键类型</typeparam>
    /// <param name="repository">仓储</param>
    /// <param name="entities">实体列表</param>
    /// <returns>插入对象</returns>
    public static IInsertable<TEntity> Insertable<TEntity, TPrimaryKey>(this ISqlSugarRepository<TEntity, TPrimaryKey> repository, List<TEntity> entities)
        where TEntity : class, IEntity<TPrimaryKey>, new()
    {
        return repository.SqlSugarClient.Insertable(entities);
    }

    #endregion

    #region 其他扩展

    /// <summary>
    /// 获取第一条或默认值（带条件）
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="predicate">过滤表达式</param>
    /// <returns>实体或默认值</returns>
    public static T FirstOrDefault<T>(this ISugarQueryable<T> query, Expression<Func<T, bool>> predicate)
    {
        return query.Where(predicate).First();
    }

    /// <summary>
    /// 异步获取第一条或默认值（带条件）
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="predicate">过滤表达式</param>
    /// <returns>实体或默认值</returns>
    public static Task<T> FirstOrDefaultAsync<T>(this ISugarQueryable<T> query, Expression<Func<T, bool>> predicate)
    {
        return query.Where(predicate).FirstAsync();
    }

    /// <summary>
    /// 检查是否存在满足条件的记录
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="predicate">过滤表达式</param>
    /// <returns>是否存在</returns>
    public static bool Exists<T>(this ISugarQueryable<T> query, Expression<Func<T, bool>> predicate)
    {
        return query.Where(predicate).Any();
    }

    /// <summary>
    /// 异步检查是否存在满足条件的记录
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="query">查询对象</param>
    /// <param name="predicate">过滤表达式</param>
    /// <returns>是否存在</returns>
    public static Task<bool> ExistsAsync<T>(this ISugarQueryable<T> query, Expression<Func<T, bool>> predicate)
    {
        return query.Where(predicate).AnyAsync();
    }

    #endregion

    #region SelectList 扩展

    /// <summary>
    /// 将查询结果转换为 SelectListItem 列表（适用于下拉选项）
    /// </summary>
    public static List<SelectListItem<TKey>> ToSelectListItems<T, TKey>(this ISugarQueryable<T> query, Expression<Func<T, TKey>> idSelector, Expression<Func<T, string>> nameSelector)
    {
        if (query == null) throw new ArgumentNullException(nameof(query));
        if (idSelector == null) throw new ArgumentNullException(nameof(idSelector));
        if (nameSelector == null) throw new ArgumentNullException(nameof(nameSelector));

        var list = query.ToList();
        var getId = idSelector.Compile();
        var getName = nameSelector.Compile();

        return list.Select(x => new SelectListItem<TKey>(getId(x), getName(x))).ToList();
    }

    /// <summary>
    /// 将查询结果转换为 SelectListItem 列表（包含 Description）
    /// </summary>
    public static List<SelectListItem<TKey>> ToSelectListItems<T, TKey>(this ISugarQueryable<T> query, Expression<Func<T, TKey>> idSelector, Expression<Func<T, string>> nameSelector, Expression<Func<T, string>> descriptionSelector)
    {
        if (query == null) throw new ArgumentNullException(nameof(query));
        if (idSelector == null) throw new ArgumentNullException(nameof(idSelector));
        if (nameSelector == null) throw new ArgumentNullException(nameof(nameSelector));
        if (descriptionSelector == null) throw new ArgumentNullException(nameof(descriptionSelector));

        var list = query.ToList();
        var getId = idSelector.Compile();
        var getName = nameSelector.Compile();
        var getDescription = descriptionSelector.Compile();

        return list.Select(x => new SelectListItem<TKey>(getId(x), getName(x), getDescription(x))).ToList();
    }

    #endregion

    private static Expression ReplaceParameter(Expression body, ParameterExpression source, ParameterExpression target)
    {
        return new ParameterReplacer(source, target).Visit(body)!;
    }

    private sealed class ParameterReplacer : ExpressionVisitor
    {
        private readonly ParameterExpression _source;
        private readonly ParameterExpression _target;

        public ParameterReplacer(ParameterExpression source, ParameterExpression target)
        {
            _source = source;
            _target = target;
        }

        protected override Expression VisitParameter(ParameterExpression node)
        {
            return node == _source ? _target : base.VisitParameter(node);
        }
    }
}
