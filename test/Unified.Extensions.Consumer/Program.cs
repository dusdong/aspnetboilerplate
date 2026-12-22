using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using Abp;
using Abp.Dependency;
using Abp.Modules;
#if MAPPING
using AutoMapper;
using Abp.AutoMapper;
using Abp.Extensions;
using Abp.Helpers;
using Abp.ComponentModel;
using System.Globalization;
#elif SUGAR
using Abp.Domain.Entities;
using Abp.SqlSugar;
using Abp.SqlSugar.Configuration;
using Abp.SqlSugar.Repositories;
using System.Data.Common;
using Castle.Core.Logging;
using Microsoft.Data.Sqlite;
#else
using Abp.AspNetCore;
using Abp.AspNetCore.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
#endif

#if WEB || INFRA
var services = new ServiceCollection();
services.AddLogging();
services.AddControllers();
services.AddAntiforgery();
var provider = services.AddAbp<ProbeModule>();
using var bootstrapper = provider.GetRequiredService<AbpBootstrapper>();
#else
using var bootstrapper = AbpBootstrapper.Create<ProbeModule>();
#endif
bootstrapper.Initialize();
using var scope = IocManager.Instance.CreateScope();

#if MAPPING
var mapper = scope.Resolve<IMapper>();
mapper.ConfigurationProvider.AssertConfigurationIsValid();
var date = new DateTime(2025, 2, 3, 14, 5, 6);
const string text = "2025-02-03 14:05:06";
var target = new Target { Preserve = "原值" };
if (mapper.Map<bool, int>(true) != 1 || mapper.Map<bool, int>(false) != 0 ||
    !mapper.Map<int, bool>(1) || mapper.Map<int, bool>(2) ||
    mapper.Map<bool, string>(false) != "0" || mapper.Map<bool, string>(true) != "1" ||
    !mapper.Map<string, bool>("1") || mapper.Map<string, bool>("0") ||
    mapper.Map<DateTime, string>(date) != text || mapper.Map<string, DateTime>(text) != date ||
    mapper.Map<DateTime?, string>(date) != text || mapper.Map<string, DateTime?>(text) != date ||
    mapper.Map<string, DateTime?>(null) != null ||
    !ReferenceEquals(target, mapper.Map(new Input { Flag = true }, target)) ||
    target.Flag != 1 || target.Preserve != "原值")
{
    throw new InvalidOperationException("扩展映射的转换、更新或忽略成员失败。");
}

var french = CultureInfo.GetCultureInfo("fr-FR");
var numbers = CommonHelper.GetNopCustomTypeConverter(typeof(List<decimal>));
var encoded = numbers.ConvertTo(null, french, new List<decimal> { 1.25m, 2.5m }, typeof(string));
if (!Equals(encoded, "1.25,2.5") ||
    (List<decimal>)numbers.ConvertFrom(null, french, encoded) is not [1.25m, 2.5m] ||
    numbers.IsValid("1,,2") ||
    CommonHelper.To<List<string>>(" a , , b ") is not ["a", "", "b"] ||
    CommonHelper.To<List<int>>("") is not [] ||
    !Equals(CommonHelper.To("1,25", typeof(decimal), french), 1.25m))
{
    throw new InvalidOperationException("设置列表的固定格式、空项或显式区域转换失败。");
}

var custom = new DelimitedIntegers();
if (!custom.CanConvertFrom(typeof(string)) || custom.LastInput != typeof(string).FullName ||
    (List<int>)custom.ConvertFromInvariantString("7;8") is not [7, 8] || custom.LastInput != "7;8" ||
    !custom.UsesIntegerConverter)
{
    throw new InvalidOperationException("列表转换器的派生类未参与类型判断或解析。");
}

CommonHelper.SetProperty(target, nameof(Target.Flag), "7");
if (target.Flag != 7 ||
    CommonHelper.EnsureSubscriberEmailOrThrow("  a+b@example.org  ") != "a+b@example.org" ||
    CommonHelper.IsValidEmail("a..b@example.org") ||
    CommonHelper.EnsureMaximumLength("abcd", 2, "...") != "ab..." ||
    CommonHelper.EnsureNumericOnly("A1-２") != "1２" ||
    CommonHelper.ConvertEnum("DayOfWeek") != " Day Of Week" ||
    CommonHelper.GetDifferenceInYears(new DateTime(2020, 2, 29), new DateTime(2021, 2, 28)) != 0)
{
    throw new InvalidOperationException("扩展属性赋值、邮箱、字符串或闰日边界检查失败。");
}
#elif SUGAR
using var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();
using var transaction = connection.BeginTransaction();
var factory = scope.Resolve<ISqlSugarClientFactory>();
var repository = new RepositoryProbe();
var configuration = scope.Resolve<IAbpSqlSugarConfiguration>();
using var sqlServer = new Microsoft.Data.SqlClient.SqlConnection("Server=unused.invalid;Pooling=false");
using var postgres = new Npgsql.NpgsqlConnection("Host=unused.invalid;Pooling=false");
CheckProvider(sqlServer, SqlSugar.DbType.SqlServer, "SqlServerProvider");
CheckProvider(postgres, SqlSugar.DbType.PostgreSQL, "PostgreSQLProvider");
using var db = factory.CreateClient<Record, int>(connection, transaction,
    configuration, NullLogger.Instance, (_, _) => { }, repository.Infer, _ => { });
