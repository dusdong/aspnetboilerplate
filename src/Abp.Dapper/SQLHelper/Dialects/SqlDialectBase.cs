using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Abp.SQLHelper.Dialects
{
    /// <summary>
    /// SQL方言基类，提供通用实现
    /// </summary>
    public abstract class SqlDialectBase : ISqlDialect
    {
        /// <summary>
        /// 获取方言名称
        /// </summary>
        public abstract string Name { get; }

        /// <summary>
        /// 获取引用标识符的开始字符
        /// </summary>
        public virtual char OpenQuote => '"';

        /// <summary>
        /// 获取引用标识符的结束字符
        /// </summary>
        public virtual char CloseQuote => '"';

        /// <summary>
        /// 获取参数前缀字符
        /// </summary>
        public virtual char ParameterPrefix => '@';

        /// <summary>
        /// 获取批处理分隔符
        /// </summary>
        public virtual string BatchSeparator => ";" + Environment.NewLine;

        /// <summary>
        /// 是否支持多语句执行
        /// </summary>
        public virtual bool SupportsMultipleStatements => true;

        /// <summary>
        /// 获取空条件表达式
        /// </summary>
        public virtual string EmptyExpression => "1=1";

        /// <summary>
        /// 获取最后插入ID的SQL语句
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <returns>SQL语句</returns>
        public abstract string GetIdentitySql(string tableName);

        /// <summary>
        /// 获取分页SQL语句
        /// </summary>
        /// <param name="sql">原始SQL</param>
        /// <param name="pageNumber">页码（从0开始）</param>
        /// <param name="pageSize">每页记录数</param>
        /// <param name="parameters">参数集合</param>
        /// <returns>分页SQL语句</returns>
        public abstract string GetPagingSql(string sql, int pageNumber, int pageSize, IDictionary<string, object> parameters);

        /// <summary>
        /// 获取表名的完整表示
        /// </summary>
        /// <param name="schemaName">架构名</param>
        /// <param name="tableName">表名</param>
        /// <param name="alias">别名</param>
        /// <returns>完整表名</returns>
        public virtual string GetTableName(string schemaName, string tableName, string alias)
        {
            if (string.IsNullOrWhiteSpace(tableName))
            {
                throw new ArgumentNullException(nameof(tableName));
            }

            var result = new StringBuilder();

            if (!string.IsNullOrWhiteSpace(schemaName))
            {
                result.Append(QuoteIdentifier(schemaName)).Append('.');
            }

            result.Append(QuoteIdentifier(tableName));

            if (!string.IsNullOrWhiteSpace(alias))
            {
                result.Append(" AS ").Append(QuoteIdentifier(alias));
            }

            return result.ToString();
        }

        /// <summary>
        /// 获取列名的完整表示
        /// </summary>
        /// <param name="prefix">前缀（通常是表名或别名）</param>
        /// <param name="columnName">列名</param>
        /// <param name="alias">别名</param>
        /// <returns>完整列名</returns>
        public virtual string GetColumnName(string prefix, string columnName, string alias)
        {
            if (string.IsNullOrWhiteSpace(columnName))
            {
                throw new ArgumentNullException(nameof(columnName));
            }

            var result = new StringBuilder();

            if (!string.IsNullOrWhiteSpace(prefix))
            {
                result.Append(QuoteIdentifier(prefix)).Append('.');
            }

            result.Append(QuoteIdentifier(columnName));

            if (!string.IsNullOrWhiteSpace(alias))
            {
                result.Append(" AS ").Append(QuoteIdentifier(alias));
            }

            return result.ToString();
        }

        /// <summary>
        /// 获取批量插入语句
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <param name="columnNames">列名数组</param>
        /// <param name="parameterNames">参数名数组</param>
        /// <param name="batchSize">批次大小</param>
        /// <returns>批量插入SQL语句</returns>
        public virtual string GetBatchInsertSql(string tableName, string[] columnNames, string[] parameterNames, int batchSize)
        {
            if (string.IsNullOrWhiteSpace(tableName))
                throw new ArgumentNullException(nameof(tableName));

            if (columnNames == null || columnNames.Length == 0)
                throw new ArgumentNullException(nameof(columnNames));

            if (parameterNames == null || parameterNames.Length == 0)
                throw new ArgumentNullException(nameof(parameterNames));

            if (columnNames.Length != parameterNames.Length)
                throw new ArgumentException("Column names and parameter names must have the same length");

            var sql = new StringBuilder();
            sql.Append("INSERT INTO ").Append(tableName).Append(" (");

            // 添加列名
            for (int i = 0; i < columnNames.Length; i++)
            {
                if (i > 0) sql.Append(", ");
                sql.Append(QuoteIdentifier(columnNames[i]));
            }

            sql.Append(") VALUES ");

            // 添加参数
            for (int i = 0; i < batchSize; i++)
            {
                if (i > 0) sql.Append(", ");
                sql.Append("(");

                for (int j = 0; j < parameterNames.Length; j++)
                {
                    if (j > 0) sql.Append(", ");
                    sql.Append(parameterNames[j]).Append(i);
                }

                sql.Append(")");
            }

            return sql.ToString();
        }

        /// <summary>
        /// 获取批量更新语句
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <param name="columnNames">列名数组</param>
        /// <param name="parameterNames">参数名数组</param>
        /// <param name="keyColumn">主键列名</param>
        /// <param name="keyParameterName">主键参数名</param>
        /// <returns>批量更新SQL语句</returns>
        public virtual string GetBatchUpdateSql(string tableName, string[] columnNames, string[] parameterNames, string keyColumn, string keyParameterName)
        {
            // 默认实现使用多个单独的UPDATE语句
            // 子类可以根据特定数据库优化此实现
            if (string.IsNullOrWhiteSpace(tableName))
                throw new ArgumentNullException(nameof(tableName));

            if (columnNames == null || columnNames.Length == 0)
                throw new ArgumentNullException(nameof(columnNames));

            if (parameterNames == null || parameterNames.Length == 0)
                throw new ArgumentNullException(nameof(parameterNames));

            if (columnNames.Length != parameterNames.Length)
                throw new ArgumentException("Column names and parameter names must have the same length");

            var sql = new StringBuilder();
            sql.Append("UPDATE ").Append(tableName).Append(" SET ");

            // 添加列名和参数
            for (int i = 0; i < columnNames.Length; i++)
            {
                if (i > 0) sql.Append(", ");
                sql.Append(QuoteIdentifier(columnNames[i])).Append(" = ").Append(parameterNames[i]);
            }

            sql.Append(" WHERE ").Append(QuoteIdentifier(keyColumn)).Append(" = ").Append(keyParameterName);

            return sql.ToString();
        }

        /// <summary>
        /// 获取批量删除语句
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <param name="keyColumn">主键列名</param>
        /// <param name="keyParameterNames">主键参数名数组</param>
        /// <returns>批量删除SQL语句</returns>
        public virtual string GetBatchDeleteSql(string tableName, string keyColumn, string[] keyParameterNames)
        {
            if (string.IsNullOrWhiteSpace(tableName))
                throw new ArgumentNullException(nameof(tableName));

            if (string.IsNullOrWhiteSpace(keyColumn))
                throw new ArgumentNullException(nameof(keyColumn));

            if (keyParameterNames == null || keyParameterNames.Length == 0)
                throw new ArgumentNullException(nameof(keyParameterNames));

            var sql = new StringBuilder();
            sql.Append("DELETE FROM ").Append(tableName).Append(" WHERE ").Append(QuoteIdentifier(keyColumn)).Append(" IN (");

            // 添加参数
            for (int i = 0; i < keyParameterNames.Length; i++)
            {
                if (i > 0) sql.Append(", ");
                sql.Append(keyParameterNames[i]);
            }

            sql.Append(")");

            return sql.ToString();
        }

        /// <summary>
        /// 引用标识符
        /// </summary>
        /// <param name="identifier">标识符</param>
        /// <returns>引用后的标识符</returns>
        public virtual string QuoteIdentifier(string identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier))
                return identifier;

            if (identifier == "*" || IsQuoted(identifier))
                return identifier;

            return $"{OpenQuote}{identifier.Trim()}{CloseQuote}";
        }

        /// <summary>
        /// 检查标识符是否已被引用
        /// </summary>
        /// <param name="identifier">标识符</param>
        /// <returns>是否已被引用</returns>
        public virtual bool IsQuoted(string identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier))
                return false;

            identifier = identifier.Trim();
            return identifier.Length >= 2 && identifier[0] == OpenQuote && identifier[identifier.Length - 1] == CloseQuote;
        }
    }
}
