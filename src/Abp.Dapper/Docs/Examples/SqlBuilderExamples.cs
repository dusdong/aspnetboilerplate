using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Abp.SQLHelper;
using Abp.SQLHelper.Analysis;
using Abp.SQLHelper.Dialects;
using Abp.SQLHelper.Monitoring;
using Castle.Core.Logging;
using Dapper;

namespace Abp.Dapper.Examples
{
    /// <summary>
    /// SqlBuilder使用示例
    /// </summary>
    public class SqlBuilderExamples
    {
        private readonly IDbConnection _connection;
        private readonly ISqlExecutionMonitor _monitor;
        private readonly ISqlExecutionPlanAnalyzer _analyzer;
        private readonly ILogger _logger;

        public SqlBuilderExamples(
            IDbConnection connection,
            ISqlExecutionMonitor monitor,
            ISqlExecutionPlanAnalyzer analyzer,
            ILogger logger)
        {
            _connection = connection;
            _monitor = monitor;
            _analyzer = analyzer;
            _logger = logger;
        }

        #region 基本查询示例

        /// <summary>
        /// 基本查询示例
        /// </summary>
        public void BasicQueryExample()
        {
            // 使用基本的Sql类
            var sql = new Sql()
                .Append("SELECT Id, Name, Email")
                .Append("FROM Users")
                .Append("WHERE IsActive = @0", true)
                .Append("ORDER BY Name");

            // 执行查询
            var users = _connection.Query<User>(sql.SQL, sql.Arguments);

            // 输出结果
            foreach (var user in users)
            {
                _logger.Info($"User: {user.Id}, {user.Name}, {user.Email}");
            }
        }

        /// <summary>
        /// 使用SqlExtended类的示例
        /// </summary>
        public void SqlExtendedExample()
        {
            // 使用SqlExtended类
            var sql = new SqlExtended()
                .Select("Id", "Name", "Email")
                .From("Users")
                .Where("IsActive = @0", true)
                .OrderBy("Name");

            // 执行查询
            var users = _connection.Query<User>(sql.SQL, sql.Arguments);

            // 输出结果
            foreach (var user in users)
            {
                _logger.Info($"User: {user.Id}, {user.Name}, {user.Email}");
            }
        }

        // /// <summary>
        // /// JOIN查询示例
        // /// </summary>
        // public void JoinQueryExample()
        // {
        //     // 使用JOIN
        //     var sql = new SqlExtended()
        //         .Select("u.Id", "u.Name", "u.Email", "r.Name AS RoleName")
        //         .From("Users u")
        //         .Join("UserRoles ur ON u.Id = ur.UserId")
        //         .Join("Roles r ON ur.RoleId = r.Id")
        //         .Where("u.IsActive = @0", true)
        //         .OrderBy("u.Name");
        //
        //     // 执行查询
        //     var users = _connection.Query<UserWithRole>(sql.SQL, sql.Arguments);
        //
        //     // 输出结果
        //     foreach (var user in users)
        //     {
        //         _logger.Info($"User: {user.Id}, {user.Name}, {user.Email}, Role: {user.RoleName}");
        //     }
        // }

        /// <summary>
        /// 分页查询示例
        /// </summary>
        public void PaginationExample()
        {
            // 页码和每页记录数
            int page = 2;
            int pageSize = 10;

            // 使用分页
            var sql = new SqlExtended()
                .Select("Id", "Name", "Email")
                .From("Users")
                .Where("IsActive = @0", true)
                .OrderBy("Name")
                .Page(page, pageSize);

            // 执行查询
            var users = _connection.Query<User>(sql.SQL, sql.Arguments);

            // 输出结果
            _logger.Info($"Page {page}, Size {pageSize}, Count: {users.Count()}");
            foreach (var user in users)
            {
                _logger.Info($"User: {user.Id}, {user.Name}, {user.Email}");
            }
        }

        #endregion

        #region 方言示例

