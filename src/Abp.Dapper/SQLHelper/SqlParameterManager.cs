using System;
using System.Collections.Generic;
using System.Text;

namespace Abp.SQLHelper
{
    /// <summary>
    /// SQL参数管理器，用于管理SQL参数的创建、缓存和重用
    /// </summary>
    public class SqlParameterManager
    {
        private readonly IParameterProcessor _parameterProcessor;
        private readonly List<object> _parameters;
        private readonly Dictionary<string, int> _parameterCache;
        private readonly Dictionary<string, object> _namedParameters;

        /// <summary>
        /// 获取参数集合
        /// </summary>
        public IReadOnlyList<object> ParameterList => _parameters;

        /// <summary>
        /// 获取命名参数集合
        /// </summary>
        public IReadOnlyDictionary<string, object> Parameters => _namedParameters;

        /// <summary>
        /// 初始化SQL参数管理器
        /// </summary>
        /// <param name="parameterProcessor">参数处理器</param>
        public SqlParameterManager(IParameterProcessor parameterProcessor)
        {
            _parameterProcessor = parameterProcessor ?? throw new ArgumentNullException(nameof(parameterProcessor));
            _parameters = new List<object>();
            _parameterCache = new Dictionary<string, int>();
            _namedParameters = new Dictionary<string, object>();
        }

        /// <summary>
        /// 处理SQL语句中的参数
        /// </summary>
        /// <param name="sql">SQL语句</param>
        /// <param name="args">参数数组</param>
        /// <returns>处理后的SQL语句</returns>
        public string ProcessSql(string sql, object[] args)
        {
            return _parameterProcessor.ProcessParameters(sql, args, _parameters);
        }

        /// <summary>
        /// 添加参数
        /// </summary>
        /// <param name="value">参数值</param>
        /// <returns>参数名</returns>
        public string AddParameter(object value)
        {
            _parameters.Add(value);
            return _parameterProcessor.GetParameterName(_parameters.Count - 1);
        }

        /// <summary>
        /// 添加参数并缓存
        /// </summary>
        /// <param name="key">缓存键</param>
        /// <param name="value">参数值</param>
        /// <returns>参数名</returns>
        public string AddParameterWithCache(string key, object value)
        {
            if (_parameterCache.TryGetValue(key, out int index))
            {
                return _parameterProcessor.GetParameterName(index);
            }

            _parameters.Add(value);
            index = _parameters.Count - 1;
            _parameterCache[key] = index;
            return _parameterProcessor.GetParameterName(index);
        }

        /// <summary>
        /// 处理复杂参数（如集合类型）
        /// </summary>
        /// <param name="value">参数值</param>
        /// <returns>处理后的参数表达式</returns>
        public string ProcessComplexParameter(object value)
        {
            return _parameterProcessor.ProcessComplexParameter(value, _parameters);
        }

        /// <summary>
        /// 清空参数
        /// </summary>
        public void Clear()
        {
            _parameters.Clear();
            _parameterCache.Clear();
            _namedParameters.Clear();
        }

        /// <summary>
        /// 获取参数数组
        /// </summary>
        /// <returns>参数数组</returns>
        public object[] GetParameterArray()
        {
            return _parameters.ToArray();
        }

        /// <summary>
        /// 添加命名参数
        /// </summary>
        /// <param name="name">参数名</param>
        /// <param name="value">参数值</param>
        /// <returns>当前实例</returns>
        public SqlParameterManager AddParameter(string name, object value)
        {
            if (!name.StartsWith("@"))
                name = "@" + name;

            _namedParameters[name] = value;
            return this;
        }

        /// <summary>
        /// 添加多个参数
        /// </summary>
        /// <param name="parameters">参数对象</param>
        /// <returns>当前实例</returns>
        public SqlParameterManager AddParameters(object parameters)
        {
            if (parameters == null)
                return this;

            if (parameters is IDictionary<string, object> dict)
            {
                foreach (var pair in dict)
                {
                    AddParameter(pair.Key, pair.Value);
                }
                return this;
            }

            var processedParams = _parameterProcessor.ProcessParameters(parameters);
            foreach (var pair in processedParams)
            {
                _namedParameters[pair.Key] = pair.Value;
            }

            return this;
        }

        /// <summary>
        /// 获取参数名
        /// </summary>
        /// <param name="prefix">前缀</param>
        /// <returns>参数名</returns>
        public string GetParameterName(string prefix)
        {
            return "@" + prefix + Guid.NewGuid().ToString("N").Substring(0, 8);
        }

        /// <summary>
        /// 合并参数
        /// </summary>
        /// <param name="parameters">要合并的参数</param>
        /// <returns>当前实例</returns>
        public SqlParameterManager MergeParameters(IReadOnlyDictionary<string, object> parameters)
        {
            if (parameters == null)
                return this;

            foreach (var pair in parameters)
            {
                _namedParameters[pair.Key] = pair.Value;
            }

            return this;
        }
    }
}
