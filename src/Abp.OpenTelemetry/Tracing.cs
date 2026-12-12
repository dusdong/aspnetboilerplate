#nullable enable annotations
using System.Diagnostics;
using System.Collections.Concurrent;
using AspectInjector.Broker;

namespace Abp.OpenTelemetry.Tracing;

public static class Instrumentation
{
    private static readonly ConcurrentDictionary<string, ActivitySource> Sources = new();

    public static Activity StartActivity(string componentName, string activityName) =>
        Sources.GetOrAdd(componentName, key => new ActivitySource(key)).StartActivity(activityName);
}

[Injection(typeof(TracingAspect))]
public class TracingAttribute : Attribute { }

[Aspect(Scope.PerInstance)]
public class TracingAspect
{
    [Advice(Kind.Around, Targets = Target.Public | Target.Method)]
    public object Around([Argument(Source.Type)] Type type, [Argument(Source.Name)] string name,
        [Argument(Source.Arguments)] object[] arguments, [Argument(Source.Target)] Func<object[], object> target)
    {
        var parent = Activity.Current;
        var span = Instrumentation.StartActivity("Abp.OpenTelemetry", $"Abp.OpenTelemetry.{type.Name}.{name}");
        try
        {
            return Completion.Invoke(target, arguments, success =>
            {
                if (!success) span?.SetStatus(ActivityStatusCode.Error);
                span?.Dispose();
            });
        }
        finally
        {
            Activity.Current = parent;
        }
    }
}
