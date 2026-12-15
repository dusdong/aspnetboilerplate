using System;

namespace Abp.SQLHelper.Exceptions
{
    /// <summary>
    /// SQL语法异常，表示SQL语法错误
    /// </summary>
    public class SqlSyntaxException : SqlException
    {
        /// <summary>
        /// 获取或设置错误位置
        /// </summary>
        public string ErrorPosition { get; }

        /// <summary>
        /// 初始化SQL语法异常
        /// </summary>
        /// <param name="message">错误消息</param>
        public SqlSyntaxException(string message) : base(message)
        {
        }

        /// <summary>
        /// 初始化SQL语法异常
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="sql">SQL语句</param>
        public SqlSyntaxException(string message, string sql) : base(message, sql)
        {
        }

        /// <summary>
        /// 初始化SQL语法异常
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="sql">SQL语句</param>
        /// <param name="errorPosition">错误位置</param>
        public SqlSyntaxException(string message, string sql, string errorPosition) : base(message, sql)
        {
            ErrorPosition = errorPosition;
        }

        /// <summary>
        /// 初始化SQL语法异常
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="innerException">内部异常</param>
        public SqlSyntaxException(string message, Exception innerException) : base(message, innerException)
        {
        }

        /// <summary>
        /// 初始化SQL语法异常
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="sql">SQL语句</param>
        /// <param name="innerException">内部异常</param>
        public SqlSyntaxException(string message, string sql, Exception innerException) : base(message, sql, innerException)
        {
        }

        /// <summary>
        /// 初始化SQL语法异常
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="sql">SQL语句</param>
        /// <param name="errorPosition">错误位置</param>
        /// <param name="innerException">内部异常</param>
        public SqlSyntaxException(string message, string sql, string errorPosition, Exception innerException) : base(message, sql, innerException)
        {
            ErrorPosition = errorPosition;
        }

        /// <summary>
        /// 获取异常详细信息
        /// </summary>
        /// <returns>异常详细信息</returns>
        public override string ToString()
        {
            if (string.IsNullOrEmpty(ErrorPosition))
                return base.ToString();

            return $"{base.ToString()}\r\nError Position: {ErrorPosition}";
        }
    }
}
