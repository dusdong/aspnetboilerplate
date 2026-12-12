using Microsoft.Extensions.Configuration;
#if LOGGING
using Abp.Modules;
using Abp.Serilog;
using Castle.Windsor;
#endif
#if TELEMETRY
using Abp.OpenTelemetry;
using Abp.OpenTelemetry.Metric;
using Abp.OpenTelemetry.Tracing;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.Diagnostics.Metrics;
#endif

var invalid = new ConfigurationBuilder().AddInMemoryCollection().Build();
invalid["OpenTelemetry:IsEnabled"] = "true";
invalid["OpenTelemetry:Service:Name"] = "test";
invalid["OpenTelemetry:Service:Instance"] = "instance";
invalid["OpenTelemetry:Service:Version"] = "1";
invalid["OpenTelemetry:Otlp:Endpoint"] = "http://127.0.0.1:1";
invalid["OpenTelemetry:Otlp:Headers"] = "key=SensitiveMarker42";
foreach (var (key, value) in new (string, string)[]
{
    ("OpenTelemetry:IsEnabled", "SensitiveMarker42"),
    ("OpenTelemetry:Service:Name", null),
    ("OpenTelemetry:Service:Version", ""),
    ("OpenTelemetry:Service:Instance", null),
    ("OpenTelemetry:Otlp:Headers", null),
    ("OpenTelemetry:Otlp:Headers", "SensitiveMarker42"),
    ("OpenTelemetry:Otlp:Headers", "key=SensitiveMarker42,KEY=repeat"),
    ("OpenTelemetry:Otlp:Headers", "key=SensitiveMarker42\r\nnext:test"),
    ("OpenTelemetry:Otlp:Protocol", "ftp"),
    ("OpenTelemetry:Otlp:Endpoint", "http://127.0.0.1:1/v1/traces"),
    ("OpenTelemetry:Otlp:Endpoint", null),
    ("OpenTelemetry:Otlp:Endpoint", "http://127.0.0.1:1?key=SensitiveMarker42"),
    ("OpenTelemetry:Otlp:Logs", "SensitiveMarker42"),
    ("OpenTelemetry:Tracing:Endpoint", "SensitiveMarker42"),
    ("Serilog:WriteTo:0:Name", "Seq")
})
{
    var previous = invalid;
    invalid = new ConfigurationBuilder().AddInMemoryCollection(previous.AsEnumerable()).Build();
    invalid[key] = value;
    Reject();
    invalid = previous;
}
invalid["OpenTelemetry:Otlp:Protocol"] = "grpc";
invalid["OpenTelemetry:Otlp:Endpoint"] = "http://example.invalid";
Reject();
invalid["OpenTelemetry:Otlp:Endpoint"] = "http://127.0.0.1:1";
invalid["OTEL_EXPORTER_OTLP_LOGS_ENDPOINT"] = "SensitiveMarker42";
Reject();

void Reject()
{
#if LOGGING
    using var target = new WindsorContainer();
    Check(() => SerilogConfigurer.Configure(target, invalid));
#endif
#if TELEMETRY
    Check(() => new ServiceCollection().AddOpenTelemetrySetup(invalid, []));
#endif
    static void Check(Action action)
    {
        try { action(); }
        catch (InvalidOperationException e) when (!e.ToString().Contains("SensitiveMarker42")) { return; }
        throw new Exception("未拒绝无效配置");
    }
}
Console.WriteLine("拒绝缺项、冲突、无效认证与地址");
var configuration = new ConfigurationBuilder().Build();
#if LOGGING
var module = typeof(AbpSerilogModule);
if (!AbpModule.IsAbpModule(module) || !AbpModule.FindDependedModuleTypesRecursivelyIncludingGivenModule(module).Contains(module))
    throw new InvalidOperationException("未发现日志模块");
using var container = new WindsorContainer();
using var logger = SerilogConfigurer.Configure(container, configuration);
if (new AbpAspNetCoreSerilogOptions().EnricherPropertyNames.UserId != "UserId")
    throw new InvalidOperationException("默认属性不匹配");
await LoggingTests.Run();
Console.WriteLine("Serilog OK");
#endif
#if TELEMETRY
new ServiceCollection().AddOpenTelemetrySetup(configuration, []);
long calls = 0, errors = 0;
using var meter = new MeterListener();
meter.InstrumentPublished = (instrument, listener) =>
{
    if (instrument.Meter.Name == "AutoMetrics.Instrumentation" && instrument.Name == "function.calls.count")
        listener.EnableMeasurementEvents(instrument);
};
meter.SetMeasurementEventCallback<long>((_, value, tags, _) =>
{
    foreach (var tag in tags)
        if (tag.Key == "result" && Equals(tag.Value, "error"))
            Interlocked.Add(ref errors, value);
    Interlocked.Add(ref calls, value);
});
meter.Start();
var spans = 0;
using var activities = new ActivityListener
{
    ShouldListenTo = source => source.Name == "Abp.OpenTelemetry",
    Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
    ActivityStopped = _ => Interlocked.Increment(ref spans)
};
ActivitySource.AddActivityListener(activities);
if (new Sample().Invoke() != 42 || spans != 1 || calls != 1 || Activity.Current != null)
    throw new InvalidOperationException("切面未各执行一次或未还原上下文");
var sample = new Sample();
using var parent = new Activity("parent").Start();
var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
var delayed = sample.Fail(gate.Task);
var cancelled = sample.Cancel(gate.Task);
var answer = sample.Value(gate.Task);
if (spans != 1 || calls != 1 || Activity.Current != parent)
    throw new Exception("任务完成前记账或未还原父链");
gate.SetResult();
try { await delayed; throw new Exception("丢失异步异常"); }
catch (InvalidOperationException) { }
try { await cancelled; throw new Exception("丢失取消"); }
catch (OperationCanceledException) { }
if (await answer != 42 || !cancelled.IsCanceled || Activity.Current != parent ||
    !SpinWait.SpinUntil(() => calls == 4 && spans == 4 && errors == 2, 2000))
    throw new Exception($"异步切面 {calls}/{spans}/{errors}");
Console.WriteLine("OpenTelemetry OK，Task 失败、ValueTask 取消和 ValueTask<T> 成功");

class Sample
{
    [Tracing, Metrics]
    public int Invoke() => 42;

    [Tracing, Metrics]
    public async Task Fail(Task wait)
    {
        await wait;
        throw new InvalidOperationException();
    }

    [Tracing, Metrics]
    public async ValueTask Cancel(Task wait)
    {
        await wait;
        throw new OperationCanceledException();
    }

    [Tracing, Metrics]
    public async ValueTask<int> Value(Task wait)
    {
        await wait;
        return 42;
    }
}
#endif
