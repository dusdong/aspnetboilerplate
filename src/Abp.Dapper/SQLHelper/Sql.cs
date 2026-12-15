using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Dapper;
using Abp.Extensions;

namespace Abp.SQLHelper
{
    /// <summary>
    /// SQL 类
    /// </summary>
    public class Sql
    {
        public string Columns { get; set; }

        public int Top { get; set; }

        public Sql()
        {
        }

        public Sql(string sql, params object[] args)
        {
            _sql = sql;
            _args = args;
        }

        /// <summary>
        /// 重载+运算符，用于连接两个Sql对象
        /// </summary>
        /// <param name="lhs">左侧Sql对象</param>
        /// <param name="rhs">右侧Sql对象</param>
        /// <returns>连接后的新Sql对象</returns>
        public static Sql operator +(Sql lhs, Sql rhs)
        {
            var result = new Sql();
            return result.Append(lhs).Append(rhs);
        }


        public static Sql Builder
        {
            get { return new Sql(); }
        }

        string _sql;
        string _sqlFinal;
        Sql _obj;
        object[] _args;
        object[] _argsFinal;
        string countField;

        /// <summary>
        /// 总数查询字段
        /// </summary>
        public string CountField
        {
            get { return countField; }
        }


        public Sql SetCountField(string field)
        {
            this.countField = field;
            return this;
        }


        private void Build()
        {
            // 是否已经构建完成？
            if (_sqlFinal != null)
                return;

            // 构建SQL
            var sb = new StringBuilder();
            var args = new List<object>();
            Build(sb, args, null);
            _sqlFinal = sb.ToString();
            _argsFinal = args.ToArray();
        }


        private void Build(
            StringBuilder sb,
            List<object> args,
            Sql lhs)
        {
            if (!String.IsNullOrEmpty(_sql))
            {
                // 将SQL添加到字符串中
                if (sb.Length > 0)
                {
                    sb.Append("\n");
                }

                var sql = ProcessParams(_sql, _args, args);

                if (Is(lhs, "WHERE ") && Is(this, "WHERE "))
                    sql = "AND " + sql.Substring(6);
                if (Is(lhs, "ORDER BY ") && Is(this, "ORDER BY "))
                    sql = ", " + sql.Substring(9);

                sb.Append(sql);
            }

            // 现在处理右侧对象
            if (_obj != null)
                _obj.Build(sb, args, this);
        }


        static Regex rxParams = new Regex(@"(?<!@)@\w+", RegexOptions.Compiled);

        private string ProcessParams(
            string _sql,
            object[] args_src,
            List<object> args_dest)
        {
            return rxParams.Replace(_sql, m =>
                {
                    string param = m.Value.Replace("arg", "").Substring(1);

                    object arg_val;
                    int paramIndex;
                    if (int.TryParse(param, out paramIndex))
                    {
                        // 数字参数
                        if (paramIndex < 0 || paramIndex >= args_src.Length)
                            throw new ArgumentOutOfRangeException(string.Format("Parameter '@{0}' specified but only {1} parameters supplied (in `{2}`)", paramIndex, args_src.Length, _sql));
                        arg_val = args_src[paramIndex];
                    }
                    else
                    {
                        // 在参数中查找具有此名称的属性
                        bool found = false;
                        arg_val = null;
                        foreach (var o in args_src)
                        {
                            var pi = o.GetType().GetProperty(param);
                            if (pi != null)
                            {
                                arg_val = pi.GetValue(o, null);
                                found = true;
                                break;
                            }
                        }

                        if (!found)
                            throw new ArgumentException(string.Format("Parameter '@{0}' specified but none of the passed arguments have a property with this name (in '{1}')", param, _sql));
                    }

                    // 将集合展开为参数列表
                    if ((arg_val as System.Collections.IEnumerable) != null &&
                        (arg_val as string) == null &&
                        (arg_val as byte[]) == null)
                    {
                        var sb = new StringBuilder();
                        foreach (var i in arg_val as System.Collections.IEnumerable)
                        {
                            sb.Append((sb.Length == 0 ? "@arg" : ",@arg") + args_dest.Count.ToString());
                            args_dest.Add(i);
                        }

                        return sb.ToString();
                    }
                    else
                    {
                        args_dest.Add(arg_val);
                        return "@arg" + (args_dest.Count - 1).ToString();
                    }
                }
            );
        }