        /// <summary>
        /// SQL方言示例
        /// </summary>
        public void DialectExample()
        {
            // 使用MySQL方言
            var sql = new SqlExtended("MySQL")
                .Select("Id", "Name", "Email")
                .From("Users")
                .Where("IsActive = @0", true)
                .OrderBy("Name")
                .Page(2, 10);

            _logger.Info($"MySQL分页SQL: {sql.SQL}");

            // 使用SQL Server方言
            sql = new SqlExtended("SqlServer")
                .Select("Id", "Name", "Email")
                .From("Users")
                .Where("IsActive = @0", true)
                .OrderBy("Name")
                .Page(2, 10);

            _logger.Info($"SQL Server分页SQL: {sql.SQL}");

            // 使用PostgreSQL方言
            sql = new SqlExtended("PostgreSQL")
                .Select("Id", "Name", "Email")
                .From("Users")
                .Where("IsActive = @0", true)
                .OrderBy("Name")
                .Page(2, 10);

            _logger.Info($"PostgreSQL分页SQL: {sql.SQL}");
        }

        /// <summary>
        /// 方言特定功能示例
        /// </summary>
        public void DialectSpecificFeaturesExample()
        {
            // 获取SQL Server方言
            var sqlServerDialect = SqlDialectFactory.GetDialect("SqlServer");

            // 获取表名
            var tableName = sqlServerDialect.GetTableName("dbo", "Users", "u");
            _logger.Info($"SQL Server表名: {tableName}");

            // 获取列名
            var columnName = sqlServerDialect.GetColumnName("u", "UserName", "name");
            _logger.Info($"SQL Server列名: {columnName}");

            // 获取MySQL方言
            var mySqlDialect = SqlDialectFactory.GetDialect("MySQL");

            // 获取表名
            tableName = mySqlDialect.GetTableName("db", "Users", "u");
            _logger.Info($"MySQL表名: {tableName}");

            // 获取列名
            columnName = mySqlDialect.GetColumnName("u", "UserName", "name");
            _logger.Info($"MySQL列名: {columnName}");
        }

        #endregion

        #region 批量操作示例

        /// <summary>
        /// 批量插入示例
        /// </summary>
        public void BatchInsertExample()
        {
            // 准备数据
            var users = new List<User>
            {
                new User { Name = "John", Email = "john@example.com", IsActive = true },
                new User { Name = "Jane", Email = "jane@example.com", IsActive = true },
                new User { Name = "Bob", Email = "bob@example.com", IsActive = false }
            };

            // 创建批量插入SQL
            var sql = new SqlExtended()
                .BatchInsert<User>("Users", new[] { "Name", "Email", "IsActive" }, users.Count);

            // 执行批量插入
            int rowsAffected = _connection.Execute(sql.SQL, users);

            _logger.Info($"批量插入影响行数: {rowsAffected}");
        }

        /// <summary>
        /// 批量更新示例
        /// </summary>
        public void BatchUpdateExample()
        {
            // 准备数据
            var users = new List<User>
            {
                new User { Id = 1, Name = "John Updated", Email = "john@example.com", IsActive = true },
                new User { Id = 2, Name = "Jane Updated", Email = "jane@example.com", IsActive = true },
                new User { Id = 3, Name = "Bob Updated", Email = "bob@example.com", IsActive = false }
            };

            // 创建批量更新SQL
            var sql = new SqlExtended()
                .BatchUpdate<User>("Users", new[] { "Name", "Email", "IsActive" }, "Id");

            // 执行批量更新
            int rowsAffected = _connection.Execute(sql.SQL, users);

            _logger.Info($"批量更新影响行数: {rowsAffected}");
        }

        /// <summary>
        /// 批量删除示例
        /// </summary>
        public void BatchDeleteExample()
        {
            // 准备数据
            var userIds = new[] { 1, 2, 3 };

            // 创建批量删除SQL
            var sql = new SqlExtended()
                .BatchDelete<User>("Users", "Id", userIds.Length);

            // 执行批量删除
            int rowsAffected = _connection.Execute(sql.SQL, userIds.Select((id, i) => new { Id = id }));

            _logger.Info($"批量删除影响行数: {rowsAffected}");
        }

        #endregion

        #region 性能监控示例

