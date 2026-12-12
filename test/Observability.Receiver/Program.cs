using Abp.OpenTelemetry;
using Abp.Serilog;
using Castle.Windsor;
using Hangfire;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Data.SqlClient;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using System.Diagnostics;
using System.Net;
using System.Text;

var grpc = args[0] == "grpc";
var mode = args[1];
if (!grpc && mode == "denied")
    return;
var output = Path.GetFullPath(args[2]);
const string marker = "SensitiveMarker42";
var builder = WebApplication.CreateEmptyBuilder(new());
builder.Logging.ClearProviders();
builder.Services.AddRouting();
builder.WebHost.UseKestrel(options => options.Listen(IPAddress.Loopback, 0,
    listen => listen.Protocols = grpc && args.Length == 3 ? HttpProtocols.Http2 : HttpProtocols.Http1));

if (args.Length == 3)
{
    await using var receiver = builder.Build();
    var count = 0;
    var failures = 0;
    receiver.Run(async context =>
    {
        var id = Interlocked.Increment(ref count);
        var request = context.Request;
        var path = request.Path.Value;
        string[] signals = ["logs", "traces", "metrics"];
        var signal = signals.SingleOrDefault(signal => path == (grpc
            ? signal == "traces" ? "/opentelemetry.proto.collector.trace.v1.TraceService/Export"
                : $"/opentelemetry.proto.collector.{signal}.v1.{char.ToUpperInvariant(signal[0])}{signal[1..]}Service/Export"
            : "/collector/v1/" + signal));
        using var buffer = new MemoryStream();
        await request.Body.CopyToAsync(buffer);
        var data = buffer.ToArray();
        var valid = request.Headers["x-otlp-key"] == marker && request.Headers.Authorization == "Basic " + marker + "==";
        if (signal == null || request.Method != "POST" || valid != (mode != "wrong") ||
            !(request.ContentType?.StartsWith(grpc ? "application/grpc" : "application/x-protobuf") ?? false) ||
            Encoding.UTF8.GetString(data).Contains(marker) ||
            (grpc && (data[0] != 0 || System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(1)) != data.Length - 5)))
        {
            Console.WriteLine($"无效导出 path={path} signal={signal} type={request.ContentType} auth={valid} keys={string.Join(",",request.Headers.Keys)} marker={Encoding.UTF8.GetString(data).Contains(marker)}");
            Interlocked.Increment(ref failures);
        }
        else
            await File.WriteAllBytesAsync(Path.Combine(output, $"{id:D4}-{signal}.pb"), grpc ? data[5..] : data);

        if (mode == "stall")
            await Task.Delay(8000, context.RequestAborted);
        if (mode == "reject" || !valid)
        {
            context.Response.StatusCode = valid ? 503 : 401;
            return;
        }
        if (grpc)
        {
            context.Response.ContentType = "application/grpc";
            context.Response.DeclareTrailer("grpc-status");
            await context.Response.Body.WriteAsync(new byte[5]);
            context.Response.AppendTrailer("grpc-status", mode == "denied" ? "16" : "0");
        }
        else
            context.Response.ContentType = "application/x-protobuf";
    });
    await receiver.StartAsync();
    var uri = receiver.Urls.Single();
    if (mode == "offline")
        await receiver.StopAsync();
    var start = new ProcessStartInfo("dotnet") { RedirectStandardError = true };
    start.ArgumentList.Add(typeof(Job).Assembly.Location);
    foreach (var value in args.Append(uri))
        start.ArgumentList.Add(value);
    using var child = Process.Start(start);
    var diagnostics = child.StandardError.ReadToEndAsync();
    if (!child.WaitForExit(30000))
    {
        child.Kill(true);
        throw new TimeoutException();
    }
    var errors = await diagnostics;
    if (errors.Contains(marker))
        throw new Exception("诊断泄露");
    Console.Write(errors);
    if (mode is "offline" or "reject" or "wrong" or "stall" or "denied")
        foreach (var signal in new[] { "logs", "metrics", "traces" })
            if (errors.Split($"OTLP {signal} 导出失败").Length != 2)
                throw new Exception("失败诊断次数错误 " + signal);
    if (child.ExitCode != 0 || failures > 0 || (mode == "off" && count > 0))
        throw new Exception($"接收失败 {failures}/{count}, child={child.ExitCode}");
    Console.WriteLine($"{args[0]} {mode} 已检查 {count} 个请求");
    return;
}

