using System.Data.Common;
using System.Runtime.Loader;
using System.Security.Cryptography;
using Abp;
using Abp.AutoMapper;
using Abp.Dependency;
using Abp.ObjectMapping;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;
using Xunit.Abstractions;

namespace Unified.Mapping.Tests;

public sealed class AdapterTests(MappingFixture fixture, ITestOutputHelper output) : IClassFixture<MappingFixture>
{
    private readonly IObjectMapper _mapper = fixture.Scope.Resolve<IObjectMapper>();

    [Fact]
    public void CastleAndStaticEntryShareTheConfiguredMapper()
    {
        var engine = fixture.Scope.Resolve<IMapper>();
        var config = fixture.Scope.Resolve<IConfigurationProvider>();
        Assert.IsType<AutoMapperObjectMapper>(_mapper);
        Assert.Same(config, engine.ConfigurationProvider);
        config.AssertConfigurationIsValid();

#pragma warning disable CS0618 // 旧调用方仍通过静态入口新建及更新对象。
        Assert.Same(engine, AbpEmulateAutoMapper.Mapper);
        var customer = new Edit { Id = 7, Name = "初始" }.MapTo<Customer>();
        Assert.Equal((7, "初始"), (customer.Id, customer.Name));
        Assert.Same(customer, new Edit { Id = 7, Name = "更新" }.MapTo(customer));
        Assert.Equal("更新", customer.Name);
#pragma warning restore CS0618
    }

    [Fact]
    public void UpdateKeepsTheExistingObjectAndTenant()
    {
        var customer = new Customer { Id = 7, TenantId = 4, Name = "旧" };
        var result = _mapper.Map(new Edit { Id = 7, Name = "新", IsActive = true }, customer);
        Assert.Same(customer, result);
        Assert.Equal((7, 4, "新", true), (result.Id, result.TenantId, result.Name, result.IsActive));
    }

    [Fact]
    public void CollectionMatchesByKeyAndPreservesReferences()
    {
        var removed = new Customer { Id = 1 };
        var kept = new Customer { Id = 2, TenantId = 4, Name = "旧" };
        var customers = new List<Customer> { removed, kept };
        Edit[] changes = [new() { Id = 2, Name = "修改" }, new() { Id = 3, Name = "新增" }];

        Assert.Same(customers, _mapper.Map(changes, customers));
        Assert.DoesNotContain(removed, customers);
        Assert.Collection(customers, first =>
        {
            Assert.Same(kept, first);
            Assert.Equal((2, 4, "修改"), (first.Id, first.TenantId, first.Name));
        }, second => Assert.Equal((3, "新增"), (second.Id, second.Name)));
    }

    [Fact]
    public void ProjectToFiltersOrdersAndSelectsOnlyTheRequestedColumnsInSqlite()
    {
        var capture = new ProjectionCapture();
        using var db = new Customers(capture);
        db.Database.OpenConnection();
        db.Database.EnsureCreated();
        db.AddRange(
            new Customer { Id = 1, TenantId = 4, Name = "Zoe", IsActive = true },
            new Customer { Id = 2, TenantId = 4, Name = "Ada", IsActive = true },
            new Customer { Id = 3, TenantId = 4, Name = "Bea" },
            new Customer { Id = 4, TenantId = 5, Name = "Ian", IsActive = true });
        db.SaveChanges();
        db.ChangeTracker.Clear();

        var tenant = 4;
        var query = _mapper.ProjectTo<Summary>(db.Set<Customer>().AsNoTracking().TagWith(nameof(ProjectionCapture))
            .Where(c => c.TenantId == tenant && c.IsActive).OrderBy(c => c.Name));
        Assert.Collection(query.ToArray(),
            first => Assert.Equal((2, "Ada"), (first.Id, first.Label)),
            second => Assert.Equal((1, "Zoe"), (second.Id, second.Label)));
        var command = Assert.Single(capture.Commands);
        output.WriteLine(command.Sql);
        Assert.Equal(new[] { "Id", "Label" }, command.Columns);
    }

