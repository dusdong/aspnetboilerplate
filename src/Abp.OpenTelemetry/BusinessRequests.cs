using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OpenTelemetry.Metrics;
using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Abp.OpenTelemetry;

internal sealed class BusinessRequests : IStartupFilter
{
    internal const string Name = "Abp.Http";
    private static readonly Meter Meter = new(Name);
    private static readonly Counter<long> Count = Meter.CreateCounter<long>("abp.http.requests");
    private static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("abp.http.duration", "s");

    internal static MetricStreamConfiguration View(Instrument instrument) => new()
    {
        TagKeys = instrument.Meter.Name switch
        {
            Name => ["http.route", "http.request.method", "status.class"],
            "AutoMetrics.Instrumentation" => ["function", "module", "result", "objective.name",
                "objective.percentile", "objective.latency_threshold"],
            "System.Runtime" => ["gc.heap.generation"],
            _ => []
        }
    };

    internal static bool Ignore(PathString path) =>
        path.StartsWithSegments("/health") || path.StartsWithSegments("/healthz") ||
        path.StartsWithSegments("/alive") || path.StartsWithSegments("/static") ||
        path.StartsWithSegments("/hangfire") || path.StartsWithSegments("/view-resources");

    internal static string Method(string method) =>
        method is "GET" or "POST" or "PUT" or "PATCH" or "DELETE" or "OPTIONS" or "HEAD" ? method : "OTHER";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, invoke) =>
        {
            if (Ignore(context.Request.Path))
            {
                await invoke(context);
                return;
            }
            var start = Stopwatch.GetTimestamp();
            var span = Activity.Current;
            var status = 500;
            try
            {
                await invoke(context);
                status = context.Response.StatusCode;
            }
            catch (Exception error)
            {
                if (span != null)
                    DiagnosticSpans.ExceptionType(span, error);
                throw;
            }
            finally
            {
                var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
                if (route == null && Path.HasExtension(context.Request.Path.Value))
                    span?.SetCustomProperty("abp.ignore", true);
                else
                {
                    TagList tags = new()
                    {
                        { "http.route", route ?? "unmatched" },
                        { "http.request.method", Method(context.Request.Method) },
                        { "status.class", status / 100 + "xx" }
                    };
                    Count.Add(1, tags);
                    Duration.Record(Stopwatch.GetElapsedTime(start).TotalSeconds, tags);
                    span?.SetCustomProperty("abp.tags", tags);
                }
            }
        });
        next(app);
    };
}
