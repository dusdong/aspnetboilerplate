using System;
using System.Collections.Generic;

namespace Abp.SQLHelper.Dialects
{
    /// <summary>
    /// SQL方言工厂，用于创建和管理SQL方言实例
    /// </summary>
    public class SqlDialectFactory
    {
        private static readonly Dictionary<string, ISqlDialect> _dialects = new Dictionary<string, ISqlDialect>(StringComparer.OrdinalIgnoreCase);
        private static readonly object _lock = new object();
        private static ISqlDialect _defaultDialect;

        /// <summary>
        /// 静态构造函数，注册默认方言
        /// </summary>
        static SqlDialectFactory()
        {
            // 注册默认方言
            RegisterDialect(new SqlServerDialect());
            RegisterDialect(new MySqlDialect());
            RegisterDialect(new PostgreSqlDialect());
            RegisterDialect(new SqliteDialect());
            RegisterDialect(new OracleDialect());

            // 设置默认方言为SQL Server
            _defaultDialect = _dialects["SqlServer"];
        }

        /// <summary>
        /// 获取默认方言
        /// </summary>
        public static ISqlDialect DefaultDialect => _defaultDialect;

        /// <summary>
        /// 设置默认方言
        /// </summary>
        /// <param name="dialectName">方言名称</param>
        public static void SetDefaultDialect(string dialectName)
        {
            if (string.IsNullOrWhiteSpace(dialectName))
                throw new ArgumentNullException(nameof(dialectName));

            lock (_lock)
            {
                if (!_dialects.TryGetValue(dialectName, out var dialect))
                    throw new ArgumentException($"Dialect '{dialectName}' is not registered.", nameof(dialectName));

                _defaultDialect = dialect;
            }
        }

        /// <summary>
        /// 注册方言
        /// </summary>
        /// <param name="dialect">方言实例</param>
        public static void RegisterDialect(ISqlDialect dialect)
        {
            if (dialect == null)
                throw new ArgumentNullException(nameof(dialect));

            lock (_lock)
            {
                _dialects[dialect.Name] = dialect;
            }
        }

        /// <summary>
        /// 获取方言
        /// </summary>
        /// <param name="dialectName">方言名称</param>
        /// <returns>方言实例</returns>
        public static ISqlDialect GetDialect(string dialectName)
        {
            if (string.IsNullOrWhiteSpace(dialectName))
                return _defaultDialect;

            lock (_lock)
            {
                if (_dialects.TryGetValue(dialectName, out var dialect))
                    return dialect;

                throw new ArgumentException($"Dialect '{dialectName}' is not registered.", nameof(dialectName));
            }
        }

        /// <summary>
        /// 获取所有已注册的方言名称
        /// </summary>
        /// <returns>方言名称列表</returns>
        public static IEnumerable<string> GetRegisteredDialectNames()
        {
            lock (_lock)
            {
                return new List<string>(_dialects.Keys);
            }
        }
    }
}
