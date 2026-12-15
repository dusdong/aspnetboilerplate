using System.Data;
using Abp.Dapper.Repositories;
using Abp.Dapper_Extensions;
using Abp.Dapper_Extensions.Mapper;
using Abp.Dapper_Extensions.Sql;
using Abp.Domain.Entities;
using Dapper;
using Microsoft.Data.Sqlite;

namespace Abp.Dapper.Tests;

[CollectionDefinition(nameof(ClassicContractTests), DisableParallelization = true)]
public class MappingCollection { }

// 只引用仓储包。这里的 DapperExtensions 必须继续解析到经典静态类型。
[Collection(nameof(ClassicContractTests))]
public class ClassicContractTests : IDisposable
{
    public ClassicContractTests()
    {
        DapperExtensions.SetMappingAssemblies([typeof(ClassicContractTests).Assembly]);
    }

    public void Dispose()
        => DapperExtensions.Configure(typeof(AutoClassMapper<>), [], new SqlServerDialect());

    [Fact]
    public void 内置仓储覆盖全部扩展并保留经典虚方法()
    {
        var type = typeof(DapperRepositoryBase<Row, long>);
        var map = type.GetInterfaceMap(typeof(IDapperRepository<Row, long>));
        Assert.All(map.TargetMethods, method => Assert.False(method.DeclaringType!.IsInterface, method.Name));
        foreach (var signature in new[]
        {
            type.GetMethod("GetConnection", Type.EmptyTypes),
            type.GetMethod("Insert", [typeof(Row), typeof(bool)]),
            type.GetMethod("Execute", [typeof(string), typeof(object), typeof(CommandType?), typeof(int?)]),
            type.GetMethod("ExecuteAsync", [typeof(string), typeof(object), typeof(CommandType?), typeof(int?), typeof(CancellationToken)])
        })
        {
            Assert.NotNull(signature);
            Assert.True(signature.IsVirtual && !signature.IsFinal);
            Assert.Equal(type, signature.GetBaseDefinition().DeclaringType);
        }
    }

    [Fact]
    public async Task 通过业务抽象基类与经典接口调用同一事务()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        AbpDapperRepositoryBase<Row, long> repository = new DapperRepositoryBase<Row, long>(
            new RecordingActiveTransactionProvider(connection, transaction));
        Assert.Same(connection, repository.GetConnection());
        repository.Execute("CREATE TABLE Records (Id INTEGER PRIMARY KEY, Name TEXT)", null, null, 15);
        Assert.Equal(1, await repository.ExecuteAsync(
            "INSERT INTO Records VALUES (1, 'row')", null, null, 15, CancellationToken.None));
        Assert.Single(await ((IDapperRepository<Row, long>)repository).QueryAsync("SELECT * FROM Records"));
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task 同一次经典配置适用于同步与异步并支持长整型主键()
    {
        DapperExtensions.SqlDialect = new SqliteDialect();
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await connection.ExecuteAsync("CREATE TABLE Records (Id INTEGER PRIMARY KEY, Name TEXT);" +
                                      "INSERT INTO Records VALUES (2147483647, 'start');");
        await using var transaction = await connection.BeginTransactionAsync();
        IDapperRepository<Row, long> repository = new DapperRepositoryBase<Row, long>(
            new RecordingActiveTransactionProvider(connection, transaction));
        Assert.Equal(0, repository.Execute("DELETE FROM Records WHERE Id < 0", commandTimeout: 15));
        Assert.Equal(0, await repository.ExecuteAsync("DELETE FROM Records WHERE Id < 0", commandTimeout: 15));
        Assert.Equal(2147483648L, repository.InsertAndGetId(new Row { Name = "one" }));
        Assert.Equal(2147483649L, await repository.InsertAndGetIdAsync(new Row { Name = "two" }));
        var records = repository.GetAll();
        await transaction.CommitAsync();
        Assert.Equal(3, records.Count());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 显式标识插入成功或失败均关闭连接开关(bool fail)
    {
        DapperExtensions.SqlDialect = new SqlServerDialect();
        var commands = new List<string>();
        using var connection = new CancellationRecordingDbConnection
        {
            ExecuteCommand = sql =>
            {
                commands.Add(sql);
                if (fail && sql.StartsWith("INSERT INTO")) throw new DataException("模拟插入失败");
                return 1;
            }
        };
        IDapperRepository<Row, long> repository = new DapperRepositoryBase<Row, long>(
            new RecordingActiveTransactionProvider(connection));
        var row = new Row { Id = 12, Name = "fixed" };
        if (fail) Assert.Throws<DataException>(() => ((AbpDapperRepositoryBase<Row, long>)repository).Insert(row, true));
        else Assert.Equal(12L, repository.InsertAndGetId(row, true));
        Assert.Collection(commands,
            sql => Assert.Equal("SET IDENTITY_INSERT [Records] ON", sql),
            sql =>
            {
                Assert.StartsWith("INSERT INTO [Records]", sql);
                Assert.Contains("@Id", sql);
            },
            sql => Assert.Equal("SET IDENTITY_INSERT [Records] OFF", sql));
        Assert.Equal(ConnectionState.Open, connection.State);
    }

    public class Row : Entity<long>
    {
        public string Name { get; set; } = "";
    }

    public sealed class RowMap : ClassMapper<Row>
    {
        public RowMap()
        {
            Table("Records");
            Map(row => row.Id).Key(KeyType.Identity);
            AutoMap();
        }
    }
}
