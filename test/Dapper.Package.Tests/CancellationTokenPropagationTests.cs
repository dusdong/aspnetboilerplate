using Abp.Dapper.Repositories;
using Microsoft.Data.Sqlite;

namespace Abp.Dapper.Tests;

public class CancellationTokenPropagationTests
{
    [Fact]
    public async Task 泛型查询_执行期间取消_令牌到达数据库命令()
    {
        await using var connection = new CancellationRecordingDbConnection();
        var provider = new RecordingActiveTransactionProvider(connection);
        var repository = CreateRepository(provider);
        using var cancellationTokenSource = new CancellationTokenSource();

        var queryTask = repository.QueryAsync<QueryRow>(
            "SELECT 1",
            null,
            cancellationTokenSource.Token);
        var receivedToken = await connection.ReaderStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(cancellationTokenSource.Token, receivedToken);
        cancellationTokenSource.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await queryTask);
        Assert.Equal(1, connection.CreatedCommandCount);
    }

    [Fact]
    public async Task 实体查询_执行期间取消_令牌到达数据库命令()
    {
        await using var connection = new CancellationRecordingDbConnection();
        var provider = new RecordingActiveTransactionProvider(connection);
        var repository = CreateRepository(provider);
        using var cancellationTokenSource = new CancellationTokenSource();

        var queryTask = repository.QueryAsync(
            "SELECT 1",
            null,
            cancellationTokenSource.Token);
        var receivedToken = await connection.ReaderStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(cancellationTokenSource.Token, receivedToken);
        cancellationTokenSource.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await queryTask);
        Assert.Equal(1, connection.CreatedCommandCount);
    }

    [Fact]
    public async Task 非查询命令_执行期间取消_令牌到达数据库命令()
    {
        await using var connection = new CancellationRecordingDbConnection();
        var provider = new RecordingActiveTransactionProvider(connection);
        var repository = CreateRepository(provider);
        using var cancellationTokenSource = new CancellationTokenSource();

        var executeTask = repository.ExecuteAsync(
            "UPDATE Items SET Name = Name",
            null,
            null,
            null,
            cancellationTokenSource.Token);
        var receivedToken = await connection.NonQueryStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(cancellationTokenSource.Token, receivedToken);
        cancellationTokenSource.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await executeTask);
        Assert.Equal(1, connection.CreatedCommandCount);
    }

    [Fact]
    public async Task 预先取消_不获取活动连接或事务()
    {
        await using var connection = new CancellationRecordingDbConnection();
        var provider = new RecordingActiveTransactionProvider(connection);
        var repository = CreateRepository(provider);
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => repository.QueryAsync<QueryRow>(
            "SELECT 1",
            null,
            cancellationTokenSource.Token));

        Assert.Empty(provider.ConnectionArguments);
        Assert.Empty(provider.TransactionArguments);
        Assert.Equal(0, connection.CreatedCommandCount);
    }

    [Fact]
    public async Task 取消后使用新令牌重试_执行完整查询()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var provider = new RecordingActiveTransactionProvider(connection);
        var repository = CreateRepository(provider);
        using var canceledSource = new CancellationTokenSource();
        canceledSource.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => repository.QueryAsync<QueryRow>(
            "SELECT 1 AS Id, 'canceled' AS Name",
            null,
            canceledSource.Token));

        var result = (await repository.QueryAsync<QueryRow>(
            "SELECT 2 AS Id, 'retry' AS Name",
            null,
            CancellationToken.None)).Single();

        Assert.Equal(2, result.Id);
        Assert.Equal("retry", result.Name);
        Assert.Single(provider.ConnectionArguments);
        Assert.Single(provider.TransactionArguments);
    }

    [Fact]
    public async Task 未取消时数据库异常_保留原异常类型()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var provider = new RecordingActiveTransactionProvider(connection);
        var repository = CreateRepository(provider);

        await Assert.ThrowsAsync<SqliteException>(() => repository.QueryAsync<QueryRow>(
            "SELECT * FROM MissingTable",
            null,
            CancellationToken.None));
    }

    private static DapperEfRepositoryBase<TestDbContext, HostEntity, int> CreateRepository(
        RecordingActiveTransactionProvider provider)
    {
        return new DapperEfRepositoryBase<TestDbContext, HostEntity, int>(
            provider,
            new StubCurrentUnitOfWorkProvider());
    }
}
