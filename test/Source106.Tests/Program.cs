using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Linq.Dynamic.Core.Exceptions;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using Abp.Domain.Entities;
using Abp.HtmlSanitizer;
using Abp.HtmlSanitizer.Configuration;
using Abp.OpenTelemetry;
using Abp.Serilog;
using Castle.Windsor;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

if (args.Length != 3 || !Uri.TryCreate(args[0], UriKind.Absolute, out var endpoint) || !endpoint.IsLoopback)
    throw new ArgumentException("请使用 verify.py 提供本机接收端、开关和日志路径。");

var service = new QueryService();
var rows = new[] { new Row { Id = 1, Name = "b" }, new Row { Id = 2, Name = "a" },
    new Row { Id = 3, Name = "a" } }.AsQueryable();
if (service.Page(rows).Single().Id != 2 || service.Page(rows, "").Single().Id != 2)
    throw new Exception("多列排序、默认排序或分页不符");
if (service.Page(rows, "Name.ToUpper() asc, Id desc").Single().Id != 2)
    throw new Exception("字符串排序不符");
try
{
    service.Page(rows, "MissingProperty desc").ToList();
    throw new Exception("排序未拒绝不存在的字段");
}
catch (ParseException) { }

using (var db = new Queries())
{
    var sql = service.Page(db.Rows).ToQueryString();
    Console.WriteLine(sql);
    if (!sql.Contains("ORDER BY [r].[Name], [r].[Id] DESC") || !sql.Contains("OFFSET ") || !sql.Contains("FETCH NEXT "))
        throw new Exception("EF Core 未翻译排序和分页");
}

foreach (var keep in new[] { true, false })
{
    var dto = new Content();
    new Cleaner(new HtmlSanitizerConfiguration { KeepChildNodes = keep }).Clean(dto);
    if (dto.Body != (keep ? "<b>ok</b>child" : "<b>ok</b>") || dto.Raw != Content.Input)
        throw new Exception("清洗、子节点或跳过属性不符 " + dto.Body);
}

var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
config["OpenTelemetry:IsEnabled"] = args[1];
config["OpenTelemetry:Service:Name"] = "CandidateCheck";
config["OpenTelemetry:Service:Version"] = "106.test";
config["OpenTelemetry:Service:Instance"] = "isolated-local";
config["OpenTelemetry:Otlp:Endpoint"] = endpoint.AbsoluteUri;
config["OpenTelemetry:Otlp:Headers"] = "mode=local";
config["OpenTelemetry:Metrics:Source:0"] = "CandidateMeter";
config["Serilog:EventNames:0"] = "LocalEvent";
config["Serilog:WriteTo:0:Name"] = "File";
config["Serilog:WriteTo:0:Args:path"] = args[2];
using var container = new WindsorContainer();
using var logger = SerilogConfigurer.Configure(container, config);
logger.Information("LocalEvent");
var services = new ServiceCollection();
services.AddOpenTelemetrySetup(config, []);
using var provider = services.BuildServiceProvider();
var traces = provider.GetService<TracerProvider>();
var metrics = provider.GetService<MeterProvider>();
using var source = new ActivitySource("Abp.OpenTelemetry");
using (source.StartActivity("CandidateAction")) { }
using var meter = new Meter("CandidateMeter");
meter.CreateCounter<long>("candidate.requests").Add(1);
GlobalConfiguration.Configuration.UseInMemoryStorage();
using (var server = new BackgroundJobServer(new BackgroundJobServerOptions { WorkerCount = 1 }))
{
    BackgroundJob.Enqueue(() => CheckJob.Run("PrivateJobMarker"));
    await CheckJob.Done.Task.WaitAsync(TimeSpan.FromSeconds(15));
}
if (traces?.ForceFlush(5000) == false || metrics?.ForceFlush(5000) == false)
    throw new Exception("导出超时");
foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name is
         "System.Linq.Dynamic.Core" or "HtmlSanitizer" or "AngleSharp" or "AngleSharp.Css" or "OpenTelemetry.Instrumentation.Hangfire"))
    Console.WriteLine(assembly.FullName);
Console.WriteLine("查询、清洗、作业执行完成");

public static class CheckJob
{
    public static TaskCompletionSource Done { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public static void Run(string value)
    {
        if (value == "PrivateJobMarker") Done.TrySetResult();
    }
}

class Row : Entity
{
    public string Name { get; set; }
}

class Queries : DbContext
{
    public DbSet<Row> Rows => Set<Row>();
    protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlServer();
}

class QueryService() : CrudAppServiceBase<Row, EntityDto, int, PagedAndSortedResultRequestDto, EntityDto, EntityDto>(null)
{
    public IQueryable<Row> Page(IQueryable<Row> query, string order = "Name asc, Id desc")
    {
        var input = new PagedAndSortedResultRequestDto { Sorting = order, SkipCount = 1, MaxResultCount = 1 };
        return ApplyPaging(ApplySorting(query, input), input);
    }
}

class Content
{
    public const string Input = "<b onclick='ignore()'>ok</b><unknown>child</unknown>";
    public string Body { get; set; } = Input;
    [DisableHtmlSanitizer] public string Raw { get; set; } = Input;
}

class Cleaner(HtmlSanitizerConfiguration settings) : HtmlSanitizerBase(settings, new Ganss.Xss.HtmlSanitizer())
{
    public void Clean(Content value) => SanitizeObject(value);
}
