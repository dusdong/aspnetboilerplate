using System.Globalization;
using System.Xml;
using Abp;
using Abp.Domain.Entities;
using Abp.SqlSugar.Configuration;
using Abp.Web.MVC;
using Abp.WebApi.Controllers.Binders;
using Castle.Core.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Primitives;

using var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();
using var transaction = connection.BeginTransaction();
var factory = new SqlSugarClientFactory();
using var db = factory.CreateClient<Probe, int>(
    connection, transaction, new AbpSqlSugarConfiguration { CommandTimeout = 7 },
    NullLogger.Instance, (_, _) => { }, _ => SqlSugar.DbType.Sqlite, _ => { });
if (!ReferenceEquals(connection, db.Ado.Connection) ||
    !ReferenceEquals(transaction, db.Ado.Transaction) || db.Ado.CommandTimeOut != 7)
{
    throw new InvalidOperationException("工作单元连接、事务或超时不一致");
}

db.Ado.ExecuteCommand("create table probe (id integer primary key, value text not null)");
db.Ado.ExecuteCommand("insert into probe values (1, @value)", new { value = "du" });
if (db.Ado.GetString("select value from probe where id=1") != "du")
{
    throw new InvalidOperationException("SqlSugar 事务内写入读回失败");
}
db.Ado.RollbackTran();
if (db.Ado.GetInt("select count(*) from sqlite_master where name='probe'") != 0)
{
    throw new InvalidOperationException("建表事务尚未回滚");
}

var assembly = typeof(AbpInfrastructureModule).Assembly;
using var resource = assembly.GetManifestResourceStream("Abp.Localization.Infrastructure.Infrastructure.xml")
    ?? throw new InvalidOperationException("未找到 Infrastructure 本地化资源");
var xml = new XmlDocument();
xml.Load(resource);
if (xml.DocumentElement?.LocalName != "localizationDictionary")
{
    throw new InvalidOperationException("Infrastructure 本地化 XML 无效");
}

var action = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
var exception = new ExceptionContext(action, new List<IFilterMetadata>()) { Exception = new Exception("probe") };
new HandleJsonExceptionAttribute().OnException(exception);
if (!exception.ExceptionHandled || action.HttpContext.Response.StatusCode != 500 ||
    exception.Result is not JsonResult { Value: "probe" })
{
    throw new InvalidOperationException("异常过滤器未返回预期的 HTTP 500 和消息");
}

await CheckDate(typeof(DateTime), "1000", DateTime.UnixEpoch.AddSeconds(1).ToLocalTime(), true);
await CheckDate(typeof(DateTime?), "undefined", null, true);
await CheckDate(typeof(DateTime), "null", null, false);
Console.WriteLine($"通过 {typeof(AbpWebExtensionModule).Assembly.GetName().Name}、{typeof(AbpExtensionModule).Assembly.GetName().Name}、{typeof(SqlSugarClientFactory).Assembly.GetName().Name} 和 {assembly.GetName().Name} 的包消费测试。");

static async Task CheckDate(Type modelType, string input, DateTime? expected, bool shouldBind)
{
    var context = new DefaultModelBindingContext
    {
        ModelName = "date",
        ModelMetadata = new EmptyModelMetadataProvider().GetMetadataForType(modelType),
        ModelState = new ModelStateDictionary(),
        ValueProvider = new QueryStringValueProvider(BindingSource.Query,
            new QueryCollection(new Dictionary<string, StringValues> { ["date"] = input }),
            CultureInfo.InvariantCulture)
    };
    await new ConvertDateTimeModelBinder().BindModelAsync(context);
    if (context.Result.IsModelSet != shouldBind || !Equals(context.Result.Model, expected) ||
        (context.ModelState.ErrorCount == 0) != shouldBind)
    {
        throw new InvalidOperationException($"绑定 {input} 到 {modelType.Name} 的结果不符");
    }
}

public class Probe : Entity { }