    [Fact]
    public void ConfiguredDepthAppliesToConstructorsAndDerivedTypes()
    {
        var node = new Node(1, new(2, new(3, null)));
        Assert.Equal(new NodeView(1, new(2, null)), _mapper.Map<NodeView>(node));
        object entry = new Special { Id = 1, Child = new Special { Id = 2, Child = new Special { Id = 3 } } };
        var parent = Assert.IsType<SpecialView>(_mapper.Map<EntryView>(entry));
        var child = Assert.IsType<SpecialView>(parent.Child);
        Assert.Equal((1, 2), (parent.Id, child.Id));
        Assert.Null(child.Child);
    }

    [Fact]
    public void AssemblyCheckRejectsAnotherInstanceEvenFromTheSameFile()
    {
        foreach (var name in new[] { "Abp", "Abp.AutoMapper", "AutoMapper", "AutoMapper.Collection" })
        {
            var assembly = SingleInstance(name);
            using var file = File.OpenRead(assembly.Location);
            output.WriteLine($"{assembly.FullName} {assembly.Location} {Convert.ToHexStringLower(SHA256.HashData(file))}");
        }

        var duplicate = new AssemblyLoadContext("duplicate-engine", isCollectible: true);
        try
        {
            var path = typeof(IMapper).Assembly.Location;
            duplicate.LoadFromAssemblyPath(path);
            var error = Assert.Throws<InvalidOperationException>(() => SingleInstance("AutoMapper"));
            Assert.Contains(path, error.Message);
            Assert.Contains("duplicate-engine", error.Message);
        }
        finally
        {
            duplicate.Unload();
        }
    }

    private static System.Reflection.Assembly SingleInstance(string name)
    {
        var matches = AssemblyLoadContext.All.SelectMany(c => c.Assemblies)
            .Where(a => string.Equals(a.GetName().Name, name, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (matches.Length != 1)
        {
            var paths = matches.Select(a => $"{AssemblyLoadContext.GetLoadContext(a)?.Name} @ {a.Location}");
            throw new InvalidOperationException($"{name} 预期加载一次，实际 {matches.Length} 次。{string.Join(", ", paths)}");
        }
        return matches[0];
    }

    private sealed class Customers(ProjectionCapture capture) : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder options) =>
            options.UseSqlite("Data Source=:memory:;Pooling=False").AddInterceptors(capture);

        protected override void OnModelCreating(ModelBuilder model) => model.Entity<Customer>();
    }

    private sealed class ProjectionCapture : DbCommandInterceptor
    {
        public List<(string Sql, string[] Columns)> Commands { get; } = [];

        public override DbDataReader ReaderExecuted(DbCommand command, CommandExecutedEventData eventData, DbDataReader result)
        {
            if (command.CommandText.StartsWith("-- " + nameof(ProjectionCapture), StringComparison.Ordinal))
            {
                Commands.Add((command.CommandText, Enumerable.Range(0, result.FieldCount).Select(result.GetName).ToArray()));
            }
            return result;
        }
    }
}

public sealed class MappingFixture : IDisposable
{
    private readonly IocManager _ioc = new();
    private readonly AbpBootstrapper _bootstrapper;
#pragma warning disable CS0618
    private readonly IMapper _previous = AbpEmulateAutoMapper.Mapper;
#pragma warning restore CS0618
    public IScopedIocResolver Scope { get; }

    public MappingFixture()
    {
        _bootstrapper = AbpBootstrapper.Create<MappingModule>(options => options.IocManager = _ioc);
        _bootstrapper.Initialize();
        Scope = _ioc.CreateScope();
    }

    public void Dispose()
    {
#pragma warning disable CS0618
        AbpEmulateAutoMapper.Mapper = _previous;
#pragma warning restore CS0618
        Scope.Dispose();
        _bootstrapper.Dispose();
        _ioc.Dispose();
    }
}
