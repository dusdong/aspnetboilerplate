using System.Collections.Generic;

namespace Abp.SQLHelper.Dialects
{
    /// <summary>
    /// SQL方言接口，定义不同数据库方言的特定行为
    /// </summary>
    public interface ISqlDialect
    {
        /// <summary>
        /// 获取方言名称
        /// </summary>
        string Name { get; }

        /// <summary>
        /// 获取引用标识符的开始字符
        /// </summary>
        char OpenQuote { get; }

        /// <summary>
        /// 获取引用标识符的结束字符
        /// </summary>
        char CloseQuote { get; }

        /// <summary>
        /// 获取参数前缀字符
        /// </summary>
        char ParameterPrefix { get; }

        /// <summary>
        /// 获取批处理分隔符
        /// </summary>
        string BatchSeparator { get; }

        /// <summary>
        /// 是否支持多语句执行
        /// </summary>
        bool SupportsMultipleStatements { get; }

        /// <summary>
        /// 获取空条件表达式
        /// </summary>
        string EmptyExpression { get; }

        /// <summary>
        /// 获取最后插入ID的SQL语句
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <returns>SQL语句</returns>
        string GetIdentitySql(string tableName);

        /// <summary>
        /// 获取分页SQL语句
        /// </summary>
        /// <param name="sql">原始SQL</param>
        /// <param name="pageNumber">页码（从0开始）</param>
        /// <param name="pageSize">每页记录数</param>
        /// <param name="parameters">参数集合</param>
        /// <returns>分页SQL语句</returns>
        string GetPagingSql(string sql, int pageNumber, int pageSize, IDictionary<string, object> parameters);

        /// <summary>
        /// 获取表名的完整表示
        /// </summary>
        /// <param name="schemaName">架构名</param>
        /// <param name="tableName">表名</param>
        /// <param name="alias">别名</param>
        /// <returns>完整表名</returns>
        string GetTableName(string schemaName, string tableName, string alias);

        /// <summary>
        /// 获取列名的完整表示
        /// </summary>
        /// <param name="prefix">前缀（通常是表名或别名）</param>
        /// <param name="columnName">列名</param>
        /// <param name="alias">别名</param>
        /// <returns>完整列名</returns>
        string GetColumnName(string prefix, string columnName, string alias);

        /// <summary>
        /// 获取批量插入语句
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <param name="columnNames">列名数组</param>
        /// <param name="parameterNames">参数名数组</param>
        /// <param name="batchSize">批次大小</param>
        /// <returns>批量插入SQL语句</returns>
        string GetBatchInsertSql(string tableName, string[] columnNames, string[] parameterNames, int batchSize);

        /// <summary>
        /// 获取批量更新语句
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <param name="columnNames">列名数组</param>
        /// <param name="parameterNames">参数名数组</param>
        /// <param name="keyColumn">主键列名</param>
        /// <param name="keyParameterName">主键参数名</param>
        /// <returns>批量更新SQL语句</returns>
        string GetBatchUpdateSql(string tableName, string[] columnNames, string[] parameterNames, string keyColumn, string keyParameterName);

        /// <summary>
        /// 获取批量删除语句
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <param name="keyColumn">主键列名</param>
        /// <param name="keyParameterNames">主键参数名数组</param>
        /// <returns>批量删除SQL语句</returns>
        string GetBatchDeleteSql(string tableName, string keyColumn, string[] keyParameterNames);

        /// <summary>
        /// 引用标识符
        /// </summary>
        /// <param name="identifier">标识符</param>
        /// <returns>引用后的标识符</returns>
        string QuoteIdentifier(string identifier);

        /// <summary>
        /// 检查标识符是否已被引用
        /// </summary>
        /// <param name="identifier">标识符</param>
        /// <returns>是否已被引用</returns>
        bool IsQuoted(string identifier);
    }
}