        public string SQL
        {
            get
            {
                Build();
                return _sqlFinal;
            }
        }

        public object[] Arguments
        {
            get
            {
                Build();
                return _argsFinal;
            }
        }


        public Sql Append(Sql sql)
        {
            if (_obj != null)
                _obj.Append(sql);
            else
                _obj = sql;

            return this;
        }

        public Sql Append(string sql, params object[] args)
        {
            return Append(new Sql(sql, args));
        }

        static bool Is(Sql sql, string sqltype)
        {
            return sql != null && sql._sql != null && sql._sql.StartsWith(sqltype, StringComparison.InvariantCultureIgnoreCase);
        }

        public Sql Where(string sql, params object[] args)
        {
            return Append(new Sql("WHERE (" + sql + ")", args));
        }

        public Sql OrderBy(params object[] columns)
        {
            return Append(new Sql("ORDER BY " + String.Join(", ", (from x in columns select x.ToString()).ToArray())));
        }

        public Sql Select(params object[] columns)
        {
            return Append(new Sql("SELECT " + String.Join(", ", (from x in columns select x.ToString()).ToArray())));
        }

        public Sql From(params object[] tables)
        {
            return Append(new Sql("FROM " + String.Join(", ", (from x in tables select x.ToString()).ToArray())));
        }

        public Sql GroupBy(params object[] columns)
        {
            return Append(new Sql("GROUP BY " + String.Join(", ", (from x in columns select x.ToString()).ToArray())));
        }

        private SqlJoinClause Join(string JoinType, string table)
        {
            return new SqlJoinClause(Append(new Sql(JoinType + table)));
        }

        public SqlJoinClause InnerJoin(string table)
        {
            return Join("INNER JOIN ", table);
        }

        public SqlJoinClause LeftJoin(string table)
        {
            return Join("LEFT JOIN ", table);
        }

        public class SqlJoinClause
        {
            private readonly Sql _sql;

            public SqlJoinClause(Sql sql)
            {
                _sql = sql;
            }

            public Sql On(string onClause, params object[] args)
            {
                return _sql.Append("ON " + onClause, args);
            }
        }

        #region 扩展

        private readonly Regex _rxSelect = new Regex(@"\A\s*(SELECT|EXECUTE|CALL|EXEC)\s", RegexOptions.Compiled | RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Multiline);
        private readonly Regex _rxUpdate = new Regex(@"\A\s*(UPDATE|EXECUTE|CALL|EXEC)\s", RegexOptions.Compiled | RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Multiline);
        private readonly Regex _rxDelete = new Regex(@"\A\s*(DELETE|EXECUTE|CALL|EXEC)\s", RegexOptions.Compiled | RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Multiline);
        private readonly Regex _rxFrom = new Regex(@"\A\s*FROM\s", RegexOptions.Compiled | RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Multiline);

        /// <summary>
        /// 取得 Select 语句
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <returns>构建的SQL查询语句</returns>
        public string GetSql<T>() where T : class
        {
            var sql = SQL;
            var select = "";

            if (sql.StartsWith(";"))
                return sql.Substring(1);

                //如果不是以特定的语句开头
            if (!_rxSelect.IsMatch(sql))
            {
                var tableName = DapperExtensions.DapperExtensions.GetTableName<T>();

                if (Columns.IsNullOrEmpty())
                    select = Top > 0 ? string.Format("select top {0} *", Top) : "select *";
                else
                    select = Top > 0 ? String.Format("select top {0} {1}", Top, Columns) : String.Format("select {0}", Columns);

                if (!_rxFrom.IsMatch(sql))
                    sql = String.Format("{0} FROM {1} {2}", select, tableName, sql);
                else
                    sql = String.Format("{0} {1}", select, sql);
            }

            return sql;
        }

