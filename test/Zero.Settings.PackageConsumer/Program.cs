using System.Data;
using System.Globalization;
using Abp;
using Abp.Data;
using Abp.Dependency;
using Abp.Domain.Uow;
using Abp.Helpers;
using Abp.Infrastructure.Settings;
using Abp.Modules;
using Abp.Runtime.Caching;
using Abp.SqlSugar.Filters.Action;
using Abp.SqlSugar.Filters.Query;
using Abp.SqlSugar.Repositories;
using Microsoft.Data.Sqlite;

// 用小数逗号区域写入，核实库内使用固定格式。在首次读回前不填充缓存。
if (args is not ([] or ["write", _] or ["read", _]))
    throw new ArgumentException("无参使用内存库，跨进程验证请传 write 或 read 及独立数据库路径。");
var reading = args is ["read", _];
var connectionString = new SqliteConnectionStringBuilder
{
    DataSource = args.Length == 0 ? ":memory:" : args[1],
    Mode = reading ? SqliteOpenMode.ReadOnly : SqliteOpenMode.ReadWriteCreate
};
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
using var app = AbpBootstrapper.Create<ProbeModule>();
app.Initialize();
using var connection = new SqliteConnection(connectionString.ToString());
connection.Open();
var repository = new SqlSugarRepositoryBase<Setting>(
    new TransactionProvider(connection), IocManager.Instance.Resolve<ICurrentUnitOfWorkProvider>(),
    new SqlSugarActionFilterExecuter([]), new SqlSugarQueryFilterExecuter([]));
var service = new SettingService(IocManager.Instance.Resolve<ICacheManager>(), repository);
var settings = new ProbeSettings
{
    Amounts = [1.25m, 2.75m], Keys = [3, 5], Names = ["alpha", "beta"],
    Day = DayOfWeek.Tuesday, Details = new Details { Code = 73 }
};
if (!reading)
{
    repository.Ado.ExecuteCommand("""
        CREATE TABLE Setting (
            Id INTEGER PRIMARY KEY AUTOINCREMENT, TenantId INTEGER, Name TEXT COLLATE NOCASE,
            Value TEXT, StoreId INTEGER, StoreName TEXT, UNIQUE(Name, StoreId, StoreName))
        """);
    service.SaveSetting(settings, 7);
    service.SetSetting("ProbeSettings.Day", DayOfWeek.Friday, 7);
    service.SetSetting("ProbeSettings.Invalid", "invalid", 7);
}
var amounts = repository.Ado.GetString("SELECT Value FROM Setting WHERE Name='probesettings.amounts'");
if (amounts != "1.25,2.75" || service.GetSettingByKey<int>("missing", -1, 7) != -1 ||
    CommonHelper.To<DayOfWeek>(5) != DayOfWeek.Friday ||
    CommonHelper.GetNopCustomTypeConverter(typeof(List<int>)).IsValid("1,bad"))
{
    throw new InvalidOperationException("固定区域格式、缺失值、整数转枚举或非法列表检查失败");
}

if (args is ["write", _])
{
    Console.WriteLine("已写入并更新合成设置。");
    return;
}
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
var loaded = service.LoadSetting<ProbeSettings>(7);
if (!loaded.Amounts.SequenceEqual(settings.Amounts) || !loaded.Keys.SequenceEqual(settings.Keys) ||
    !loaded.Names.SequenceEqual(settings.Names) || loaded.Day != DayOfWeek.Friday ||
    loaded.Invalid != 42 || loaded.Details?.Code != 73)
{
    throw new InvalidOperationException("设置写入后列表、枚举、无效值默认值或 JSON 对象读回不一致");
}
Console.WriteLine(reading ? "已从只读库核实跨进程设置。" : "设置验证通过，覆盖 SQLite 插入和更新、跨区域列表、枚举、无效输入与 JSON 回退。");

public class ProbeModule : AbpModule
{
    public override void PreInitialize() => Configuration.BackgroundJobs.IsJobExecutionEnabled = false;
}

public class ProbeSettings : ISettings
{
    public List<decimal> Amounts { get; set; } = [];
    public List<int> Keys { get; set; } = [];
    public List<string> Names { get; set; } = [];
    public DayOfWeek Day { get; set; }
    public int Invalid { get; set; } = 42;
    public Details Details { get; set; }
}

public class Details
{
    public int Code { get; set; }
}

sealed class TransactionProvider(IDbConnection connection) : IActiveTransactionProvider
{
    public IDbConnection GetActiveConnection(ActiveTransactionProviderArgs args) => connection;
    public IDbTransaction GetActiveTransaction(ActiveTransactionProviderArgs args) => null;
    public Task<IDbConnection> GetActiveConnectionAsync(ActiveTransactionProviderArgs args) => Task.FromResult(connection);
    public Task<IDbTransaction> GetActiveTransactionAsync(ActiveTransactionProviderArgs args) => Task.FromResult<IDbTransaction>(null);
}
