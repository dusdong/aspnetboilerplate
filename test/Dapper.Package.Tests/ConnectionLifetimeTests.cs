using System.Data;
using Abp.Dapper.Repositories;
using Dapper;
using Microsoft.Data.Sqlite;

namespace Abp.Dapper.Tests;

public class ConnectionLifetimeTests
{
    [Fact]
    public async Task 同一工作单元可连续写入查询并提交()
    {
        await using var connection = await CreateConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var provider = new RecordingActiveTransactionProvider(connection, transaction);
        var repository = CreateRepository(provider);

        await repository.ExecuteAsync(
            "INSERT INTO Items (Id, Name) VALUES (@Id, @Name)",
            new { Id = 1, Name = "first" },
            null,
            null,
            CancellationToken.None);
        var firstRead = (await repository.QueryAsync<QueryRow>(
            "SELECT Id, Name FROM Items ORDER BY Id",
            null,
            CancellationToken.None)).Single();
        var secondRead = (await repository.QueryAsync<QueryRow>(
            "SELECT Id, Name FROM Items ORDER BY Id")).Single();

        Assert.Equal("first", firstRead.Name);
        Assert.Equal(firstRead.Name, secondRead.Name);
        Assert.Equal(ConnectionState.Open, connection.State);
        await transaction.CommitAsync();
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Items"));
    }

    [Fact]
    public async Task 工作单元回滚后不保留部分写入()
    {
        await using var connection = await CreateConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var provider = new RecordingActiveTransactionProvider(connection, transaction);
        var repository = CreateRepository(provider);

        await repository.ExecuteAsync(
            "INSERT INTO Items (Id, Name) VALUES (@Id, @Name)",
            new { Id = 2, Name = "rollback" });
        Assert.Single(await repository.QueryAsync<QueryRow>("SELECT Id, Name FROM Items"));
        Assert.Equal(ConnectionState.Open, connection.State);

        await transaction.RollbackAsync();

        Assert.Equal(ConnectionState.Open, connection.State);
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Items"));
    }

    private static async Task<SqliteConnection> CreateConnectionAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await connection.ExecuteAsync("CREATE TABLE Items (Id INTEGER PRIMARY KEY, Name TEXT NOT NULL)");
        return connection;
    }

    private static DapperEfRepositoryBase<TestDbContext, HostEntity, int> CreateRepository(
        RecordingActiveTransactionProvider provider)
    {
        return new DapperEfRepositoryBase<TestDbContext, HostEntity, int>(
            provider,
            new StubCurrentUnitOfWorkProvider());
    }
}