        /// <summary>
        /// 取得Count语句
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="tableName">表名</param>
        /// <param name="countBy">计数字段</param>
        /// <returns>构建的计数SQL语句</returns>
        public string GetCountSql<T>(string tableName, string countBy) where T : class
        {
            var sql = SQL;

            if (sql.StartsWith(";")) return sql.Substring(1);

                //如果不是以特定的语句开头
            if (!_rxSelect.IsMatch(sql))
            {
                if (tableName.IsNullOrEmpty()) tableName = DapperExtensions.DapperExtensions.GetTableName<T>();

                if (!_rxFrom.IsMatch(sql))
                    sql = String.Format("SELECT count({0}) FROM {1} {2}", countBy, tableName, sql);
                else
                    sql = String.Format("SELECT count({0}) {1}", countBy, sql);
            }

            return sql;
        }

        /// <summary>
        /// 取得Group By 的 Count语句，通过嵌套查询
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <returns>构建的分组计数SQL语句</returns>
        public string GetCountSqlForGroup(string tableName)
        {
            var sql = SQL;

            if (sql.StartsWith(";"))
                return sql.Substring(1);

            sql = String.Format("SELECT COUNT(1) FROM (SELECT 1 AS count FROM {0} {1}) [_proj]", tableName, sql);

            return sql;
        }

        /// <summary>
        /// 取得Sum语句
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="tableName">表名</param>
        /// <param name="sumBy">求和字段</param>
        /// <returns>构建的求和SQL语句</returns>
        public string GetSumSql<T>(string tableName, string sumBy) where T : class
        {
            var sql = SQL;

            if (sql.StartsWith(";"))
                return sql.Substring(1);

            //如果不是以特定的语句开头
            if (!_rxSelect.IsMatch(sql))
            {
                if (tableName.IsNullOrEmpty()) tableName = DapperExtensions.DapperExtensions.GetTableName<T>();

                if (!_rxFrom.IsMatch(sql))
                    sql = String.Format("SELECT sum({0}) FROM {1} {2}", sumBy, tableName, sql);
                else
                    sql = String.Format("SELECT sum({0}) {1}", sumBy, sql);
            }

            return sql;
        }

        /// <summary>
        /// 取得Max语句
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="maxBy">最大值字段</param>
        /// <returns>构建的最大值SQL语句</returns>
        public string GetMaxSql<T>(string maxBy) where T : class
        {
            var sql = SQL;

            if (sql.StartsWith(";"))
                return sql.Substring(1);

            //如果不是以特定的语句开头
            if (!_rxSelect.IsMatch(sql))
            {
                var tableName = DapperExtensions.DapperExtensions.GetTableName<T>();

                if (!_rxFrom.IsMatch(sql))
                    sql = String.Format("SELECT max({0}) FROM {1} {2}", maxBy, tableName, sql);
                else
                    sql = String.Format("SELECT max({0}) {1}", maxBy, sql);
            }

            return sql;
        }

        /// <summary>
        /// 取得Min语句
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="minBy">最小值字段</param>
        /// <returns>构建的最小值SQL语句</returns>
        public string GetMinSql<T>(string minBy) where T : class
        {
            var sql = SQL;

            if (sql.StartsWith(";"))
                return sql.Substring(1);

            //如果不是以特定的语句开头
            if (!_rxSelect.IsMatch(sql))
            {
                var tableName = DapperExtensions.DapperExtensions.GetTableName<T>();

                if (!_rxFrom.IsMatch(sql))
                    sql = String.Format("SELECT min({0}) FROM {1} {2}", minBy, tableName, sql);
                else
                    sql = String.Format("SELECT min({0}) {1}", minBy, sql);
            }

            return sql;
        }

