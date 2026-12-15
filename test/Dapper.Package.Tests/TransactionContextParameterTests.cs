using Abp.Dapper.Repositories;
using Abp.MultiTenancy;
using Microsoft.Data.Sqlite;

namespace Abp.Dapper.Tests;

public class TransactionContextParameterTests
{
    [Fact]
    public async Task Host仓储同步与异步路径使用相同上下文参数()
    {
        await AssertEfContextArgumentsAsync<HostEntity>(MultiTenancySides.Host);
    }

    [Fact]
    public async Task Tenant仓储同步与异步路径使用相同上下文参数()
    {
        await AssertEfContextArgumentsAsync<TenantEntity>(MultiTenancySides.Tenant);
    }

    [Fact]
    public async Task 非Ef仓储保持默认空参数()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        var provider = new RecordingActiveTransactionProvider(connection);
        var repository = new DapperRepositoryBase<HostEntity, int>(provider);

        _ = repository.GetConnection();
        _ = await repository.GetConnectionAsync();
        _ = repository.GetActiveTransaction();
        _ = await repository.GetActiveTransactionAsync();
        await connection.OpenAsync();
        _ = await repository.QueryAsync<ScalarRow>(
            "SELECT 1 AS Value",
            null,
            CancellationToken.None);

        Assert.All(provider.ConnectionArguments, args => Assert.Empty(args));
        Assert.All(provider.TransactionArguments, args => Assert.Empty(args));
    }

    [Fact]
    public async Task QueryAsync提供ContextType且不再触发键缺失()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var provider = new RecordingActiveTransactionProvider(connection)
        {
            RequireContextType = true
        };
        var repository = CreateEfRepository<HostEntity>(provider);

        var result = (await repository.QueryAsync<ScalarRow>("SELECT 1 AS Value")).Single();

        Assert.Equal(1, result.Value);
        Assert.Equal(typeof(TestDbContext), provider.ConnectionArguments.Single()["ContextType"]);
    }

    [Fact]
    public async Task 连接提供者失败时原异常向上传播且不尝试事务回退()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        var expected = new InvalidOperationException("测试连接失败");
        var provider = new RecordingActiveTransactionProvider(connection)
        {
            ConnectionFailure = expected
        };
        var repository = CreateEfRepository<TenantEntity>(provider);

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.QueryAsync<ScalarRow>("SELECT 1 AS Value"));

        Assert.Same(expected, actual);
        Assert.Single(provider.ConnectionArguments);
        Assert.Empty(provider.TransactionArguments);
    }

    private static async Task AssertEfContextArgumentsAsync<TEntity>(MultiTenancySides expectedSide)
        where TEntity : class, Abp.Domain.Entities.IEntity<int>
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        var provider = new RecordingActiveTransactionProvider(connection);
        var repository = CreateEfRepository<TEntity>(provider);

        _ = repository.GetConnection();
        _ = await repository.GetConnectionAsync();
        _ = repository.GetActiveTransaction();
        _ = await repository.GetActiveTransactionAsync();
        await connection.OpenAsync();
        _ = await repository.QueryAsync<ScalarRow>(
            "SELECT 1 AS Value",
            null,
            CancellationToken.None);

        var allArguments = provider.ConnectionArguments.Concat(provider.TransactionArguments).ToList();
        Assert.Equal(6, allArguments.Count);
        Assert.All(allArguments, args =>
        {
            Assert.Equal(typeof(TestDbContext), args["ContextType"]);
            Assert.Equal(expectedSide, args["MultiTenancySide"]);
        });
        Assert.Equal(typeof(TestDbContext), repository.ActiveTransactionProviderArgs["ContextType"]);
        Assert.Equal(expectedSide, repository.ActiveTransactionProviderArgs["MultiTenancySide"]);
    }

    private static DapperEfRepositoryBase<TestDbContext, TEntity, int> CreateEfRepository<TEntity>(
        RecordingActiveTransactionProvider provider)
        where TEntity : class, Abp.Domain.Entities.IEntity<int>
    {
        return new DapperEfRepositoryBase<TestDbContext, TEntity, int>(
            provider,
            new StubCurrentUnitOfWorkProvider());
    }
}
