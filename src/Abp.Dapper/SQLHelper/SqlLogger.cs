using System;
using System.Collections.Generic;
using System.Diagnostics;
using Abp.Logging;
using Castle.Core.Logging;

namespace Abp.SQLHelper
{
    /// <summary>
    /// SQL日志记录器，用于记录SQL执行信息和错误
    /// </summary>
    public class SqlLogger
    {
        private readonly ILogger _logger;
        private readonly Dictionary<string, Stopwatch> _timers;

        /// <summary>
        /// 是否启用日志记录
        /// </summary>
        public bool IsEnabled { get; set; } = true;

        /// <summary>
        /// 慢查询阈值（毫秒）
        /// </summary>
        public int SlowQueryThreshold { get; set; } = 1000;

        /// <summary>
        /// 初始化SQL日志记录器
        /// </summary>
        /// <param name="logger">日志记录器</param>
        public SqlLogger(ILogger logger)
        {
            _logger = logger ?? NullLogger.Instance;
            _timers = new Dictionary<string, Stopwatch>();
        }

        /// <summary>
        /// 记录SQL开始执行
        /// </summary>
        /// <param name="id">SQL标识</param>
        /// <param name="sql">SQL语句</param>
        /// <param name="parameters">参数</param>
        public void LogStart(string id, string sql, object[] parameters = null)
        {
            if (!IsEnabled) return;

            var stopwatch = new Stopwatch();
            stopwatch.Start();
            _timers[id] = stopwatch;

            if (_logger.IsDebugEnabled)
            {
                _logger.Debug($"SQL Executing [{id}]: {sql}");
                if (parameters != null && parameters.Length > 0)
                {
                    _logger.Debug($"Parameters: {string.Join(", ", parameters)}");
                }
            }
        }

        /// <summary>
        /// 记录SQL执行完成
        /// </summary>
        /// <param name="id">SQL标识</param>
        /// <param name="rowCount">影响行数</param>
        public void LogComplete(string id, int rowCount = 0)
        {
            if (!IsEnabled) return;

            if (_timers.TryGetValue(id, out var stopwatch))
            {
                stopwatch.Stop();
                var elapsed = stopwatch.ElapsedMilliseconds;
                _timers.Remove(id);

                if (elapsed >= SlowQueryThreshold)
                {
                    _logger.Warn($"Slow SQL [{id}] completed in {elapsed}ms, affected {rowCount} rows.");
                }
                else if (_logger.IsDebugEnabled)
                {
                    _logger.Debug($"SQL [{id}] completed in {elapsed}ms, affected {rowCount} rows.");
                }
            }
        }

        /// <summary>
        /// 记录SQL执行错误
        /// </summary>
        /// <param name="id">SQL标识</param>
        /// <param name="exception">异常</param>
        public void LogError(string id, Exception exception)
        {
            if (!IsEnabled) return;

            if (_timers.TryGetValue(id, out var stopwatch))
            {
                stopwatch.Stop();
                var elapsed = stopwatch.ElapsedMilliseconds;
                _timers.Remove(id);

                _logger.Error($"SQL [{id}] failed after {elapsed}ms: {exception.Message}", exception);
            }
            else
            {
                _logger.Error($"SQL [{id}] failed: {exception.Message}", exception);
            }
        }
    }
}
