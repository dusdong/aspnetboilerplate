using System;
using Abp.Dapper_Extensions;
using Abp.Dapper_Extensions.Mapper;
using Abp.Dapper_Extensions.Sql;
using Abp.Dapper.Tests.Mappings;
using Xunit;

namespace Abp.Dapper.Tests;

public class IdentityInsert_Tests
{
    [Fact]
    public void Identity_column_is_bound_only_when_requested()
    {
        var generator = new SqlGeneratorImpl(new DapperExtensionsConfiguration());
        var map = new ProductMap();
        Assert.DoesNotContain("[Id]", generator.Insert(map));

        var insert = generator.InsertWithIdentity(map, out var columns);
        var key = Assert.Single(columns, column => column.Property.KeyType == KeyType.Identity);
        Assert.Contains("[Id]", insert);
        Assert.Contains(key.SimpleAlias, insert);
        Assert.DoesNotContain("[Id]", generator.Insert(map));
    }

    [Fact]
    public void Explicit_identity_insert_requires_sql_server()
    {
        var config = new DapperExtensionsConfiguration(typeof(AutoClassMapper<>), null, new SqliteDialect());
        var generator = new SqlGeneratorImpl(config);
        Assert.Throws<NotSupportedException>(() => generator.InsertWithIdentity(new ProductMap(), out _));
    }
}