        /// <summary>
        /// SQL执行监控示例
        /// </summary>
        public void SqlExecutionMonitorExample()
        {
            // 创建SQL
            var sql = new SqlExtended()
                .Select("Id", "Name", "Email")
                .From("Users")
                .Where("IsActive = @0", true)
                .OrderBy("Name");

            // 监控SQL执行
            using (var context = _monitor.BeginExecution(sql.SQL, sql.Arguments))
            {
                var users = _connection.Query<User>(sql.SQL, sql.Arguments);
                _monitor.EndExecution(context, users.Count());
            }

            // 获取执行统计信息
            var executionInfos = _monitor.GetExecutionInfos();
            foreach (var info in executionInfos)
            {
                _logger.Info($"SQL: {info.Sql}");
                _logger.Info($"执行次数: {info.ExecutionCount}");
                _logger.Info($"平均执行时间: {info.AverageElapsedMilliseconds}ms");
                _logger.Info($"最大执行时间: {info.MaxElapsedMilliseconds}ms");
                _logger.Info($"总影响行数: {info.TotalRowCount}");
                _logger.Info($"错误次数: {info.ErrorCount}");
                _logger.Info($"最后执行时间: {info.LastExecutionTime}");
            }

            // 获取慢查询记录
            var slowQueries = _monitor.GetSlowQueries();
            foreach (var query in slowQueries)
            {
                _logger.Info($"慢查询SQL: {query.Sql}");
                _logger.Info($"执行时间: {query.ElapsedMilliseconds}ms");
                _logger.Info($"影响行数: {query.RowCount}");
                _logger.Info($"执行时间: {query.ExecutionTime}");
                if (query.Exception != null)
                    _logger.Info($"异常: {query.Exception.Message}");
            }
        }

        // /// <summary>
        // /// 执行计划分析示例
        // /// </summary>
        // public void ExecutionPlanAnalysisExample()
        // {
        //     // 创建SQL
        //     var sql = new SqlExtended()
        //         .Select("u.Id", "u.Name", "u.Email", "r.Name AS RoleName")
        //         .From("Users u")
        //         .Join("UserRoles ur ON u.Id = ur.UserId")
        //         .Join("Roles r ON ur.RoleId = r.Id")
        //         .Where("u.IsActive = @0", true)
        //         .OrderBy("u.Name");
        //
        //     try
        //     {
        //         // 获取执行计划
        //         var plan = _analyzer.GetExecutionPlan(_connection, sql.SQL, sql.Arguments);
        //
        //         // 分析执行计划
        //         var analysisResult = _analyzer.AnalyzePlan(plan);
        //
        //         // 输出分析结果
        //         foreach (var issue in analysisResult.Issues)
        //         {
        //             _logger.Info($"问题类型: {issue.Type}");
        //             _logger.Info($"严重程度: {issue.Severity}");
        //             _logger.Info($"描述: {issue.Message}");
        //         }
        //
        //         // 获取优化建议
        //         var suggestions = _analyzer.GetOptimizationSuggestions(analysisResult);
        //
        //         // 输出优化建议
        //         foreach (var suggestion in suggestions)
        //         {
        //             _logger.Info($"优化建议: {suggestion}");
        //         }
        //     }
        //     catch (Exception ex)
        //     {
        //         _logger.Error($"执行计划分析失败: {ex.Message}", ex);
        //     }
        // }

        #endregion

        #region 高级示例

        /// <summary>
        /// 动态查询示例
        /// </summary>
        public void DynamicQueryExample(string nameFilter = null, bool? isActive = null, int? roleId = null)
        {
            // 创建SQL构建器
            var builder = new SqlBuilder();
            var template = builder.AddTemplate(
                "SELECT u.Id, u.Name, u.Email, r.Name AS RoleName " +
                "FROM Users u " +
                "JOIN UserRoles ur ON u.Id = ur.UserId " +
                "JOIN Roles r ON ur.RoleId = r.Id " +
                "/**where**/ " +
                "/**orderby**/");

            // 动态添加条件
            if (!string.IsNullOrEmpty(nameFilter))
                builder.Where("u.Name LIKE @0", "%" + nameFilter + "%");

            if (isActive.HasValue)
                builder.Where("u.IsActive = @0", isActive.Value);

            if (roleId.HasValue)
                builder.Where("r.Id = @0", roleId.Value);

            // 添加排序
            builder.OrderBy("u.Name");

            // 执行查询
            var users = _connection.Query<UserWithRole>(template.RawSql, template.Parameters);

            // 输出结果
            _logger.Info($"动态查询结果数: {users.Count()}");
            foreach (var user in users)
            {
                _logger.Info($"User: {user.Id}, {user.Name}, {user.Email}, Role: {user.RoleName}");
            }
        }

