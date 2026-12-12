#if LOGGING
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using Abp.MultiTenancy;
using Abp.Runtime.Session;
using Abp.Serilog;
using Castle.Facilities.Logging;
using Castle.LoggingFacility.MsLogging;
using Microsoft.Extensions.Logging;
using Castle.Windsor;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Serilog.Core;
using Serilog.Events;
using Factory = Castle.Core.Logging.ILoggerFactory;

internal static class LoggingTests
{
    private const string Secret = "PRIVATE_57";
    private static void Check(bool ok, string label)
    {
        if (!ok) throw new InvalidOperationException(label);
    }

    public static async Task Run()
    {
        var root = Directory.CreateTempSubdirectory().FullName;
        var original = Console.Out;
        var buffer = new StringWriter();
        try
        {
            Console.SetOut(buffer);
            var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
            var path = Path.Combine(root, "events.log");
            config["Serilog:WriteTo:local:Name"] = "File";
            config["Serilog:WriteTo:local:Args:path"] = path;
            config["Serilog:WriteTo:1"] = "Console";
            config["Serilog:MinimumLevel:Default"] = "Debug";
            config["Serilog:MinimumLevel:Override:Microsoft"] = "Warning";
            config["Serilog:EventNames:0"] = "CheckoutAccepted";
            config["OpenTelemetry:IsEnabled"] = "false";
            config["OpenTelemetry:Otlp:Endpoint"] = "http://127.0.0.1:1";
            using (var container = new WindsorContainer())
            {
                SerilogConfigurer.Configure(container, config);
                Reject(container, config);
                var factory = container.Resolve<Factory>();
                factory.Create("Microsoft.Test").Info("CheckoutAccepted");
                factory.Create("Demo").Info("CheckoutAccepted");
                Check(container.Kernel.GetFacilities().OfType<LoggingFacility>().Count() == 1, "设施重复");
            }
            using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
            Check(File.ReadAllLines(path).Length == 1 && File.ReadAllText(path).Contains("CheckoutAccepted") &&
                buffer.ToString() == File.ReadAllText(path), "Castle 标记或目的地计数错误");
            File.Delete(path);
            buffer.GetStringBuilder().Clear();
            using (var fallback = new WindsorContainer())
            {
                fallback.AddFacility<LoggingFacility>(f => f.LogUsing(new Castle.Core.Logging.NullLogFactory()));
                Reject(fallback, config);
            }
            using (var invalid = new WindsorContainer())
            {
                config["Serilog:Console:IsEnabled"] = "true";
                Reject(invalid, config);
                config["Serilog:Console:IsEnabled"] = "false";
                config["Serilog:WriteTo:secondary:Name"] = "File";
                config["Serilog:WriteTo:secondary:Args:path"] = Path.Combine(root, ".", "events.log");
                Reject(invalid, config);
                Check(!File.Exists(path), "无效配置打开文件");
                config["Serilog:WriteTo:secondary:Args:path"] = Path.Combine(root, "extra.log");
            }

            using (var startup = new WindsorContainer())
            {
                config["Serilog:WriteTo:secondary:Args:rollingInterval"] = "invalid";
                try
                {
                    SerilogConfigurer.Configure(startup, config);
                    throw new Exception("未拒绝错误滚动周期");
                }
                catch (InvalidOperationException ex) when (ex.Message.Contains("rollingInterval")) { }
                using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                config["Serilog:WriteTo:secondary:Args:rollingInterval"] = "Infinite";
            }

            using (var host = new WindsorContainer())
            {
                SerilogConfigurer.Configure(host, config);
                using var bridge = LoggerFactory.Create(_ => { });
                bridge.AddCastleLogger(host.Resolve<Factory>());
                bridge.CreateLogger("Demo").LogInformation("CheckoutAccepted");
            }
            Check(File.ReadAllLines(path).Length == 1 && File.ReadAllText(path).Contains("CheckoutAccepted"),
                "宿主桥接失败");
            File.Delete(path);
            File.Delete(Path.Combine(root, "extra.log"));
            buffer.GetStringBuilder().Clear();

            using (var rolling = new WindsorContainer())
            {
                var settings = new ConfigurationBuilder().AddInMemoryCollection().Build();
                settings["Serilog:WriteTo:0:Name"] = "File";
                settings["Serilog:WriteTo:0:Args:path"] = Path.Combine(root, "rolling-.log");
                settings["Serilog:WriteTo:0:Args:rollingInterval"] = "Day";
                settings["Serilog:WriteTo:0:Args:shared"] = "true";
                settings["Serilog:WriteTo:0:Args:rollOnFileSizeLimit"] = "true";
                settings["Serilog:WriteTo:0:Args:retainedFileCountLimit"] = "30";
                settings["Serilog:WriteTo:0:Args:outputTemplate"] = Secret;
                settings["Serilog:WriteTo:1:Name"] = "Seq";
                SerilogConfigurer.Configure(rolling, settings);
                rolling.Resolve<Factory>().Create("Demo").Info(Secret);
            }
            var rolled = File.ReadAllLines(Directory.GetFiles(root, "rolling-*.log").Single()).Single();
            Check(rolled.Contains("ApplicationLog") && !rolled.Contains(Secret), "原滚动配置或模板过滤失败");

            var capture = new Capture();
            await Requests(config, capture, false);
            config["Serilog:SyntheticIdentity"] = "true";
            await Requests(config, capture, true);
            var lines = File.ReadAllLines(path);
            Check(lines.Length == 14 && lines.Order().SequenceEqual(File.ReadAllLines(Path.Combine(root, "extra.log")).Order()) &&
                lines.Order().SequenceEqual(buffer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Order()) &&
                !buffer.ToString().Contains(Secret), "文件或控制台泄漏或重复");
            Check(capture.Events.Count == lines.Length, "模拟导出数量");
            foreach (var line in lines)
            {
                var row = JsonDocument.Parse(line).RootElement;
                if (row.TryGetProperty("Route", out _))
                    Check(row.GetProperty("@tr").GetString().Length == 32 && row.GetProperty("@sp").GetString().Length == 16, "本地关联");
            }
            Check(capture.Events.All(e => e.Exception == null && !e.RenderMessage().Contains(Secret) &&
                !e.MessageTemplate.Text.Contains(Secret) && e.Properties.All(p => !p.ToString().Contains(Secret))), "导出泄漏");

            var slow = new Slow();
            var owner = new WindsorContainer();
            Pipeline.Configure(owner, config, slow);
            var watch = Stopwatch.StartNew();
            owner.Dispose();
            Check(watch.Elapsed < TimeSpan.FromSeconds(4) && slow.Started, "关闭超时");
            slow.Release();
            Check(slow.Done.Wait(3000), "未完成清理");
            original.WriteLine("Castle 单一设施、冲突、释放、并发身份、异常及三类输出通过，14 条事件逐目标核对。");
        }
        finally
        {
            Console.SetOut(original);
            Directory.Delete(root, true);
        }
    }

