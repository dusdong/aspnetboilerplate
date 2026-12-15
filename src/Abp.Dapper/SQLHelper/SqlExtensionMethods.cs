using System;
using System.Collections.Generic;
using System.Linq;
using Abp.Extensions;

namespace Abp.SQLHelper
{
    /// <summary>
    /// SQL扩展方法类，允许从现有Sql对象平滑过渡到SqlExtended
    /// </summary>
    public static class SqlExtensionMethods
    {
        /// <summary>
        /// 将Sql对象转换为SqlExtended对象
        /// </summary>
        /// <param name="sql">原始Sql对象</param>
        /// <returns>SqlExtended对象</returns>
        public static SqlExtended AsExtended(this Sql sql)
        {
            var extended = new SqlExtended();
            extended.Append(sql);
            return extended;
        }

        /// <summary>
        /// 添加DISTINCT关键字到SELECT语句
        /// </summary>
        /// <param name="sql">原始Sql对象</param>
        /// <param name="columns">列名</param>
        /// <returns>SqlExtended对象</returns>
        public static SqlExtended SelectDistinct(this Sql sql, params object[] columns)
        {
            return sql.AsExtended().SelectDistinct(columns);
        }

        /// <summary>
        /// 添加HAVING子句
        /// </summary>
        /// <param name="sql">原始Sql对象</param>
        /// <param name="sqlClause">HAVING条件</param>
        /// <param name="args">参数</param>
        /// <returns>SqlExtended对象</returns>
        public static SqlExtended Having(this Sql sql, string sqlClause, params object[] args)
        {
            return sql.AsExtended().Having(sqlClause, args);
        }

        /// <summary>
        /// 添加LIMIT子句（适用于MySQL、PostgreSQL等）
        /// </summary>
        /// <param name="sql">原始Sql对象</param>
        /// <param name="limit">限制数量</param>
        /// <returns>SqlExtended对象</returns>
        public static SqlExtended Limit(this Sql sql, int limit)
        {
            return sql.AsExtended().Limit(limit);
        }

        /// <summary>
        /// 添加OFFSET子句（适用于MySQL、PostgreSQL等）
        /// </summary>
        /// <param name="sql">原始Sql对象</param>
        /// <param name="offset">偏移量</param>
        /// <returns>SqlExtended对象</returns>
        public static SqlExtended Offset(this Sql sql, int offset)
        {
            return sql.AsExtended().Offset(offset);
        }

        /// <summary>
        /// 添加分页支持
        /// </summary>
        /// <param name="sql">原始Sql对象</param>
        /// <param name="pageNumber">页码（从1开始）</param>
        /// <param name="pageSize">每页记录数</param>
        /// <returns>SqlExtended对象</returns>
        public static SqlExtended Page(this Sql sql, int pageNumber, int pageSize)
        {
            return sql.AsExtended().Page(pageNumber, pageSize);
        }

        /// <summary>
        /// 添加UNION子句
        /// </summary>
        /// <param name="sql">原始Sql对象</param>
        /// <param name="unionSql">要联合的SQL</param>
        /// <returns>SqlExtended对象</returns>
        public static SqlExtended Union(this Sql sql, Sql unionSql)
        {
            return sql.AsExtended().Union(unionSql);
        }

        /// <summary>
        /// 添加UNION ALL子句
        /// </summary>
        /// <param name="sql">原始Sql对象</param>
        /// <param name="unionSql">要联合的SQL</param>
        /// <returns>SqlExtended对象</returns>
        public static SqlExtended UnionAll(this Sql sql, Sql unionSql)
        {
            return sql.AsExtended().UnionAll(unionSql);
        }

        /// <summary>
        /// 添加LIKE条件
        /// </summary>
        /// <param name="sql">原始Sql对象</param>
        /// <param name="column">列名</param>
        /// <param name="value">值</param>
        /// <param name="likeType">LIKE类型（前缀、后缀、包含）</param>
        /// <returns>SqlExtended对象</returns>
        public static SqlExtended WhereLike(this Sql sql, string column, string value, SqlExtended.LikeType likeType = SqlExtended.LikeType.Contains)
        {
            return sql.AsExtended().WhereLike(column, value, likeType);
        }

        /// <summary>
        /// 添加AND LIKE条件
        /// </summary>
        /// <param name="sql">原始Sql对象</param>
        /// <param name="column">列名</param>
        /// <param name="value">值</param>
        /// <param name="likeType">LIKE类型（前缀、后缀、包含）</param>
        /// <returns>SqlExtended对象</returns>
        public static SqlExtended AndLike(this Sql sql, string column, string value, SqlExtended.LikeType likeType = SqlExtended.LikeType.Contains)
        {
            return sql.AsExtended().AndLike(column, value, likeType);
        }

        /// <summary>
        /// 添加OR LIKE条件
        /// </summary>
        /// <param name="sql">原始Sql对象</param>
        /// <param name="column">列名</param>
        /// <param name="value">值</param>
        /// <param name="likeType">LIKE类型（前缀、后缀、包含）</param>
        /// <returns>SqlExtended对象</returns>
        public static SqlExtended OrLike(this Sql sql, string column, string value, SqlExtended.LikeType likeType = SqlExtended.LikeType.Contains)
        {
            return sql.AsExtended().OrLike(column, value, likeType);
        }