        /// <summary>
        /// 取得 Update 语句
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <returns>构建的更新SQL语句</returns>
        public string GetUpdateSql<T>() where T : class
        {
            var sql = SQL;

            if (sql.StartsWith(";"))
                return sql.Substring(1);

            //如果不是以特定的语句开头
            if (!_rxUpdate.IsMatch(sql))
            {
                var tableName = DapperExtensions.DapperExtensions.GetTableName<T>();

                sql = String.Format("UPDATE {0} {1}", tableName, sql);
            }

            return sql;
        }

        /// <summary>
        /// 取得 DELETE 语句
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <returns>构建的删除SQL语句</returns>
        public string GetDeleteSql<T>() where T : class
        {
            var sql = SQL;

            if (sql.StartsWith(";"))
                return sql.Substring(1);

            //如果不是以特定的语句开头
            if (!_rxSelect.IsMatch(sql))
            {
                var tableName = DapperExtensions.DapperExtensions.GetTableName<T>();

                if (!_rxFrom.IsMatch(sql))
                    sql = String.Format("DELETE FROM {0} {1}", tableName, sql);
                else
                    sql = String.Format("DELETE {0}", sql);
            }

            return sql;
        }

        /// <summary>
        /// 将 Arguments 转换为 参数注入
        /// </summary>
        /// <returns>动态参数对象</returns>
        public DynamicParameters GetParams()
        {
            var parm = new DynamicParameters();
            for (var i = 0; i < Arguments.Length; i++)
            {
                parm.Add("arg" + i, Arguments[i]);
            }

            return parm;
        }

        public IDictionary<string, object> GetDictionary()
        {
            var dictionary = new Dictionary<string, object>();
            for (var i = 0; i < Arguments.Length; i++)
            {
                dictionary.Add("arg" + i, Arguments[i]);
            }

            return dictionary;
        }

        public Sql AppendLike(string[] colNames, string keywords)
        {
            var cond = colNames.BuildLikeCode(keywords);

            return Append("where (" + cond + ")");
        }

        public Sql AppendIn(string and, string colName, IEnumerable<int> values)
        {
            var value = values.ToInString();

            return Append(and + " (" + colName + " in " + value + ")");
        }

        public Sql AppendIn(string and, string colName, IEnumerable<long> values)
        {
            var value = values.ToInString();

            return Append(and + " (" + colName + " in " + value + ")");
        }

        public Sql AppendIn(string colName, IEnumerable<int> values)
        {
            return AppendIn("where", colName, values);
        }

        public Sql AppendIn(string colName, IEnumerable<long> values)
        {
            return AppendIn("where", colName, values);
        }

        public Sql AppendIn(string and, string colName, IEnumerable<string> values)
        {
            var value = values.ToInString();

            return Append(and + " (" + colName + " in " + value + ")");
        }

        public Sql AppendIn(string colName, IEnumerable<string> values)
        {
            return AppendIn("where", colName, values);
        }

        public Sql AppendIn(string and, string colName, IEnumerable<Guid> values)
        {
            var value = values.ToInString();

            return Append(and + " (" + colName + " in " + value + ")");
        }

        public Sql AppendIn(string colName, IEnumerable<Guid> values)
        {
            return AppendIn("where", colName, values);
        }

        public Sql AppendNotIn(string and, string colName, IEnumerable<Guid> values)
        {
            var value = values.ToInString();

            return Append(and + " (" + colName + " not in " + value + ")");
        }

        public Sql AppendNotIn(string colName, IEnumerable<Guid> values)
        {
            return AppendNotIn("where", colName, values);
        }

        public Sql AppendNotIn(string and, string colName, IEnumerable<string> values)
        {
            var value = values.ToInString();

            return Append(and + " (" + colName + " not in " + value + ")");
        }

        public Sql AppendNotIn(string colName, IEnumerable<string> values)
        {
            return AppendNotIn("where", colName, values);
        }

        public Sql AppendNotIn(string and, string colName, IEnumerable<long> values)
        {
            var value = values.ToInString();

            return Append(and + " (" + colName + " not in " + value + ")");
        }

        public Sql AppendNotIn(string colName, IEnumerable<long> values)
        {
            return AppendNotIn("where", colName, values);
        }

        #endregion
    }
}
