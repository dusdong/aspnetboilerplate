using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Dapper;
using Abp.Extensions;
using Abp.SQLHelper.Dialects;
using System.Linq.Expressions;

namespace Abp.SQLHelper
{
    /// <summary>
    /// 扩展的SQL构建类，继承自Sql，提供更流畅的API和高级功能
    /// </summary>
    public class SqlExtended : Sql
    {
        private readonly SqlStringBuilder _sqlBuilder;
        private readonly SqlParameterManager _parameterManager;
        private ISqlDialect _dialect = SqlDialectFactory.GetDialect("SqlServer"); // 默认方言

        /// <summary>
        /// 获取或设置SQL方言
        /// </summary>
        public ISqlDialect Dialect
        {
            get => _dialect;
            set => _dialect = value ?? SqlDialectFactory.GetDialect("SqlServer");
        }

        /// <summary>
        /// 设置SQL方言
        /// </summary>
        /// <param name="dialectName">方言名称</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended SetDialect(string dialectName)
        {
            _dialect = SqlDialectFactory.GetDialect(dialectName);
            return this;
        }

        /// <summary>
        /// 初始化SqlExtended实例
        /// </summary>
        public SqlExtended() : base()
        {
            _sqlBuilder = new SqlStringBuilder();
            _parameterManager = new SqlParameterManager(new DefaultParameterProcessor());
        }

        /// <summary>
        /// 初始化SqlExtended实例
        /// </summary>
        /// <param name="dialectName">SQL方言名称</param>
        public SqlExtended(string dialectName) : base()
        {
            _sqlBuilder = new SqlStringBuilder();
            _parameterManager = new SqlParameterManager(new DefaultParameterProcessor());
            SetDialect(dialectName);
        }

        /// <summary>
        /// 初始化SqlExtended实例
        /// </summary>
        /// <param name="sql">SQL语句</param>
        /// <param name="args">参数</param>
        public SqlExtended(string sql, params object[] args) : base(sql, args)
        {
            _sqlBuilder = new SqlStringBuilder();
            _parameterManager = new SqlParameterManager(new DefaultParameterProcessor());
        }

        #region Method Hiding for Fluent API

        /// <summary>
        /// Hides the base Select method to return SqlExtended.
        /// </summary>
        public new SqlExtended Select(params object[] columns)
        {
            return (SqlExtended)base.Select(columns);
        }

        /// <summary>
        /// Hides the base From method to return SqlExtended.
        /// </summary>
        public new SqlExtended From(params object[] tables)
        {
            return (SqlExtended)base.From(tables);
        }

        /// <summary>
        /// Hides the base Where method to return SqlExtended.
        /// </summary>
        public new SqlExtended Where(string sql, params object[] args)
        {
            return (SqlExtended)base.Where(sql, args);
        }

        /// <summary>
        /// Hides the base OrderBy method to return SqlExtended.
        /// </summary>
        public new SqlExtended OrderBy(params object[] columns)
        {
            return (SqlExtended)base.OrderBy(columns);
        }

        /// <summary>
        /// Hides the base GroupBy method to return SqlExtended.
        /// </summary>
        public new SqlExtended GroupBy(params object[] columns)
        {
            return (SqlExtended)base.GroupBy(columns);
        }

        /// <summary>
        /// Hides the base Append method to return SqlExtended.
        /// </summary>
        public new SqlExtended Append(Sql sql)
        {
            return (SqlExtended)base.Append(sql);
        }

        /// <summary>
        /// Hides the base Append method to return SqlExtended.
        /// </summary>
        public new SqlExtended Append(string sql, params object[] args)
        {
            return (SqlExtended)base.Append(sql, args);
        }

        #endregion

        #region 增强的链式API

        /// <summary>
        /// 添加DISTINCT关键字到SELECT语句
        /// </summary>
        /// <param name="columns">列名</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended SelectDistinct(params object[] columns)
        {
            return (SqlExtended)Append(new Sql("SELECT DISTINCT " + String.Join(", ", (from x in columns select x.ToString()).ToArray())));
        }

        /// <summary>
        /// 添加HAVING子句
        /// </summary>
        /// <param name="sql">HAVING条件</param>
        /// <param name="args">参数</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended Having(string sql, params object[] args)
        {
            return (SqlExtended)Append(new Sql("HAVING " + sql, args));
        }

