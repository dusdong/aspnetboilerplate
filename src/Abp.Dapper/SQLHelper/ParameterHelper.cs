﻿using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace Abp.SQLHelper
{
    /// <summary>
    /// 参数处理帮助类，用于处理SQL查询中的参数
    /// </summary>
    public class ParameterHelper
    {
        /// <summary>
        /// 用于处理来自对象属性的命名参数的正则表达式
        /// </summary>
        public static Regex rxParamsPrefix = new Regex(@"(?<!@)@\w+", RegexOptions.Compiled);

        /// <summary>
        /// 处理SQL语句中的参数，将命名参数替换为位置参数
        /// </summary>
        /// <param name="_sql">原始SQL语句</param>
        /// <param name="args_src">源参数数组</param>
        /// <param name="args_dest">目标参数列表</param>
        /// <returns>处理后的SQL语句</returns>
        public static string ProcessParams(string _sql, object[] args_src, List<object> args_dest)
        {
            var parameters = new Dictionary<string, int>();
            return rxParamsPrefix.Replace(_sql, m =>
            {
                string param = m.Value.Substring(1);

                if (parameters.ContainsKey(param))
                {
                    return "@" + parameters[param];
                }

                parameters[param] = args_dest.Count;

                object arg_val;

                int paramIndex;
                if (Int32.TryParse(param, out paramIndex))
                {
                    // 数字参数
                    if (paramIndex < 0 || paramIndex >= args_src.Length)
                        throw new ArgumentOutOfRangeException(String.Format("Parameter '@{0}' specified but only {1} parameters supplied (in `{2}`)", paramIndex, args_src.Length, _sql));
                    arg_val = args_src[paramIndex];
                }
                else
                {
                    // 在参数中查找具有此名称的属性
                    bool found = false;
                    arg_val = null;
                    foreach (var o in args_src)
                    {
                        var dict = o as IDictionary;
                        if (dict != null)
                        {
                            Type[] arguments = dict.GetType().GetGenericArguments();

                            if (arguments[0] == typeof(string))
                            {
                                var val = dict[param];
                                if (val != null)
                                {
                                    found = true;
                                    arg_val = val;
                                    break;
                                }
                            }
                        }

                        var pi = o.GetType().GetProperty(param);
                        if (pi != null)
                        {
                            arg_val = pi.GetValue(o, null);
                            found = true;
                            break;
                        }
                    }

                    if (!found)
                        throw new ArgumentException(String.Format("Parameter '@{0}' specified but none of the passed arguments have a property with this name (in '{1}')", param, _sql));
                }

                // 将集合展开为参数列表
                if ((arg_val as System.Collections.IEnumerable) != null &&
                    (arg_val as string) == null &&
                    (arg_val as byte[]) == null)
                {
                    var sb = new StringBuilder();
                    foreach (var i in arg_val as System.Collections.IEnumerable)
                    {
                        var indexOfExistingValue = args_dest.IndexOf(i);
                        if (indexOfExistingValue >= 0)
                        {
                            sb.Append((sb.Length == 0 ? "@arg" : ",@arg") + indexOfExistingValue);
                        }
                        else
                        {
                            sb.Append((sb.Length == 0 ? "@arg" : ",@arg") + args_dest.Count);
                            args_dest.Add(i);
                        }
                    }
                    if (sb.Length == 0)
                    {
                        Type type = typeof(string);
                        var t = arg_val.GetType();
                        if (t.IsArray)
                            type = t.GetElementType();
                        else if (t.IsOrHasGenericInterfaceTypeOf(typeof(IEnumerable<>)))
                            type = t.GetGenericArguments().First();

                        sb.AppendFormat($"select @arg{args_dest.Count} /*poco_dual*/ where 1 = 0");
                        args_dest.Add(GetDefault(type));
                    }
                    return sb.ToString();
                }
                else
                {
                    args_dest.Add(arg_val);
                    return "@arg" + (args_dest.Count - 1).ToString();
                }
            });
        }

        /// <summary>
        /// 获取指定类型的默认值
        /// </summary>
        /// <param name="type">类型</param>
        /// <returns>类型的默认值</returns>
        public static object GetDefault(Type type)
        {
            if (type.GetTypeInfo().IsValueType)
            {
                return Activator.CreateInstance(type);
            }
            return null;
        }
    }
}