if (db.Ado.GetType().Name != "SqliteProvider" || !ReferenceEquals(db.Ado.Connection, connection) ||
    !ReferenceEquals(db.Ado.Transaction, transaction) || db.Ado.CommandTimeOut != configuration.CommandTimeout)
    throw new InvalidOperationException("SQLite 提供程序、连接、事务或超时不一致。");
db.Ado.ExecuteCommand("create table sample(id integer primary key)");
db.Ado.ExecuteCommand("insert into sample values(17)");
if (db.Ado.GetInt("select id from sample") != 17)
    throw new InvalidOperationException("SqlSugar 未读回测试记录。");
db.Ado.RollbackTran();
if (db.Ado.GetInt("select count(*) from sqlite_master where name='sample'") != 0)
    throw new InvalidOperationException("SqlSugar 建表事务未回滚。");
// 非默认配置应跳过推断，即使该连接类型已缓存。
using var configured = factory.CreateClient<Record, int>(postgres, null,
    new AbpSqlSugarConfiguration { DbType = SqlSugar.DbType.PostgreSQL }, NullLogger.Instance,
    (_, _) => { }, _ => throw new InvalidOperationException("配置未优先。"), _ => { });
if (configured.Ado.GetType().Name != "PostgreSQLProvider")
    throw new InvalidOperationException("显式 PostgreSQL 配置未生效。");

void CheckProvider(DbConnection external, SqlSugar.DbType expected, string providerName)
{
    using var client = factory.CreateClient<Record, int>(external, null,
        configuration, NullLogger.Instance, (_, _) => { }, repository.Infer, _ => { });
    if (client.CurrentConnectionConfig.DbType != expected || client.Ado.GetType().Name != providerName ||
        !ReferenceEquals(client.Ado.Connection, external) ||
        client.Queryable<Record>().Where(r => r.Id == 17).ToSql().Value.Count == 0 ||
        external.State != System.Data.ConnectionState.Closed)
        throw new InvalidOperationException($"连接类型推断或离线查询失败，预期 {expected}。");
}
#elif WEB
var action = new Microsoft.AspNetCore.Mvc.ActionContext(
    new Microsoft.AspNetCore.Http.DefaultHttpContext(), new Microsoft.AspNetCore.Routing.RouteData(),
    new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());
var error = new Microsoft.AspNetCore.Mvc.Filters.ExceptionContext(action, []) { Exception = new Exception("probe") };
new Abp.Web.MVC.HandleJsonExceptionAttribute().OnException(error);
if (!error.ExceptionHandled || action.HttpContext.Response.StatusCode != 500)
    throw new InvalidOperationException("异常过滤器未处理请求。");
#elif INFRA
var assembly = typeof(AbpInfrastructureModule).Assembly;
var settings = scope.Resolve<AbpAspNetCoreConfiguration>().ControllerAssemblySettings;
if (settings.Count(s => s.Assembly == assembly && s.ModuleName == "infrastructure") != 1 ||
    scope.Resolve<ApplicationPartManager>().ApplicationParts.OfType<AssemblyPart>().Count(p => p.Assembly == assembly) != 1)
    throw new InvalidOperationException("基础设施控制器注册不唯一。");
#endif

var loaded = AssemblyLoadContext.All.SelectMany(context => context.Assemblies)
    .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
    .Select(a => new
    {
        Name = a.GetName().Name, Version = a.GetName().Version.ToString(),
        Context = AssemblyLoadContext.GetLoadContext(a).Name, Path = a.Location,
        Sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(a.Location)))
    }).ToArray();
Console.WriteLine(JsonSerializer.Serialize(new { Environment.ProcessId, Environment.Version, loaded }));

#if MAPPING
public sealed class DelimitedIntegers : GenericListTypeConverter<int>
{
    public string LastInput { get; private set; }
    public bool UsesIntegerConverter => typeConverter is System.ComponentModel.Int32Converter;

    protected override string[] GetStringArray(string input)
    {
        LastInput = input;
        return base.GetStringArray(input.Replace(';', ','));
    }
}

public sealed class Input { public bool Flag { get; set; } }
public sealed class Target { public int Flag { get; set; } public string Preserve { get; set; } }
[DependsOn(typeof(AbpExtensionModule))]
#elif SUGAR
public sealed class Record : Entity { }

// 只调用仓储的连接类型推断，不创建工作单元。
public sealed class RepositoryProbe() : SqlSugarRepositoryBase<Record, int>(null, null, null, null)
{
    public SqlSugar.DbType Infer(DbConnection connection) => GetDbType(connection);
}
[DependsOn(typeof(AbpSqlSugarModule))]
#elif WEB
[DependsOn(typeof(AbpWebExtensionModule))]
#elif INFRA
[DependsOn(typeof(AbpAspNetCoreModule), typeof(AbpInfrastructureModule))]
#endif
public sealed class ProbeModule : AbpModule
{
    public override void PreInitialize()
    {
        Configuration.BackgroundJobs.IsJobExecutionEnabled = false;
#if MAPPING
        Configuration.Modules.AbpAutoMapper().Configurators.Add(cfg =>
            cfg.CreateMap<Input, Target>().Ignore(t => t.Preserve));
#endif
    }
}
