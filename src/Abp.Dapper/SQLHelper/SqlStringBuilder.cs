using System;
using System.Collections.Generic;
using System.Text;

namespace Abp.SQLHelper
{
    /// <summary>
    /// SQL字符串构建器，用于优化SQL字符串拼接
    /// </summary>
    public class SqlStringBuilder
    {
        private readonly StringBuilder _stringBuilder;
        private readonly Dictionary<string, string> _sqlFragmentCache;

        /// <summary>
        /// 获取当前SQL字符串长度
        /// </summary>
        public int Length => _stringBuilder.Length;

        /// <summary>
        /// 初始化SQL字符串构建器
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public SqlStringBuilder(int capacity = 256)
        {
            _stringBuilder = new StringBuilder(capacity);
            _sqlFragmentCache = new Dictionary<string, string>();
        }

        /// <summary>
        /// 追加SQL片段
        /// </summary>
        /// <param name="sql">SQL片段</param>
        /// <returns>当前构建器实例</returns>
        public SqlStringBuilder Append(string sql)
        {
            if (string.IsNullOrEmpty(sql))
                return this;

            _stringBuilder.Append(sql);
            return this;
        }

        /// <summary>
        /// 追加SQL片段并添加换行
        /// </summary>
        /// <param name="sql">SQL片段</param>
        /// <returns>当前构建器实例</returns>
        public SqlStringBuilder AppendLine(string sql)
        {
            if (string.IsNullOrEmpty(sql))
                return this;

            _stringBuilder.AppendLine(sql);
            return this;
        }

        /// <summary>
        /// 追加带缓存的SQL片段
        /// </summary>
        /// <param name="key">缓存键</param>
        /// <param name="sqlGenerator">SQL生成函数</param>
        /// <returns>当前构建器实例</returns>
        public SqlStringBuilder AppendCached(string key, Func<string> sqlGenerator)
        {
            if (!_sqlFragmentCache.TryGetValue(key, out string cachedSql))
            {
                cachedSql = sqlGenerator();
                _sqlFragmentCache[key] = cachedSql;
            }

            _stringBuilder.Append(cachedSql);
            return this;
        }

        /// <summary>
        /// 追加格式化的SQL片段
        /// </summary>
        /// <param name="format">格式字符串</param>
        /// <param name="args">格式参数</param>
        /// <returns>当前构建器实例</returns>
        public SqlStringBuilder AppendFormat(string format, params object[] args)
        {
            _stringBuilder.AppendFormat(format, args);
            return this;
        }

        /// <summary>
        /// 追加SQL子句，如果当前不为空则添加前缀
        /// </summary>
        /// <param name="prefix">前缀</param>
        /// <param name="sql">SQL片段</param>
        /// <returns>当前构建器实例</returns>
        public SqlStringBuilder AppendClause(string prefix, string sql)
        {
            if (string.IsNullOrEmpty(sql))
                return this;

            if (_stringBuilder.Length > 0)
                _stringBuilder.Append(" ").Append(prefix).Append(" ");

            _stringBuilder.Append(sql);
            return this;
        }

        /// <summary>
        /// 清空构建器
        /// </summary>
        /// <returns>当前构建器实例</returns>
        public SqlStringBuilder Clear()
        {
            _stringBuilder.Clear();
            return this;
        }

        /// <summary>
        /// 清空SQL片段缓存
        /// </summary>
        public void ClearCache()
        {
            _sqlFragmentCache.Clear();
        }

        /// <summary>
        /// 转换为字符串
        /// </summary>
        /// <returns>构建的SQL字符串</returns>
        public override string ToString()
        {
            return _stringBuilder.ToString();
        }
    }
}
