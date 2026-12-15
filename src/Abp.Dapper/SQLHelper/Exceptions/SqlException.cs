using System;

namespace Abp.SQLHelper.Exceptions
{
    /// <summary>
    /// SQL异常基类
    /// </summary>
    public class SqlException : Exception
    {
        /// <summary>
        /// 获取或设置SQL语句
        /// </summary>
        public string Sql { get; }

        /// <summary>
        /// 初始化SQL异常
        /// </summary>
        /// <param name="message">错误消息</param>
        public SqlException(string message) : base(message)
        {
        }

        /// <summary>
        /// 初始化SQL异常
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="sql">SQL语句</param>
        public SqlException(string message, string sql) : base(message)
        {
            Sql = sql;
        }

        /// <summary>
        /// 初始化SQL异常
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="innerException">内部异常</param>
        public SqlException(string message, Exception innerException) : base(message, innerException)
        {
        }

        /// <summary>
        /// 初始化SQL异常
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="sql">SQL语句</param>
        /// <param name="innerException">内部异常</param>
        public SqlException(string message, string sql, Exception innerException) : base(message, innerException)
        {
            Sql = sql;
        }

        /// <summary>
        /// 获取异常详细信息
        /// </summary>
        /// <returns>异常详细信息</returns>
        public override string ToString()
        {
            if (string.IsNullOrEmpty(Sql))
                return base.ToString();

            return $"{base.ToString()}\r\nSQL: {Sql}";
        }
    }
}
