using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Serilog.Core;
using Serilog.Events;
using Serilog.Parsing;
using Abp.Runtime.Session;

namespace Abp.Serilog;

internal sealed class RequestLog
{
    internal static readonly AsyncLocal<RequestLog> Current = new();
    private readonly Dictionary<string, object> _identity = new();
    private volatile HttpContext _context;
    private bool _failed;

    internal RequestLog(HttpContext context, AbpAspNetCoreSerilogOptions.AllEnricherPropertyNames keys, IAbpSession session)
    {
        _context = context;
        if (context.User.Identity?.IsAuthenticated != true || session.UserId is not long user)
            return;
        _identity.Add(keys.UserId, user);
        if (session.TenantId is int tenant)
            _identity.Add(keys.TenantId, tenant);
        if (session.ImpersonatorUserId is long impersonator)
        {
            _identity.Add(keys.ImpersonatorUserId, impersonator);
            if (session.ImpersonatorTenantId is int origin)
                _identity.Add(keys.ImpersonatorTenantId, origin);
        }
    }

    internal void Complete(bool failed)
    {
        _failed = failed;
        var factory = _context.RequestServices?.GetService(typeof(Castle.Core.Logging.ILoggerFactory))
            as Castle.Core.Logging.ILoggerFactory;
        factory?.Create(typeof(AbpSerilogMiddleware)).Info("HttpRequestCompleted");
    }

    // 向继承了 ExecutionContext 的后台任务同步撤销上下文。
    internal void Clear() => _context = null;

    internal bool Include(LogEvent target, bool synthetic)
    {
        var context = _context;
        if (context == null)
            return true;
        var path = context.Request.Path;
        if (path.StartsWithSegments("/health") || path.StartsWithSegments("/alive") ||
            path.StartsWithSegments("/hangfire") || path.StartsWithSegments("/view-resources") ||
            path.StartsWithSegments("/healthz") || path.StartsWithSegments("/static") ||
            (context.GetEndpoint() == null && Path.HasExtension(path.Value)))
            return false;
        var method = context.Request.Method;
        Add("Method", method is "GET" or "POST" or "PUT" or "PATCH" or "DELETE" or "OPTIONS" or "HEAD" ? method : "OTHER");
        Add("Route", (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "unmatched");
        Add("StatusClass", _failed ? "5xx" : context.Response.StatusCode / 100 + "xx");
        if (synthetic)
            foreach (var (key, value) in _identity)
                Add(key, value);
        return true;

        void Add(string key, object value) => target.AddPropertyIfAbsent(new LogEventProperty(key, new ScalarValue(value)));
    }
}

internal sealed class DiagnosticSink(Logger destinations, HashSet<string> names, bool synthetic) : ILogEventSink, IDisposable
{
    private static readonly MessageTemplate Template = new MessageTemplateParser().Parse("{EventName}");
    private Logger _outputs = destinations;

    public void Emit(LogEvent input)
    {
        var outputs = Volatile.Read(ref _outputs);
        if (outputs == null)
            return;
        // 重新创建事件，不把输入模板、参数、作用域或原异常交给任何目标。
        var output = new LogEvent(input.Timestamp, input.Level, null, Template, [], input.TraceId ?? default, input.SpanId ?? default);
        var name = input.MessageTemplate.Text;
        if (name != "HttpRequestCompleted" && !names.Contains(name))
            name = input.Exception == null ? "ApplicationLog" : "ApplicationError";
        Add("EventName", name);
        if (input.Exception is Exception error)
        {
            Add("ExceptionType", error.GetType().FullName);
            for (var cause = error; cause != null; cause = cause.InnerException)
            {
                if (cause is DbUpdateException)
                    Add("Operation", "Update");
                if (cause is SqlException sql)
                {
                    Add("SqlNumber", sql.Number);
                    Add("Operation", "Sql");
                    break;
                }
            }
        }
        if (RequestLog.Current.Value?.Include(output, synthetic) != false)
            outputs.Write(output);

        void Add(string key, object value) => output.AddPropertyIfAbsent(new LogEventProperty(key, new ScalarValue(value)));
    }

    public void Dispose()
    {
        var outputs = Interlocked.Exchange(ref _outputs, null);
        if (outputs != null)
            Close(outputs);
    }

    internal static void Close(Logger outputs)
    {
        if (!Task.Run(outputs.Dispose).Wait(TimeSpan.FromSeconds(2)))
            Console.Error.WriteLine("Serilog 刷新超时。");
    }
}