        /// <summary>
        /// 添加LIMIT子句（适用于MySQL、PostgreSQL等）
        /// </summary>
        /// <param name="limit">限制数量</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended Limit(int limit)
        {
            string dialectName = _dialect.Name.ToLower();
            switch (dialectName)
            {
                case "mysql":
                case "postgresql":
                case "sqlite":
                    return (SqlExtended)Append(new Sql("LIMIT " + limit));
                case "sqlserver":
                    // SQL Server使用TOP，但这应该在SELECT中处理
                    this.Top = limit;
                    return this;
                case "oracle":
                    // Oracle使用ROWNUM
                    return (SqlExtended)Append(new Sql("AND ROWNUM <= " + limit));
                default:
                    return (SqlExtended)Append(new Sql("LIMIT " + limit));
            }
        }

        /// <summary>
        /// 添加OFFSET子句（适用于MySQL、PostgreSQL等）
        /// </summary>
        /// <param name="offset">偏移量</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended Offset(int offset)
        {
            string dialectName = _dialect.Name.ToLower();
            switch (dialectName)
            {
                case "mysql":
                case "postgresql":
                case "sqlite":
                    return (SqlExtended)Append(new Sql("OFFSET " + offset));
                case "sqlserver":
                    // SQL Server 2012+使用OFFSET FETCH
                    return (SqlExtended)Append(new Sql("OFFSET " + offset + " ROWS"));
                default:
                    return (SqlExtended)Append(new Sql("OFFSET " + offset));
            }
        }

        /// <summary>
        /// 添加分页支持
        /// </summary>
        /// <param name="pageNumber">页码（从1开始）</param>
        /// <param name="pageSize">每页记录数</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended Page(int pageNumber, int pageSize)
        {
            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1) pageSize = 10;

            int offset = (pageNumber - 1) * pageSize;

            string dialectName = _dialect.Name.ToLower();
            switch (dialectName)
            {
                case "mysql":
                case "postgresql":
                case "sqlite":
                    return (SqlExtended)Append(new Sql("LIMIT " + pageSize + " OFFSET " + offset));
                case "sqlserver":
                    // SQL Server 2012+
                    if (!SQL.Contains("ORDER BY"))
                    {
                        // SQL Server需要ORDER BY子句才能使用OFFSET
                        Append("ORDER BY (SELECT NULL)");
                    }
                    // 使用 Append 方法的字符串参数版本，而不是 Sql 对象版本
                    return (SqlExtended)Append("OFFSET " + offset + " ROWS FETCH NEXT " + pageSize + " ROWS ONLY", new object[0]);
                case "oracle":
                    // Oracle使用ROW_NUMBER()
                    // 这需要更复杂的处理，这里简化处理
                    return (SqlExtended)Append(new Sql("AND ROWNUM BETWEEN " + (offset + 1) + " AND " + (offset + pageSize)));
                default:
                    return (SqlExtended)Append(new Sql("LIMIT " + pageSize + " OFFSET " + offset));
            }
        }

        /// <summary>
        /// 添加UNION子句
        /// </summary>
        /// <param name="sql">要联合的SQL</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended Union(Sql sql)
        {
            return (SqlExtended)Append(new Sql("UNION") + sql);
        }

        /// <summary>
        /// 添加UNION ALL子句
        /// </summary>
        /// <param name="sql">要联合的SQL</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended UnionAll(Sql sql)
        {
            return (SqlExtended)Append(new Sql("UNION ALL") + sql);
        }

        /// <summary>
        /// 添加JOIN子句
        /// </summary>
        /// <param name="joinClause">JOIN子句</param>
        /// <param name="parameters">参数</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended Join(string joinClause, params object[] parameters)
        {
            // Use Append which now returns SqlExtended and handles parameters
            return Append(new Sql("JOIN " + joinClause, parameters));
        }

        /// <summary>
        /// 添加JOIN子句（无参数版本）
        /// </summary>
        /// <param name="joinClause">JOIN子句</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended Join(string joinClause)
        {
            // Use Append which now returns SqlExtended
            return Append(new Sql("JOIN " + joinClause));
        }

        /// <summary>
        /// 添加LIKE条件
        /// </summary>
        /// <param name="column">列名</param>
        /// <param name="value">值</param>
        /// <param name="likeType">LIKE类型（前缀、后缀、包含）</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended WhereLike(string column, string value, LikeType likeType = LikeType.Contains)
        {
            string likePattern = GetLikePattern(value, likeType);
            // Use the new Where method
            return Where(column + " LIKE @0", likePattern);
        }