        // /// <summary>
        // /// 复杂报表查询示例
        // /// </summary>
        // public void ComplexReportExample(DateTime startDate, DateTime endDate, int? categoryId = null)
        // {
        //     // 创建SQL
        //     var sql = new SqlExtended()
        //         .Select("o.Id AS OrderId",
        //                 "o.OrderDate",
        //                 "c.Name AS CustomerName",
        //                 "SUM(oi.Quantity * oi.Price) AS TotalAmount",
        //                 "COUNT(oi.Id) AS ItemCount")
        //         .From("Orders o")
        //         .Join("Customers c ON o.CustomerId = c.Id")
        //         .Join("OrderItems oi ON o.Id = oi.OrderId")
        //         .Join("Products p ON oi.ProductId = p.Id")
        //         .Where("o.OrderDate BETWEEN @0 AND @1", startDate, endDate);
        //
        //     if (categoryId.HasValue)
        //         sql.And("p.CategoryId = @0", categoryId.Value);
        //
        //     sql.GroupBy("o.Id, o.OrderDate, c.Name")
        //        .OrderBy("o.OrderDate DESC");
        //
        //     // 执行查询
        //     var report = _connection.Query<OrderSummary>(sql.SQL, sql.Arguments);
        //
        //     // 输出结果
        //     _logger.Info($"报表结果数: {report.Count()}");
        //     foreach (var item in report)
        //     {
        //         _logger.Info($"Order: {item.OrderId}, Date: {item.OrderDate}, Customer: {item.CustomerName}, Total: {item.TotalAmount}, Items: {item.ItemCount}");
        //     }
        // }

        /// <summary>
        /// 事务示例
        /// </summary>
        public void TransactionExample(Order order, List<OrderItem> items)
        {
            using (var transaction = _connection.BeginTransaction())
            {
                try
                {
                    // 插入订单
                    var orderSql = new SqlExtended()
                        .Append("INSERT INTO Orders (CustomerId, OrderDate, Status)")
                        .Append("VALUES (@CustomerId, @OrderDate, @Status)")
                        .Append("SELECT CAST(SCOPE_IDENTITY() AS INT)");

                    var orderId = _connection.ExecuteScalar<int>(orderSql.SQL, order, transaction);

                    // 插入订单项
                    foreach (var item in items)
                    {
                        item.OrderId = orderId;
                    }

                    var itemsSql = new SqlExtended()
                        .BatchInsert<OrderItem>("OrderItems", new[] { "OrderId", "ProductId", "Quantity", "Price" }, items.Count);

                    _connection.Execute(itemsSql.SQL, items, transaction);

                    // 更新产品库存
                    var updateStockSql = new SqlExtended()
                        .Append("UPDATE Products")
                        .Append("SET StockQuantity = StockQuantity - @Quantity")
                        .Append("WHERE Id = @ProductId");

                    foreach (var item in items)
                    {
                        _connection.Execute(updateStockSql.SQL, item, transaction);
                    }

                    // 提交事务
                    transaction.Commit();

                    _logger.Info($"事务提交成功，订单ID: {orderId}");
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    _logger.Error($"事务回滚: {ex.Message}", ex);
                    throw;
                }
            }
        }

        #endregion
    }

    #region 示例实体类

    /// <summary>
    /// 用户实体
    /// </summary>
    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// 带角色的用户实体
    /// </summary>
    public class UserWithRole
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string RoleName { get; set; }
    }

    /// <summary>
    /// 订单实体
    /// </summary>
    public class Order
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; }
    }

    /// <summary>
    /// 订单项实体
    /// </summary>
    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
    }

    /// <summary>
    /// 订单汇总实体
    /// </summary>
    public class OrderSummary
    {
        public int OrderId { get; set; }
        public DateTime OrderDate { get; set; }
        public string CustomerName { get; set; }
        public decimal TotalAmount { get; set; }
        public int ItemCount { get; set; }
    }

    #endregion
}
