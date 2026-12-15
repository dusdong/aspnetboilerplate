using System.Data;
using Abp.Dapper.Repositories;
using Abp.Data;
using Abp.Domain.Entities;
using Abp.SQLHelper;
using Dapper;
using DapperExtensions.Mapper;
using Microsoft.Data.SqlClient;
using Mapping = DapperExtensions.DapperExtensions;

if (args is not ([] or ["--sql-server"]))
    throw new ArgumentException("默认执行离线检查。仅对隔离容器指定 --sql-server，并从标准输入传入临时口令。");

var year = new YearResolver();
Mapping.UseTableNameResolver(year);
Mapping.SetMappingAssemblies([typeof(EntryMap).Assembly]);
Check(typeof(IDapperRepository<Entry>).Assembly.GetName().Name == "Abp.Dapper" &&
      typeof(ClassMapper<>).Assembly.GetName().Name == "DapperExtensions", "程序集身份");
Check(Mapping.GetMap<Entry>() is EntryMap && Mapping.GetTableName<Entry>() == "[#Entries_2025]", "年度表名");
year.Value = 2026;
Check(Mapping.GetTableName<Entry>() == "[#Entries_2026]", "切换年度");
var columns = Mapping.BuildSelectColumns<Entry>();
Check(columns.Contains("[Points] AS [Amount]") && !columns.Contains(nameof(Entry.Transient)), "字段映射");
var filter = Sql.Builder.Where("Tenant = @0", 2).Where("Id in (@0)", new[] { 1, 3 });
Check(filter.SQL.Contains("Id in (@arg1,@arg2)") && filter.Arguments is [2, 1, 3], "位置参数与数组展开");
Console.WriteLine("离线检查通过。独立映射、年度表、位置参数及 IN 数组均符合旧调用约定。");

if (args.Length == 0)
    return;

// 仅访问隔离容器共享网络中的回环地址，所有对象都随本次连接销毁。
if (!Console.IsInputRedirected || Console.ReadLine() is not { Length: > 0 } password)
    throw new ArgumentException("需要从标准输入接收临时口令。");
var options = new SqlConnectionStringBuilder
{
    DataSource = "127.0.0.1,1433",
    InitialCatalog = "tempdb",
    UserID = "sa",
    Password = password,
    TrustServerCertificate = true,
    Pooling = false
};
await using var connection = new SqlConnection(options.ConnectionString);
await connection.OpenAsync();
Console.WriteLine($"SQL Server {connection.ServerVersion}，.NET {Environment.Version}");
await connection.ExecuteAsync("""
    CREATE TABLE #Entries_2025 (Id int PRIMARY KEY, Tenant int, Points int);
    INSERT INTO #Entries_2025 VALUES (1, 2, 99);
    CREATE TABLE #Entries_2026 (Id int IDENTITY PRIMARY KEY, Tenant int NOT NULL, Points int NOT NULL);
    """);
await connection.ExecuteAsync("""
    CREATE PROCEDURE #Total @Tenant int AS
        SELECT SUM(Points) FROM #Entries_2026 WHERE Tenant = @Tenant;
    """);
await connection.ExecuteAsync("""
    CREATE PROCEDURE #Adjust @Delta int = 1 AS
        UPDATE #Entries_2026 SET Points = Points + @Delta WHERE Id = 1;
    """);

