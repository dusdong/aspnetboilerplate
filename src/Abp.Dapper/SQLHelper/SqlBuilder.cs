using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Abp.SQLHelper
{
    /// <summary>
    /// SQL构建器类，用于动态构建复杂的SQL语句
    /// </summary>
    public class SqlBuilder
    {
        Dictionary<string, Clauses> data = new Dictionary<string, Clauses>();
        int seq;

        /// <summary>
        /// 子句类，表示SQL的一个片段
        /// </summary>
        class Clause
        {
            public string Sql { get; set; }
            public string ResolvedSql { get; set; }
            public List<object> Parameters { get; set; }
        }

        /// <summary>
        /// 子句集合类，管理多个相关的SQL子句
        /// </summary>
        class Clauses : List<Clause>
        {
            string joiner;
            string prefix;
            string postfix;

            public Clauses(string joiner, string prefix, string postfix)
            {
                this.joiner = joiner;
                this.prefix = prefix;
                this.postfix = postfix;
            }

            /// <summary>
            /// 解析子句集合，将所有子句合并为一个完整的SQL片段
            /// </summary>
            /// <param name="finalParams">最终参数列表</param>
            /// <returns>合并后的SQL片段</returns>
            public string ResolveClauses(List<object> finalParams)
            {
                foreach (var item in this)
                {
                    item.ResolvedSql = ParameterHelper.ProcessParams(item.Sql, item.Parameters.ToArray(), finalParams);
                }
                return prefix + string.Join(joiner, this.Select(c => c.ResolvedSql).ToArray()) + postfix;
            }
        }

        /// <summary>
        /// SQL模板类，表示一个带有占位符的SQL模板
        /// </summary>
        public class Template
        {
            /// <summary>
            /// 获取或设置是否需要替换所有标记
            /// </summary>
            public bool TokenReplacementRequired { get; set; }

            readonly string sql;
            readonly SqlBuilder builder;
            private List<object> finalParams = new List<object>();
            int dataSeq;

            public Template(SqlBuilder builder, string sql, params object[] parameters)
            {
                this.sql = ParameterHelper.ProcessParams(sql, parameters, finalParams);
                this.builder = builder;
            }

            static Regex regex = new Regex(@"(\/\*\*.+\*\*\/)", RegexOptions.Compiled | RegexOptions.Multiline);

            /// <summary>
            /// 解析SQL模板，替换其中的所有标记
            /// </summary>
            void ResolveSql()
            {
                if (dataSeq != builder.seq)
                {
                    rawSql = sql;
                    foreach (var pair in builder.data)
                    {
                        rawSql = rawSql.Replace("/**" + pair.Key + "**/", pair.Value.ResolveClauses(finalParams));
                    }
                    ReplaceDefaults();

                    dataSeq = builder.seq;
                }

                if (builder.seq == 0)
                {
                    rawSql = sql;
                    ReplaceDefaults();
                }
            }

            /// <summary>
            /// 替换默认标记
            /// </summary>
            private void ReplaceDefaults()
            {
                if (TokenReplacementRequired)
                {
                    foreach (var pair in builder.defaultsIfEmpty)
                    {
                        var fullToken = GetFullTokenRegexPattern(pair.Key);
                        if (Regex.IsMatch(rawSql, fullToken))
                        {
                            throw new Exception(string.Format("Token '{0}' not used. All tokens must be replaced if TokenReplacementRequired switched on.", fullToken));
                        }
                    }
                }

                // ??I????
                foreach (var pair in builder.defaultsIfEmpty)
                {
                    rawSql = rawSql.Replace("/**" + pair.Key + "**/", pair.Value);
                }
            }

            /// <summary>
            /// 获取完整的标记正则表达式模式
            /// </summary>
            /// <param name="key">标记键名</param>
            /// <returns>正则表达式模式</returns>
            private static string GetFullTokenRegexPattern(string key)
            {
                return key;
            }

            string rawSql;

            /// <summary>
            /// 获取原始SQL语句
            /// </summary>
            public string RawSql { get { ResolveSql(); return rawSql; } }

            /// <summary>
            /// 获取参数数组
            /// </summary>
            public object[] Parameters { get { ResolveSql(); return finalParams.ToArray(); } }
        }

        /// <summary>
        /// 初始化SQL构建器
        /// </summary>
        public SqlBuilder()
        {
        }

        /// <summary>
        /// 使用默认替换规则初始化SQL构建器
        /// </summary>
        /// <param name="defaultOverrides">标记替换字典。值为null表示该标记将不会被替换。</param>
        /// <example>
        /// { "where", "1=1" }
        /// { "where(name)", "1!=1" }
        /// </example>
        public SqlBuilder(Dictionary<string, string> defaultOverrides)
        {
            // 清除默认的替换值
            defaultsIfEmpty.Clear();

            // 添加自定义的默认替换值
            foreach (var pair in defaultOverrides)
            {
                // 将自定义默认值添加到 defaultsIfEmpty 列表中
                defaultsIfEmpty.Add(new KeyValuePair<string, string>(pair.Key, pair.Value));

                // 同时添加到 data 字典中，这样在 Template.ResolveSql() 中就能正确替换标记
                data[pair.Key] = new Clauses("", "", "");
                data[pair.Key].Add(new Clause { Sql = pair.Value, Parameters = new List<object>() });
            }
        }

        /// <summary>
        /// 添加SQL模板
        /// </summary>
        /// <param name="sql">带有标记的SQL模板字符串</param>
        /// <param name="parameters">参数数组</param>
        /// <returns>创建的模板对象</returns>
        public Template AddTemplate(string sql, params object[] parameters)
        {
            return new Template(this, sql, parameters);
        }

        /// <summary>
        /// 添加SQL子句
        /// </summary>
        /// <param name="name">子句名称</param>
        /// <param name="sql">子句SQL</param>
        /// <param name="parameters">参数数组</param>
        /// <param name="joiner">连接符</param>
        /// <param name="prefix">前缀</param>
        /// <param name="postfix">后缀</param>
        public void AddClause(string name, string sql, object[] parameters, string joiner, string prefix, string postfix)
        {
            Clauses clauses;
            if (!data.TryGetValue(name, out clauses))
            {
                clauses = new Clauses(joiner, prefix, postfix);
                data[name] = clauses;
            }
            clauses.Add(new Clause { Sql = sql, Parameters = new List<object>(parameters) });
            seq++;
        }

        readonly List<KeyValuePair<string, string>> defaultsIfEmpty = new List<KeyValuePair<string, string>>()
        {
            new KeyValuePair<string, string>(@"where\([\w]+\)", "1=1"),
            new KeyValuePair<string, string>("where", "1=1"),
            new KeyValuePair<string, string>("select", "1")
        };

        /// <summary>
        /// 替换选择列。使用 /**select**/ 标记
        /// </summary>
        public SqlBuilder Select(params string[] columns)
        {
            AddClause("select", string.Join(", ", columns), new object[] { }, ", ", "", "");
            return this;
        }

        /// <summary>
        /// 添加内连接。使用 /**join**/ 标记
        /// </summary>
        public SqlBuilder Join(string sql, params object[] parameters)
        {
            AddClause("join", sql, parameters, " ", "INNER JOIN ", "");
            return this;
        }

        /// <summary>
        /// 添加左连接。使用 /**leftjoin**/ 标记
        /// </summary>
        public SqlBuilder LeftJoin(string sql, params object[] parameters)
        {
            AddClause("leftjoin", sql, parameters, " ", "LEFT JOIN ", "");
            return this;
        }

        /// <summary>
        /// 添加过滤条件。仍需要指定Where关键字。使用 /**where**/ 标记
        /// </summary>
        public SqlBuilder Where(string sql, params object[] parameters)
        {
            AddClause("where", "(" + sql + ")", parameters, " AND ", "WHERE ", "");
            return this;
        }

        /// <summary>
        /// 添加命名过滤条件。仍需要指定Where关键字。使用 /**where(name)**/ 标记
        /// </summary>
        public SqlBuilder WhereNamed(string name, string sql, params object[] parameters)
        {
            AddClause("where(" + name + ")", "(" + sql + ")", parameters, " AND ", "WHERE ", "");
            return this;
        }

        /// <summary>
        /// 添加排序子句。使用 /**orderby**/ 标记
        /// </summary>
        public SqlBuilder OrderBy(params string[] columns)
        {
            AddClause("orderby", string.Join(", ", columns), new object[] { }, ", ", "ORDER BY ", "");
            return this;
        }

        /// <summary>
        /// 在排序子句中添加列。使用 /**orderbycols**/ 标记
        /// </summary>
        public SqlBuilder OrderByCols(params string[] columns)
        {
            AddClause("orderbycols", string.Join(", ", columns), new object[] { }, ", ", "", "");
            return this;
        }

        /// <summary>
        /// 添加分组子句。使用 /**groupby**/ 标记
        /// </summary>
        public SqlBuilder GroupBy(string sql, params object[] parameters)
        {
            AddClause("groupby", sql, parameters, ", ", "GROUP BY ", "");
            return this;
        }

        /// <summary>
        /// 添加Having子句。使用 /**having**/ 标记
        /// </summary>
        public SqlBuilder Having(string sql, params object[] parameters)
        {
            AddClause("having", sql, parameters, " AND ", "HAVING ", "");
            return this;
        }
    }
}