        /// <summary>
        /// 创建批量插入SQL
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="sql">原始Sql对象</param>
        /// <param name="tableName">表名</param>
        /// <param name="columns">列名数组</param>
        /// <returns>SqlExtended对象</returns>
        public static SqlExtended BatchInsert<T>(this Sql sql, string tableName, string[] columns) where T : class
        {
            return sql.AsExtended().BatchInsert<T>(tableName, columns);
        }

        /// <summary>
        /// 创建批量更新SQL
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="sql">原始Sql对象</param>
        /// <param name="tableName">表名</param>
        /// <param name="columns">要更新的列名数组</param>
        /// <param name="keyColumn">主键列名</param>
        /// <returns>SqlExtended对象</returns>
        public static SqlExtended BatchUpdate<T>(this Sql sql, string tableName, string[] columns, string keyColumn) where T : class
        {
            return sql.AsExtended().BatchUpdate<T>(tableName, columns, keyColumn);
        }

        /// <summary>
        /// 创建批量删除SQL
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="sql">原始Sql对象</param>
        /// <param name="tableName">表名</param>
        /// <param name="keyColumn">主键列名</param>
        /// <returns>SqlExtended对象</returns>
        public static SqlExtended BatchDelete<T>(this Sql sql, string tableName, string keyColumn) where T : class
        {
            return sql.AsExtended().BatchDelete<T>(tableName, keyColumn);
        }

        #region 条件性SQL追加扩展方法

        /// <summary>
        /// 条件性追加 SQL
        /// </summary>
        /// <param name="sql">Sql 对象</param>
        /// <param name="condition">条件</param>
        /// <param name="sqlText">SQL 文本</param>
        /// <param name="args">参数</param>
        /// <returns>Sql 对象</returns>
        public static Sql AppendIf(this Sql sql, bool condition, string sqlText, params object[] args)
        {
            return condition ? sql.Append(sqlText, args) : sql;
        }

        /// <summary>
        /// 当字符串不为空时追加 SQL
        /// </summary>
        /// <param name="sql">Sql 对象</param>
        /// <param name="value">字符串值</param>
        /// <param name="sqlText">SQL 文本</param>
        /// <param name="args">参数</param>
        /// <returns>Sql 对象</returns>
        public static Sql AppendIfNotEmpty(this Sql sql, string value, string sqlText, params object[] args)
        {
            return !value.IsNullOrEmpty() ? sql.Append(sqlText, args) : sql;
        }

        /// <summary>
        /// 当值不为 null 时追加 SQL
        /// </summary>
        /// <param name="sql">Sql 对象</param>
        /// <param name="value">值</param>
        /// <param name="sqlText">SQL 文本</param>
        /// <param name="args">参数</param>
        /// <returns>Sql 对象</returns>
        public static Sql AppendIfNotNull<T>(this Sql sql, T? value, string sqlText, params object[] args) where T : struct
        {
            return value.HasValue ? sql.Append(sqlText, args) : sql;
        }

        #endregion

        #region AppendLike, AppendIn 和 AppendNotIn 条件性扩展方法

        /// <summary>
        /// 当字符串不为空时执行 AppendLike 操作
        /// </summary>
        /// <param name="sql">Sql 对象</param>
        /// <param name="colNames">列名数组</param>
        /// <param name="keywords">关键词</param>
        /// <returns>Sql 对象</returns>
        public static Sql AppendLikeIfNotEmpty(this Sql sql, string[] colNames, string keywords)
        {
            return !keywords.IsNullOrEmpty() ? sql.AppendLike(colNames, keywords) : sql;
        }

        /// <summary>
        /// 当字符串不为空时执行 AppendLike 操作（与 AppendLikeIfNotEmpty 相同，保持命名一致性）
        /// </summary>
        /// <param name="sql">Sql 对象</param>
        /// <param name="colNames">列名数组</param>
        /// <param name="keywords">关键词</param>
        /// <returns>Sql 对象</returns>
        public static Sql AppendLikeIfNotNull(this Sql sql, string[] colNames, string keywords)
        {
            return !keywords.IsNullOrEmpty() ? sql.AppendLike(colNames, keywords) : sql;
        }

        /// <summary>
        /// 根据条件执行 AppendLike 操作
        /// </summary>
        /// <param name="sql">Sql 对象</param>
        /// <param name="condition">条件</param>
        /// <param name="colNames">列名数组</param>
        /// <param name="keywords">关键词</param>
        /// <returns>Sql 对象</returns>
        public static Sql AppendLikeIf(this Sql sql, bool condition, string[] colNames, string keywords)
        {
            return condition ? sql.AppendLike(colNames, keywords) : sql;
        }

