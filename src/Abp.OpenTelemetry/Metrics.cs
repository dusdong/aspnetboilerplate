#nullable enable annotations
using Abp.OpenTelemetry.Metric.SLO;
using AspectInjector.Broker;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Reflection;
using Tag = System.Collections.Generic.KeyValuePair<string, object>;

namespace Abp.OpenTelemetry.Metric;

[Injection(typeof(MetricsAspect))]
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class MetricsAttribute : Attribute
{
    public Objective? SLO { get; }
    public string EntryAssemblyName { get; } = Assembly.GetEntryAssembly()?.GetName().Name ?? "unknown";

    public MetricsAttribute() { }

    public MetricsAttribute(string objectiveName, ObjectivePercentile objectivePercentile,
        ObjectiveLatency objectiveLatencyThreshold, ObjectiveType objectiveType = ObjectiveType.SuccessAndLatency)
        => SLO = new(objectiveName, objectivePercentile, objectiveLatencyThreshold, objectiveType);

    public MetricsAttribute(string objectiveName, ObjectivePercentile objectivePercentile)
        => SLO = new(objectiveName, objectivePercentile);

    public string GetServiceName() => Environment.GetEnvironmentVariable("AUTOMETRICS_SERVICE_NAME")
        ?? Environment.GetEnvironmentVariable("OTEL_SERVICE_NAME") ?? EntryAssemblyName;
}

[Aspect(Scope.Global)]
public class MetricsAspect
{
    private static readonly Meter Meter = new("AutoMetrics.Instrumentation");
    private static readonly Counter<long> Calls = Meter.CreateCounter<long>("function.calls.count");
    private static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("function.calls.duration");

    [Advice(Kind.Around, Targets = Target.Method)]
    public object HandleMethod([Argument(Source.Arguments)] object[] arguments,
        [Argument(Source.Metadata)] MethodBase metadata, [Argument(Source.Name)] string methodName,
        [Argument(Source.Target)] Func<object[], object> method, [Argument(Source.Triggers)] Attribute[] triggers)
    {
        var start = Stopwatch.GetTimestamp();
        var objective = triggers.OfType<MetricsAttribute>().FirstOrDefault()?.SLO;
        void Record(bool success)
        {
            List<Tag> tags = [new("function", methodName), new("module", metadata.DeclaringType?.Name),
                new("result", success ? "ok" : "error")];
            Calls.Add(1, objective?.GetCallCountTags(tags) ?? tags.ToArray());
            Duration.Record(Stopwatch.GetElapsedTime(start).TotalSeconds,
                objective?.GetCallDurationTags(tags) ?? tags.ToArray());
        }

        return Completion.Invoke(method, arguments, Record);
    }
}