await using (var transaction = connection.BeginTransaction())
{
    IDapperRepository<Entry> repository = new DapperRepositoryBase<Entry>(new ActiveTransaction(connection, transaction));
    var first = new Entry { Tenant = 2, Amount = 10 };
    Check(repository.InsertAndGetId(first) == 1 && first.Id == 1, "自增主键回填");
    repository.Insert(new Entry { Tenant = 3, Amount = 20 });
    repository.Insert(new Entry { Tenant = 2, Amount = 30 });
    first.Amount = 15;
    repository.Update(first);
    Check(repository.SingleOrDefault("where Tenant = @0 and Id = @1", 2, 1)?.Amount == 15, "双参数查询及更新");
    var list = repository.GetList("where Id in (@0) order by Id", new[] { 1, 3 });
    Check(list.Select(item => item.Amount).SequenceEqual([15, 30]), "IN 查询及列别名");
    var page1 = repository.GetPage(1, 1, filter, "Id");
    var page2 = repository.GetPage(2, 1, filter, "Id");
    Check(page1.TotalItems == 2 && page1.Items.Single().Id == 1 &&
          page2.TotalPages == 2 && page2.Items.Single().Id == 3, "分页及过滤总数");
    var row = repository.QueryData("SELECT SUM(Points) AS Total FROM #Entries_2026").Single();
    Check(row["Total"] is 65, "字典结果");
    var totals = await repository.ExecuteStoredProcedureAsync<int>("#Total", new DynamicParameters(new { Tenant = 2 }));
    Check(totals.Single() == 45, "异步存储过程与活动事务");
    repository.ExecuteStoredProcedure("#Adjust");
    repository.ExecuteStoredProcedure("#Adjust", new DynamicParameters(new { Delta = 4 }));
    Check(repository.SingleOrDefault("where Id = @0", 1)?.Amount == 20, "无参与带参存储过程");
    var fixedRow = new Entry { Id = 20, Tenant = 2, Amount = 45 };
    Check(repository.InsertAndGetId(fixedRow, true) == 20, "显式标识列写入");
    try
    {
        repository.Insert(fixedRow, true);
        throw new InvalidOperationException("预期主键冲突。");
    }
    catch (SqlException error) when (error.Number is 2627 or 2601)
    {
        // 同一事务随后能省略主键，证明冲突后连接已关闭 IDENTITY_INSERT。
    }
    Check(await repository.InsertAndGetIdAsync(new Entry { Tenant = 2, Amount = 55 }) > 20, "冲突后恢复自增");
    year.Value = 2025;
    Check(repository.SingleOrDefault("where Id = @0", 1)?.Amount == 99, "年度表隔离");
    await transaction.RollbackAsync();
}

Check(await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM #Entries_2026") == 0 &&
      await connection.ExecuteScalarAsync<int>("SELECT Points FROM #Entries_2025 WHERE Id = 1") == 99,
    "回滚后独立查询");
Console.WriteLine("SQL Server 检查通过。已验证写入更新、显式标识列及冲突后恢复、跨年隔离、数组过滤、两页数据、字典、存储过程和事务回滚。");

static void Check(bool passed, string operation)
{
    if (!passed)
        throw new InvalidOperationException($"{operation}检查失败。");
}

public sealed class Entry : Entity
{
    public int Tenant { get; set; }
    public int Amount { get; set; }
    public string? Transient { get; set; }
}

public sealed class EntryMap : ClassMapper<Entry>
{
    public EntryMap()
    {
        Table("#Entries_{YEAR}");
        Map(e => e.Id).Key(KeyType.Identity);
        Map(e => e.Amount).Column("Points");
        Map(e => e.Transient).Ignore();
        AutoMap();
    }
}

sealed class YearResolver : DapperExtensions.ITableNameResolver
{
    public int Value { get; set; } = 2025;
    public string Resolve(string schemaName, string tableName, IClassMapper map) =>
        tableName.Replace("{YEAR}", Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
}

sealed class ActiveTransaction(IDbConnection connection, IDbTransaction transaction) : IActiveTransactionProvider
{
    public IDbConnection GetActiveConnection(ActiveTransactionProviderArgs args) => connection;
    public IDbTransaction GetActiveTransaction(ActiveTransactionProviderArgs args) => transaction;
    public Task<IDbConnection> GetActiveConnectionAsync(ActiveTransactionProviderArgs args) => Task.FromResult(connection);
    public Task<IDbTransaction> GetActiveTransactionAsync(ActiveTransactionProviderArgs args) => Task.FromResult(transaction);
}