        /// <summary>
        /// 当集合不为空时执行 AppendIn 操作
        /// </summary>
        /// <param name="sql">Sql 对象</param>
        /// <param name="colName">列名</param>
        /// <param name="values">值集合</param>
        /// <returns>Sql 对象</returns>
        public static Sql AppendInIfNotEmpty(this Sql sql, string colName, IEnumerable<int> values)
        {
            return values != null && values.Any() ? sql.AppendIn(colName, values) : sql;
        }

        /// <summary>
        /// 当集合不为空时执行 AppendIn 操作
        /// </summary>
        /// <param name="sql">Sql 对象</param>
        /// <param name="colName">列名</param>
        /// <param name="values">值集合</param>
        /// <returns>Sql 对象</returns>
        public static Sql AppendInIfNotEmpty(this Sql sql, string colName, IEnumerable<long> values)
        {
            return values != null && values.Any() ? sql.AppendIn(colName, values) : sql;
        }

        /// <summary>
        /// 当集合不为空时执行 AppendIn 操作
        /// </summary>
        /// <param name="sql">Sql 对象</param>
        /// <param name="and">AND 或 WHERE 关键字</param>
        /// <param name="colName">列名</param>
        /// <param name="values">值集合</param>
        /// <returns>Sql 对象</returns>
        public static Sql AppendInIfNotEmpty(this Sql sql, string and, string colName, IEnumerable<string> values)
        {
            return values != null && values.Any() ? sql.AppendIn(and, colName, values) : sql;
        }

        /// <summary>
        /// 根据条件执行 AppendIn 操作
        /// </summary>
        /// <param name="sql">Sql 对象</param>
        /// <param name="condition">条件</param>
        /// <param name="colName">列名</param>
        /// <param name="values">值集合</param>
        /// <returns>Sql 对象</returns>
        public static Sql AppendInIf(this Sql sql, bool condition, string colName, IEnumerable<int> values)
        {
            return condition ? sql.AppendIn(colName, values) : sql;
        }

        /// <summary>
        /// 根据条件执行 AppendIn 操作
        /// </summary>
        /// <param name="sql">Sql 对象</param>
        /// <param name="condition">条件</param>
        /// <param name="colName">列名</param>
        /// <param name="values">值集合</param>
        /// <returns>Sql 对象</returns>
        public static Sql AppendInIf(this Sql sql, bool condition, string colName, IEnumerable<long> values)
        {
            return condition ? sql.AppendIn(colName, values) : sql;
        }

        /// <summary>
        /// 根据条件执行 AppendIn 操作
        /// </summary>
        /// <param name="sql">Sql 对象</param>
        /// <param name="condition">条件</param>
        /// <param name="and">AND 或 WHERE 关键字</param>
        /// <param name="colName">列名</param>
        /// <param name="values">值集合</param>
        /// <returns>Sql 对象</returns>
        public static Sql AppendInIf(this Sql sql, bool condition, string and, string colName, IEnumerable<string> values)
        {
            return condition ? sql.AppendIn(and, colName, values) : sql;
        }

        /// <summary>
        /// 当集合不为空时执行 AppendNotIn 操作
        /// </summary>
        /// <param name="sql">Sql 对象</param>
        /// <param name="colName">列名</param>
        /// <param name="values">值集合</param>
        /// <returns>Sql 对象</returns>
        public static Sql AppendNotInIfNotEmpty(this Sql sql, string colName, IEnumerable<long> values)
        {
            return values != null && values.Any() ? sql.AppendNotIn(colName, values) : sql;
        }

        /// <summary>
        /// 当集合不为空时执行 AppendNotIn 操作
        /// </summary>
        /// <param name="sql">Sql 对象</param>
        /// <param name="and">AND 或 WHERE 关键字</param>
        /// <param name="colName">列名</param>
        /// <param name="values">值集合</param>
        /// <returns>Sql 对象</returns>
        public static Sql AppendNotInIfNotEmpty(this Sql sql, string and, string colName, IEnumerable<string> values)
        {
            return values != null && values.Any() ? sql.AppendNotIn(and, colName, values) : sql;
        }

        /// <summary>
        /// 根据条件执行 AppendNotIn 操作
        /// </summary>
        /// <param name="sql">Sql 对象</param>
        /// <param name="condition">条件</param>
        /// <param name="colName">列名</param>
        /// <param name="values">值集合</param>
        /// <returns>Sql 对象</returns>
        public static Sql AppendNotInIf(this Sql sql, bool condition, string colName, IEnumerable<long> values)
        {
            return condition ? sql.AppendNotIn(colName, values) : sql;
        }

        /// <summary>
        /// 根据条件执行 AppendNotIn 操作
        /// </summary>
        /// <param name="sql">Sql 对象</param>
        /// <param name="condition">条件</param>
        /// <param name="and">AND 或 WHERE 关键字</param>
        /// <param name="colName">列名</param>
        /// <param name="values">值集合</param>
        /// <returns>Sql 对象</returns>
        public static Sql AppendNotInIf(this Sql sql, bool condition, string and, string colName, IEnumerable<string> values)
        {
            return condition ? sql.AppendNotIn(and, colName, values) : sql;
        }

        #endregion
    }
}