var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
config["OpenTelemetry:IsEnabled"] = (mode != "off").ToString();
config["OpenTelemetry:Service:Name"] = "sample-app";
config["OpenTelemetry:Service:Version"] = "1.2.3";
config["OpenTelemetry:Service:Instance"] = "sample-instance";
config["OpenTelemetry:Otlp:Endpoint"] = args[3] + (grpc ? "" : "/collector/");
config["OpenTelemetry:Otlp:Headers"] = $"Authorization=Basic {marker}==,x-otlp-key=" + (mode == "wrong" ? "invalid" : marker);
if (grpc)
    config["OpenTelemetry:Otlp:Protocol"] = "grpc";
config["OpenTelemetry:Probe:Enabled"] = (mode is "probe" or "off").ToString();
config["OpenTelemetry:Metrics:Source:0"] = "CustomMetrics";
config["OpenTelemetry:Tracing:Source:0"] = "CustomSpans";
config["Serilog:WriteTo:0:Name"] = "File";
config["Serilog:WriteTo:0:Args:path"] = Path.Combine(output, "local.log");

using var castle = new WindsorContainer();
using var log = mode == "telemetry" ? null : SerilogConfigurer.Configure(castle, config);
if (mode != "logging")
    builder.Services.AddOpenTelemetrySetup(config, []);
var app = builder.Build();
using var client = new HttpClient(new SocketsHttpHandler { UseProxy = false });
using var source = new ActivitySource("CustomSpans");
using var meter = new System.Diagnostics.Metrics.Meter("CustomMetrics");
var counter = meter.CreateCounter<long>("sample.count");
app.MapGet("/health", () => "ok");
app.MapGet("/static/file.js", () => "ok");
app.MapGet("/inner", () => "ok");
app.MapGet("/order/{id}", async () =>
{
    log?.Error(new Exception(marker), marker);
    if (mode == "ok")
    {
        using (var untrusted = source.StartActivity(marker))
            untrusted?.AddEvent(new ActivityEvent(marker));
        using var activity = source.StartActivity(marker);
        activity?.AddTag("secret", marker);
        activity?.AddTag("secret", marker);
        client.DefaultRequestHeaders.TryAddWithoutValidation("X-Synthetic", marker);
        activity?.SetStatus(ActivityStatusCode.Error, marker);
        counter.Add(1, new KeyValuePair<string, object>("secret", marker));
        await client.GetStringAsync(app.Urls.Single() + "/inner?q=" + marker);
        var connection = new SqlConnectionStringBuilder
        {
            DataSource = "127.0.0.1," + int.Parse(Environment.GetEnvironmentVariable("OBS_PORT")),
            UserID = "sa", Password = Environment.GetEnvironmentVariable("OBS_PASSWORD"),
            InitialCatalog = "tempdb", TrustServerCertificate = true, Pooling = false
        };
        await using var db = new SqlConnection(connection.ConnectionString);
        await db.OpenAsync();
        await using var command = new SqlCommand("SELECT @value /* " + marker + " */", db);
        command.Parameters.AddWithValue("@value", marker);
        if ((string)await command.ExecuteScalarAsync() != marker)
            throw new Exception("SQL 失败");
    }
    return "ok";
});
await app.StartAsync();
var metrics = app.Services.GetService<MeterProvider>();
var traces = app.Services.GetService<TracerProvider>();
if (mode == "ok")
{
    GlobalConfiguration.Configuration.UseInMemoryStorage();
    using var server = new BackgroundJobServer(new BackgroundJobServerOptions { WorkerCount = 1 });
    BackgroundJob.Enqueue(() => Job.Run(marker));
    await Job.Done.Task.WaitAsync(TimeSpan.FromSeconds(6));
    Console.WriteLine("Hangfire 作业已执行");
    GC.Collect();
    metrics.ForceFlush();
}
async Task Request(string path)
{
    if (await client.GetStringAsync(app.Urls.Single() + path) != "ok")
        throw new Exception("API 失败");
}
await Request("/order/" + marker + "?password=" + marker);
if (mode == "ok")
{
    metrics.ForceFlush();
    for (var i = 0; i < 3; i++)
        await Request("/health");
    await Request("/static/file.js");
    metrics.ForceFlush();
}
if (mode is "offline" or "reject" or "wrong" or "stall" or "denied")
{
    traces.ForceFlush(2200);
    metrics.ForceFlush(2200);
    await Request("/order/again");
}
var stop = Stopwatch.StartNew();
await app.StopAsync();
await app.DisposeAsync();
log?.Dispose();
var local = log == null ? null : File.ReadAllText(Path.Combine(output, "local.log"));
if (stop.Elapsed.TotalSeconds > 8 || (local != null && (local.Contains(marker) || !local.Contains("ApplicationError"))))
    throw new Exception("本地输出或限时退出失败");
Console.WriteLine($"API、本地日志通过，退出 {stop.ElapsedMilliseconds} ms");

public class Job
{
    internal static TaskCompletionSource Done = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public static void Run(string argument) => Done.SetResult();
}