        /// <summary>
        /// 添加AND LIKE条件
        /// </summary>
        /// <param name="column">列名</param>
        /// <param name="value">值</param>
        /// <param name="likeType">LIKE类型（前缀、后缀、包含）</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended AndLike(string column, string value, LikeType likeType = LikeType.Contains)
        {
            string likePattern = GetLikePattern(value, likeType);
            // Use the new Append method
            return Append("AND " + column + " LIKE @0", likePattern);
        }

        /// <summary>
        /// 添加OR LIKE条件
        /// </summary>
        /// <param name="column">列名</param>
        /// <param name="value">值</param>
        /// <param name="likeType">LIKE类型（前缀、后缀、包含）</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended OrLike(string column, string value, LikeType likeType = LikeType.Contains)
        {
            string likePattern = GetLikePattern(value, likeType);
            // Use the new Append method
            return Append("OR " + column + " LIKE @0", likePattern);
        }

        private string GetLikePattern(string value, LikeType likeType)
        {
            switch (likeType)
            {
                case LikeType.StartsWith:
                    return value + "%";
                case LikeType.EndsWith:
                    return "%" + value;
                case LikeType.Contains:
                default:
                    return "%" + value + "%";
            }
        }

        /// <summary>
        /// LIKE类型枚举
        /// </summary>
        public enum LikeType
        {
            /// <summary>
            /// 包含（%value%）
            /// </summary>
            Contains,
            /// <summary>
            /// 前缀匹配（value%）
            /// </summary>
            StartsWith,
            /// <summary>
            /// 后缀匹配（%value）
            /// </summary>
            EndsWith
        }

        #endregion

        #region 批量操作支持

        /// <summary>
        /// 创建批量插入SQL
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="tableName">表名</param>
        /// <param name="columns">列名数组</param>
        /// <param name="count">记录数量</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended BatchInsert<T>(string tableName, string[] columns, int count) where T : class
        {
            if (string.IsNullOrEmpty(tableName))
                tableName = DapperExtensions.DapperExtensions.GetTableName<T>();

            string columnList = string.Join(", ", columns);
            string valuesList = string.Join(", ", columns.Select(c => "@" + c));

            return (SqlExtended)Append(new Sql($"INSERT INTO {tableName} ({columnList}) VALUES ({valuesList})"));
        }

        /// <summary>
        /// 创建批量更新SQL
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="tableName">表名</param>
        /// <param name="columns">要更新的列名数组</param>
        /// <param name="keyColumn">主键列名</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended BatchUpdate<T>(string tableName, string[] columns, string keyColumn) where T : class
        {
            if (string.IsNullOrEmpty(tableName))
                tableName = DapperExtensions.DapperExtensions.GetTableName<T>();

            string setClause = string.Join(", ", columns.Select(c => $"{c} = @{c}"));

            return (SqlExtended)Append(new Sql($"UPDATE {tableName} SET {setClause} WHERE {keyColumn} = @{keyColumn}"));
        }

        /// <summary>
        /// 创建批量删除SQL
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="tableName">表名</param>
        /// <param name="keyColumn">主键列名</param>
        /// <param name="count">记录数量</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended BatchDelete<T>(string tableName, string keyColumn, int count) where T : class
        {
            if (string.IsNullOrEmpty(tableName))
                tableName = DapperExtensions.DapperExtensions.GetTableName<T>();

            return (SqlExtended)Append(new Sql($"DELETE FROM {tableName} WHERE {keyColumn} = @{keyColumn}"));
        }

        #endregion

        #region 参数管理

        /// <summary>
        /// 添加命名参数
        /// </summary>
        /// <param name="name">参数名</param>
        /// <param name="value">参数值</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended AddParameter(string name, object value)
        {
            _parameterManager.AddParameter(name, value);
            return this;
        }

        /// <summary>
        /// 添加多个参数
        /// </summary>
        /// <param name="parameters">参数对象</param>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended AddParameters(object parameters)
        {
            if (parameters == null)
                return this;

            var properties = parameters.GetType().GetProperties();
            foreach (var prop in properties)
            {
                string name = "@" + prop.Name;
                object value = prop.GetValue(parameters);
                _parameterManager.AddParameter(name, value);
            }

            return this;
        }

        /// <summary>
        /// 获取所有参数
        /// </summary>
        /// <returns>参数字典</returns>
        public Dictionary<string, object> GetParameters()
        {
            return new Dictionary<string, object>(_parameterManager.Parameters);
        }

        /// <summary>
        /// 清空所有参数
        /// </summary>
        /// <returns>当前SqlExtended实例</returns>
        public SqlExtended ClearParameters()
        {
            _parameterManager.Clear();
            return this;
        }

        #endregion
    }
}
