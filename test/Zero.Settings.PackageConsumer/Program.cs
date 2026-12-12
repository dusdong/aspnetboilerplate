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
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
using var app = AbpBootstrapper.Create<ProbeModule>();
app.Initialize();
using var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();
var repository = new SqlSugarRepositoryBase<Setting>(
    new TransactionProvider(connection), IocManager.Instance.Resolve<ICurrentUnitOfWorkProvider>(),
    new SqlSugarActionFilterExecuter([]), new SqlSugarQueryFilterExecuter([]));
repository.Ado.ExecuteCommand("""
    CREATE TABLE Setting (
        Id INTEGER PRIMARY KEY AUTOINCREMENT, TenantId INTEGER, Name TEXT COLLATE NOCASE,
        Value TEXT, StoreId INTEGER, StoreName TEXT, UNIQUE(Name, StoreId, StoreName))
    """);
var service = new SettingService(IocManager.Instance.Resolve<ICacheManager>(), repository);
var settings = new ProbeSettings
{
    Amounts = [1.25m, 2.75m], Keys = [3, 5], Names = ["alpha", "beta"],
    Day = DayOfWeek.Tuesday, Details = new Details { Code = 73 }
};
service.SaveSetting(settings, 7);
service.SetSetting("ProbeSettings.Day", DayOfWeek.Friday, 7);
service.SetSetting("ProbeSettings.Invalid", "invalid", 7);
var amounts = repository.Ado.GetString("SELECT Value FROM Setting WHERE Name='probesettings.amounts'");
if (amounts != "1.25,2.75" || service.GetSettingByKey<int>("missing", -1, 7) != -1 ||
    CommonHelper.To<DayOfWeek>(5) != DayOfWeek.Friday ||
    CommonHelper.GetNopCustomTypeConverter(typeof(List<int>)).IsValid("1,bad"))
{
    throw new InvalidOperationException("固定区域格式、缺失值、整数转枚举或非法列表检查失败");
}

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
var loaded = service.LoadSetting<ProbeSettings>(7);
if (!loaded.Amounts.SequenceEqual(settings.Amounts) || !loaded.Keys.SequenceEqual(settings.Keys) ||
    !loaded.Names.SequenceEqual(settings.Names) || loaded.Day != DayOfWeek.Friday ||
    loaded.Invalid != 42 || loaded.Details?.Code != 73)
{
    throw new InvalidOperationException("设置写入后列表、枚举、无效值默认值或 JSON 对象读回不一致");
}
Console.WriteLine("设置验证通过，覆盖 SQLite 插入和更新、跨区域列表、枚举、无效输入与 JSON 回退。");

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