    private static void Reject(WindsorContainer container, IConfigurationRoot config)
    {
        try { SerilogConfigurer.Configure(container, config); }
        catch (InvalidOperationException) { return; }
        throw new InvalidOperationException("未拒绝重复目标或设施");
    }

    private static async Task Requests(IConfigurationRoot config, Capture capture, bool synthetic)
    {
        using var container = new WindsorContainer();
        using var logger = Pipeline.Configure(container, config, capture);
        using var provider = new ServiceCollection().AddSingleton(container.Resolve<Factory>()).BuildServiceProvider();
        var barrier = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var count = 0;
        async Task Invoke(int id)
        {
            using var activity = new Activity("test").Start();
            var context = new DefaultHttpContext { RequestServices = provider };
            context.SetEndpoint(new RouteEndpoint(_ => Task.CompletedTask, RoutePatternFactory.Parse("/orders/{id}"), 0, null, "demo"));
            context.Request.Path = "/orders/" + Secret;
            context.Request.Method = "POST";
            context.Request.QueryString = new QueryString("?token=" + Secret);
            context.Request.Headers.Authorization = Secret;
            context.Request.Headers.Referer = Secret;
            context.Request.Body = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(Secret));
            if (id > 0)
                context.User = new ClaimsPrincipal(new ClaimsIdentity([], "test"));
            var options = new AbpAspNetCoreSerilogOptions();
            options.EnricherPropertyNames.TenantId = "Tenant";
            var middleware = new AbpSerilogMiddleware(Options.Create(options), new Session(id));
            try
            {
                await middleware.InvokeAsync(context, async _ =>
                {
                    if (Interlocked.Increment(ref count) == 3) barrier.SetResult();
                    await barrier.Task.WaitAsync(TimeSpan.FromSeconds(5));
                    var sql = (SqlException)Activator.CreateInstance(typeof(SqlException),
                        BindingFlags.NonPublic | BindingFlags.Instance, null,
                        [Secret, Activator.CreateInstance(typeof(SqlErrorCollection), true), new Exception(Secret), Guid.NewGuid()], null);
                    var exception = new DbUpdateException(Secret, sql);
                    exception.Data["sql"] = Secret;
                    using var scope = Serilog.Context.LogContext.PushProperty("Leak", Secret);
                    logger.ForContext("UserId", Secret).Error(exception, "SELECT " + Secret + " {Parameter}", Secret);
                    if (id == 2) throw exception;
                });
                Check(id != 2, "异常丢失");
            }
            catch (DbUpdateException) when (id == 2) { }
            var pair = capture.Events.Where(e => e.TraceId == activity.TraceId).ToArray();
            Check(pair.Length == 2 && pair.All(e => e.SpanId == activity.SpanId &&
                Value(e, "Route") == "/orders/{id}" && Value(e, "Method") == "POST"), "请求关联");
            foreach (var item in pair)
            {
                Check(Value(item, "Tenant") == (synthetic && id > 0 ? id.ToString() : null) &&
                    Value(item, "UserId") == (synthetic && id > 0 ? (100 + id).ToString() : null) &&
                    Value(item, "ImpersonatorUserId") == (synthetic && id == 2 ? "201" : null) &&
                    Value(item, "ImpersonatorTenantId") == (synthetic && id == 2 ? "11" : null), "身份串扰");
            }
            var error = pair.Single(e => Value(e, "EventName") == "ApplicationError");
            Check(Value(error, "SqlNumber") == "0" && Value(error, "Operation") == "Update" &&
                Value(error, "ExceptionType") == typeof(DbUpdateException).FullName, "异常诊断丢失");
            Check(Value(pair.Single(e => Value(e, "EventName") == "HttpRequestCompleted"), "StatusClass") ==
                (id == 2 ? "5xx" : "2xx"), "状态类别");
        }
        await Task.WhenAll(Invoke(1), Invoke(0), Invoke(2));
        logger.Information("After");
        Check(!capture.Events.Last().Properties.ContainsKey("Route"), "作用域未释放");
        var excluded = new AbpSerilogMiddleware(Options.Create(new AbpAspNetCoreSerilogOptions()), new Session(1));
        foreach (var path in new[] { "/health", "/static/app.js", "/app.css" })
        {
            var ctx = new DefaultHttpContext { RequestServices = provider };
            ctx.Request.Path = path;
            await excluded.InvokeAsync(ctx, _ => { logger.Information("CheckoutAccepted"); return Task.CompletedTask; });
        }
    }

    private static string Value(LogEvent item, string key) =>
        (item.Properties.GetValueOrDefault(key) as ScalarValue)?.Value?.ToString();

    private sealed class Session(int id) : IAbpSession
    {
        public long? UserId => 100 + id;
        public int? TenantId => id;
        public long? ImpersonatorUserId => id == 2 ? 201 : null;
        public int? ImpersonatorTenantId => 11;
        public MultiTenancySides MultiTenancySide => MultiTenancySides.Tenant;
        public IDisposable Use(int? tenantId, long? userId) => throw new NotSupportedException();
    }

    private sealed class Capture : ILogEventSink
    {
        internal ConcurrentQueue<LogEvent> Events { get; } = new();
        public void Emit(LogEvent item) => Events.Enqueue(item);
    }

    private sealed class Slow : ILogEventSink, IDisposable
    {
        private readonly ManualResetEventSlim _gate = new();
        internal readonly ManualResetEventSlim Done = new();
        internal volatile bool Started;
        public void Emit(LogEvent item) { }
        public void Release() => _gate.Set();
        public void Dispose()
        {
            Started = true;
            _gate.Wait(6000);
            Done.Set();
        }
    }
}
#endif
