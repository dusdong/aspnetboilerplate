using System.Data;
using Abp.Data;
using Abp.Domain.Entities;
using Abp.Domain.Uow;
using Abp.MultiTenancy;

namespace Abp.Dapper.Tests;

internal sealed class TestDbContext
{
}

[MultiTenancySide(MultiTenancySides.Host)]
internal sealed class HostEntity : Entity<int>
{
}

[MultiTenancySide(MultiTenancySides.Tenant)]
internal sealed class TenantEntity : Entity<int>
{
}

internal sealed class StubCurrentUnitOfWorkProvider : ICurrentUnitOfWorkProvider
{
    public IUnitOfWork? Current { get; set; }
}

internal sealed class RecordingActiveTransactionProvider : IActiveTransactionProvider
{
    public RecordingActiveTransactionProvider(IDbConnection connection, IDbTransaction? transaction = null)
    {
        Connection = connection;
        Transaction = transaction;
    }

    public IDbConnection Connection { get; }

    public IDbTransaction? Transaction { get; set; }

    public Exception? ConnectionFailure { get; set; }

    public bool RequireContextType { get; set; }

    public List<ActiveTransactionProviderArgs> ConnectionArguments { get; } = [];

    public List<ActiveTransactionProviderArgs> TransactionArguments { get; } = [];

    public IDbTransaction? GetActiveTransaction(ActiveTransactionProviderArgs args)
    {
        Record(args, TransactionArguments);
        return Transaction;
    }

    public Task<IDbTransaction> GetActiveTransactionAsync(ActiveTransactionProviderArgs args)
    {
        Record(args, TransactionArguments);
        return Task.FromResult(Transaction!);
    }

    public IDbConnection GetActiveConnection(ActiveTransactionProviderArgs args)
    {
        Record(args, ConnectionArguments);
        if (ConnectionFailure is not null)
        {
            throw ConnectionFailure;
        }

        return Connection;
    }

    public Task<IDbConnection> GetActiveConnectionAsync(ActiveTransactionProviderArgs args)
    {
        Record(args, ConnectionArguments);
        return ConnectionFailure is null
            ? Task.FromResult(Connection)
            : Task.FromException<IDbConnection>(ConnectionFailure);
    }

    private void Record(ActiveTransactionProviderArgs args, ICollection<ActiveTransactionProviderArgs> target)
    {
        if (RequireContextType)
        {
            _ = args["ContextType"];
        }

        target.Add(args);
    }
}

internal sealed class QueryRow
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

internal sealed class ScalarRow
{
    public int Value { get; set; }
}
