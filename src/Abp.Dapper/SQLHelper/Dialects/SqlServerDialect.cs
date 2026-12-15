using System;
using System.Collections.Generic;
using System.Text;

namespace Abp.SQLHelper.Dialects
{
    /// <summary>
    /// SQL Server方言实现
    /// </summary>
    public class SqlServerDialect : SqlDialectBase
    {
        /// <summary>
        /// 获取方言名称
        /// </summary>
        public override string Name => "SqlServer";

        /// <summary>
        /// 获取引用标识符的开始字符
        /// </summary>
        public override char OpenQuote => '[';

        /// <summary>
        /// 获取引用标识符的结束字符
        /// </summary>
        public override char CloseQuote => ']';

        /// <summary>
        /// 获取最后插入ID的SQL语句
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <returns>SQL语句</returns>
        public override string GetIdentitySql(string tableName)
        {
            return "SELECT CAST(SCOPE_IDENTITY() AS BIGINT) AS [Id]";
        }

        /// <summary>
        /// 获取分页SQL语句
        /// </summary>
        /// <param name="sql">原始SQL</param>
        /// <param name="pageNumber">页码（从0开始）</param>
        /// <param name="pageSize">每页记录数</param>
        /// <param name="parameters">参数集合</param>
        /// <returns>分页SQL语句</returns>
        public override string GetPagingSql(string sql, int pageNumber, int pageSize, IDictionary<string, object> parameters)
        {
            // 检查SQL是否包含ORDER BY子句
            if (!ContainsOrderBy(sql))
            {
                sql += " ORDER BY (SELECT NULL)";
            }

            // 计算偏移量
            int offset = pageNumber * pageSize;

            // 构建分页SQL
            var pagingSql = $"{sql} OFFSET {offset} ROWS FETCH NEXT {pageSize} ROWS ONLY";

            return pagingSql;
        }

        /// <summary>
        /// 获取批量插入语句
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <param name="columnNames">列名数组</param>
        /// <param name="parameterNames">参数名数组</param>
        /// <param name="batchSize">批次大小</param>
        /// <returns>批量插入SQL语句</returns>
        public override string GetBatchInsertSql(string tableName, string[] columnNames, string[] parameterNames, int batchSize)
        {
            // SQL Server支持多行VALUES语法
            return base.GetBatchInsertSql(tableName, columnNames, parameterNames, batchSize);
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
        public override string GetBatchUpdateSql(string tableName, string[] columnNames, string[] parameterNames, string keyColumn, string keyParameterName)
        {
            // SQL Server 2008+支持MERGE语法进行批量更新
            // 这里使用临时表和MERGE语法实现批量更新
            var sb = new StringBuilder();

            // 声明临时表类型
            sb.AppendLine("DECLARE @TempTable TABLE (");
            for (int i = 0; i < columnNames.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(QuoteIdentifier(columnNames[i])).Append(" NVARCHAR(MAX)");
            }
            sb.Append(", ").Append(QuoteIdentifier(keyColumn)).AppendLine(" BIGINT");
            sb.AppendLine(");");

            // 插入数据到临时表
            sb.AppendLine("INSERT INTO @TempTable VALUES ");
            sb.AppendLine("/* 这里将由参数化查询填充值 */;");

            // MERGE语句
            sb.Append("MERGE ").Append(tableName).AppendLine(" AS target");
            sb.AppendLine("USING @TempTable AS source");
            sb.Append("ON (target.").Append(QuoteIdentifier(keyColumn)).Append(" = source.").Append(QuoteIdentifier(keyColumn)).AppendLine(")");
            sb.AppendLine("WHEN MATCHED THEN");
            sb.Append("UPDATE SET ");

            for (int i = 0; i < columnNames.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append("target.").Append(QuoteIdentifier(columnNames[i])).Append(" = source.").Append(QuoteIdentifier(columnNames[i]));
            }

            sb.AppendLine(";");

            return sb.ToString();
        }

        /// <summary>
        /// 获取批量删除语句
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <param name="keyColumn">主键列名</param>
        /// <param name="keyParameterNames">主键参数名数组</param>
        /// <returns>批量删除SQL语句</returns>
        public override string GetBatchDeleteSql(string tableName, string keyColumn, string[] keyParameterNames)
        {
            // SQL Server支持IN子句进行批量删除
            return base.GetBatchDeleteSql(tableName, keyColumn, keyParameterNames);
        }

        /// <summary>
        /// 检查SQL是否包含ORDER BY子句
        /// </summary>
        /// <param name="sql">SQL语句</param>
        /// <returns>是否包含ORDER BY子句</returns>
        private bool ContainsOrderBy(string sql)
        {
            return sql.ToUpperInvariant().Contains("ORDER BY");
        }
    }
}
