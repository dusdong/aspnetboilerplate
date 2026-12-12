using System;
using System.Data;
using System.Data.Common;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Abp.Dapper.Repositories;
using Abp.Dapper.Tests.Entities;
using Abp.Data;
using NSubstitute;
using Xunit;

namespace Abp.Dapper.Tests;

public class CommandCancellation_Tests
{
    [Fact]
    public void Per_command_timeout_should_reach_the_provider()
    {
        var connection = Substitute.For<DbConnection>();
        var command = Substitute.For<DbCommand>();
        var provider = Substitute.For<IActiveTransactionProvider>();
        connection.State.Returns(ConnectionState.Open);
        connection.CreateCommand().Returns(command);
        provider.GetActiveConnection(Arg.Any<ActiveTransactionProviderArgs>()).Returns(connection);
        provider.GetActiveTransaction(Arg.Any<ActiveTransactionProviderArgs>()).Returns((IDbTransaction)null);
        command.Parameters.Returns(Substitute.For<DbParameterCollection>());
        command.ExecuteNonQuery().Returns(1);

        IDapperRepository<Product, int> repository = new DapperRepositoryBase<Product, int>(provider);
        Assert.Equal(1, repository.Execute("SELECT 1", null, CommandType.Text, 17));
        Assert.Equal(17, command.CommandTimeout);
    }

    [Fact]
    public void Classic_calls_and_typed_timeouts_bind_to_the_expected_overloads()
    {
        Expression<Func<IDapperRepository<Product, int>, Task<int>>> classic =
            r => r.ExecuteAsync("SELECT 1", null, CommandType.Text);
        Expression<Func<IDapperRepository<Product, int>, Task<int>>> untypedDefault =
            r => r.ExecuteAsync("SELECT 1", null, CommandType.Text, default);
        Expression<Func<DapperRepositoryBase<Product, int>, Task<int>>> concreteDefault =
            r => r.ExecuteAsync("SELECT 1", null, CommandType.Text, default);
        Expression<Func<DapperRepositoryBase<Product, int>, Task<int>>> concreteTimeout =
            r => r.ExecuteAsync("SELECT 1", null, CommandType.Text, (int?)null);

        Assert.Equal(3, ((MethodCallExpression)classic.Body).Method.GetParameters().Length);
        Assert.Equal(typeof(CancellationToken), ((MethodCallExpression)untypedDefault.Body).Method.GetParameters()[3].ParameterType);
        Assert.Equal(typeof(CancellationToken), ((MethodCallExpression)concreteDefault.Body).Method.GetParameters()[3].ParameterType);
        Assert.Equal(typeof(int?), ((MethodCallExpression)concreteTimeout.Body).Method.GetParameters()[3].ParameterType);
    }

    [Theory]
    [InlineData(null, 43)]
    [InlineData(17, 17)]
    public async Task Legacy_async_timeout_should_reach_the_provider_without_a_cancellation_token(int? timeout, int expected)
    {
        var connection = Substitute.For<DbConnection>();
        var command = Substitute.For<DbCommand>();
        var provider = Substitute.For<IActiveTransactionProvider>();
        connection.State.Returns(ConnectionState.Open);
        connection.CreateCommand().Returns(command);
        provider.GetActiveConnectionAsync(Arg.Any<ActiveTransactionProviderArgs>()).Returns(connection);
        provider.GetActiveTransactionAsync(Arg.Any<ActiveTransactionProviderArgs>()).Returns((IDbTransaction)null);
        command.ExecuteNonQueryAsync(CancellationToken.None).Returns(1);

        IDapperRepository<Product, int> repository = new RepositoryWithTimeout(provider);
        Assert.Equal(1, await repository.ExecuteAsync("SELECT 1", null, CommandType.Text, timeout));
        Assert.Equal(expected, command.CommandTimeout);
        await command.Received(1).ExecuteNonQueryAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Already_cancelled_command_should_not_resolve_a_connection()
    {
        var provider = Substitute.For<IActiveTransactionProvider>();
        IDapperRepository<Product, int> repository = new DapperRepositoryBase<Product, int>(provider);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            repository.ExecuteAsync("SELECT 1", null, null, new CancellationToken(true)));
        Assert.Empty(provider.ReceivedCalls());
    }

    [Theory]
    [InlineData(false, null, 43)]
    [InlineData(true, null, 43)]
    [InlineData(true, 17, 17)]
    public async Task Running_command_should_receive_the_callers_token_transaction_and_timeout(bool explicitTimeoutOverload, int? timeout, int expected)
    {
        var connection = Substitute.For<DbConnection>();
        var transaction = Substitute.For<DbTransaction>();
        var command = Substitute.For<DbCommand>();
        var provider = Substitute.For<IActiveTransactionProvider>();
        connection.State.Returns(ConnectionState.Open);
        connection.CreateCommand().Returns(command);
        provider.GetActiveConnectionAsync(Arg.Any<ActiveTransactionProviderArgs>()).Returns(connection);
        provider.GetActiveTransactionAsync(Arg.Any<ActiveTransactionProviderArgs>()).Returns(transaction);
        using var cancellation = new CancellationTokenSource();
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        command.ExecuteNonQueryAsync(Arg.Any<CancellationToken>()).Returns(async call =>
        {
            var token = call.Arg<CancellationToken>();
            started.SetResult(token);
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return 0;
        });

        IDapperRepository<Product, int> repository = new RepositoryWithTimeout(provider);
        var pending = explicitTimeoutOverload
            ? repository.ExecuteAsync("DELETE FROM Product", null, CommandType.Text, timeout, cancellation.Token)
            : repository.ExecuteAsync("DELETE FROM Product", null, CommandType.Text, cancellation.Token);
        Assert.Equal(cancellation.Token, await started.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(expected, command.CommandTimeout);
        Assert.Same(transaction, command.Transaction);
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
    }

    private sealed class RepositoryWithTimeout(IActiveTransactionProvider provider) : DapperRepositoryBase<Product, int>(provider)
    {
        public override int? Timeout => 43;
    }
}
