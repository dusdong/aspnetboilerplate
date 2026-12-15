using System;

namespace Abp.SQLHelper.Exceptions
{
    /// <summary>
    /// SQL参数异常，表示SQL参数处理过程中发生的错误
    /// </summary>
    public class SqlParameterException : SqlException
    {
        /// <summary>
        /// 获取或设置参数名
        /// </summary>
        public string ParameterName { get; }

        /// <summary>
        /// 初始化SQL参数异常
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="parameterName">参数名</param>
        public SqlParameterException(string message, string parameterName) : base(message)
        {
            ParameterName = parameterName;
        }

        /// <summary>
        /// 初始化SQL参数异常
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="parameterName">参数名</param>
        /// <param name="sql">SQL语句</param>
        public SqlParameterException(string message, string parameterName, string sql) : base(message, sql)
        {
            ParameterName = parameterName;
        }

        /// <summary>
        /// 初始化SQL参数异常
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="parameterName">参数名</param>
        /// <param name="innerException">内部异常</param>
        public SqlParameterException(string message, string parameterName, Exception innerException) : base(message, innerException)
        {
            ParameterName = parameterName;
        }

        /// <summary>
        /// 初始化SQL参数异常
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="parameterName">参数名</param>
        /// <param name="sql">SQL语句</param>
        /// <param name="innerException">内部异常</param>
        public SqlParameterException(string message, string parameterName, string sql, Exception innerException) : base(message, sql, innerException)
        {
            ParameterName = parameterName;
        }

        /// <summary>
        /// 获取异常详细信息
        /// </summary>
        /// <returns>异常详细信息</returns>
        public override string ToString()
        {
            return $"{base.ToString()}\r\nParameter: {ParameterName}";
        }
    }
}
