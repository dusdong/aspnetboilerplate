using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace Abp.SQLHelper
{
    /// <summary>
    /// 默认参数处理器实现
    /// </summary>
    public class DefaultParameterProcessor : IParameterProcessor
    {
        private static readonly Regex ParameterRegex = new Regex(@"(?<!@)@\w+", RegexOptions.Compiled);
        private const string ParameterPrefix = "@p";

        /// <summary>
        /// 处理SQL语句中的参数，将参数替换为对应的参数名
        /// </summary>
        /// <param name="sql">原始SQL语句</param>
        /// <param name="parameters">参数值数组</param>
        /// <param name="parameterCollection">最终参数集合</param>
        /// <returns>处理后的SQL语句</returns>
        public string ProcessParameters(string sql, object[] parameters, ICollection<object> parameterCollection)
        {
            if (string.IsNullOrEmpty(sql))
                return sql;

            var parameterCache = new Dictionary<string, int>();

            return ParameterRegex.Replace(sql, match =>
            {
                string paramName = match.Value.Substring(1);

                // 检查参数缓存
                if (parameterCache.TryGetValue(paramName, out int cachedIndex))
                {
                    return GetParameterName(cachedIndex);
                }

                object paramValue;
                int paramIndex;

                // 处理数字索引参数 (@0, @1, @2...)
                if (int.TryParse(paramName, out paramIndex))
                {
                    if (paramIndex < 0 || paramIndex >= parameters.Length)
                    {
                        throw new ArgumentOutOfRangeException(
                            $"Parameter '@{paramName}' specified but only {parameters.Length} parameters supplied (in '{sql}')");
                    }

                    paramValue = parameters[paramIndex];
                }
                else
                {
                    // 处理命名参数 (@Name, @Id...)
                    bool found = false;
                    paramValue = null;

                    foreach (var param in parameters)
                    {
                        // 处理字典类型参数
                        if (param is IDictionary dictionary)
                        {
                            if (dictionary.Contains(paramName))
                            {
                                paramValue = dictionary[paramName];
                                found = true;
                                break;
                            }
                        }

                        // 处理对象属性
                        var property = param.GetType().GetProperty(paramName);
                        if (property != null)
                        {
                            paramValue = property.GetValue(param, null);
                            found = true;
                            break;
                        }
                    }

                    if (!found)
                    {
                        throw new ArgumentException(
                            $"Parameter '@{paramName}' specified but none of the passed arguments have a property with this name (in '{sql}')");
                    }
                }

                // 处理集合类型参数
                if (IsEnumerableType(paramValue))
                {
                    string result = ProcessComplexParameter(paramValue, parameterCollection);
                    parameterCache[paramName] = parameterCollection.Count - 1;
                    return result;
                }
                else
                {
                    int index = parameterCollection.Count;
                    parameterCollection.Add(paramValue);
                    parameterCache[paramName] = index;
                    return GetParameterName(index);
                }
            });
        }

        /// <summary>
        /// 获取参数名称
        /// </summary>
        /// <param name="index">参数索引</param>
        /// <returns>参数名称</returns>
        public string GetParameterName(int index)
        {
            return $"{ParameterPrefix}{index}";
        }

        /// <summary>
        /// 处理复杂类型参数
        /// </summary>
        /// <param name="value">参数值</param>
        /// <param name="parameterCollection">参数集合</param>
        /// <returns>处理后的参数表达式</returns>
        public string ProcessComplexParameter(object value, ICollection<object> parameterCollection)
        {
            if (value == null)
            {
                parameterCollection.Add(null);
                return GetParameterName(parameterCollection.Count - 1);
            }

            // 处理集合类型
            if (IsEnumerableType(value))
            {
                var enumerable = value as IEnumerable;
                var sb = new StringBuilder();
                bool isFirst = true;

                foreach (var item in enumerable)
                {
                    if (!isFirst)
                    {
                        sb.Append(",");
                    }

                    // 检查是否已存在相同的参数值
                    int existingIndex = -1;
                    int index = 0;

                    foreach (var existingParam in parameterCollection)
                    {
                        if (Equals(existingParam, item))
                        {
                            existingIndex = index;
                            break;
                        }
                        index++;
                    }

                    if (existingIndex >= 0)
                    {
                        sb.Append(GetParameterName(existingIndex));
                    }
                    else
                    {
                        parameterCollection.Add(item);
                        sb.Append(GetParameterName(parameterCollection.Count - 1));
                    }

                    isFirst = false;
                }

                // 处理空集合的情况
                if (isFirst)
                {
                    // 对于空集合，添加一个NULL参数，避免SQL语法错误
                    parameterCollection.Add(DBNull.Value);
                    return GetParameterName(parameterCollection.Count - 1);
                }

                return sb.ToString();
            }

            // 非集合类型，直接添加
            parameterCollection.Add(value);
            return GetParameterName(parameterCollection.Count - 1);
        }

        /// <summary>
        /// 判断是否为可枚举类型（集合类型）
        /// </summary>
        /// <param name="value">要判断的值</param>
        /// <returns>是否为可枚举类型</returns>
        private bool IsEnumerableType(object value)
        {
            if (value == null || value is string)
                return false;

            return value is IEnumerable;
        }

        /// <summary>
        /// 处理对象参数，提取属性名和值
        /// </summary>
        /// <param name="parameters">参数对象</param>
        /// <returns>参数字典</returns>
        public Dictionary<string, object> ProcessParameters(object parameters)
        {
            var result = new Dictionary<string, object>();

            if (parameters == null)
                return result;

            // 处理字典类型
            if (parameters is IDictionary<string, object> dict)
            {
                foreach (var pair in dict)
                {
                    string paramName = pair.Key;
                    if (!paramName.StartsWith("@"))
                        paramName = "@" + paramName;

                    result[paramName] = pair.Value;
                }
                return result;
            }

            // 处理普通对象，提取属性
            var properties = parameters.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var prop in properties)
            {
                if (prop.CanRead)
                {
                    string paramName = "@" + prop.Name;
                    result[paramName] = prop.GetValue(parameters, null);
                }
            }

            return result;
        }
    }
}
