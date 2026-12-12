using System.Diagnostics;
using OpenTelemetry;

namespace Abp.OpenTelemetry;

internal sealed class DiagnosticSpans : BaseProcessor<Activity>
{
    internal static void ExceptionType(Activity activity, Exception error) =>
        activity.SetCustomProperty("abp.error", error.GetType().FullName);

    public override void OnEnd(Activity span)
    {
        // 事件和链接可带任意属性，Activity 没有逐项移除接口。
        if (span.GetCustomProperty("abp.ignore") != null || span.Events.Any() || span.Links.Any())
        {
            span.ActivityTraceFlags &= ~ActivityTraceFlags.Recorded;
            return;
        }

        var method = BusinessRequests.Method(span.GetTagItem("http.request.method") as string);
        var status = span.GetTagItem("http.response.status_code");
        var operation = span.GetTagItem("db.operation.name") as string;
        foreach (var tag in span.TagObjects.ToArray())
            span.SetTag(tag.Key, null);
        span.TraceStateString = null;
        span.SetStatus(span.Status);
        if (span.GetCustomProperty("abp.error") is string error)
            span.SetTag("exception.type", error);
        if (span.GetCustomProperty("abp.tags") is TagList tags)
        {
            foreach (var tag in tags)
                span.SetTag(tag.Key, tag.Value);
            span.DisplayName = $"{tags[1].Value} {tags[0].Value}";
        }
        else if (span.GetCustomProperty("abp.sql") != null)
        {
            span.DisplayName = "SQL";
            span.SetTag("db.operation.name", operation is "SELECT" or "UPDATE" or "DELETE" or "INSERT" ? operation : "SQL");
        }
        else if (span.Source.Name == "System.Net.Http")
        {
            span.DisplayName = "HTTP " + method;
            span.SetTag("http.request.method", method);
            if (status is int code)
                span.SetTag("status.class", code / 100 + "xx");
        }
        else
            span.DisplayName = span.Source.Name.Contains("Hangfire", StringComparison.OrdinalIgnoreCase) ? "Hangfire" : "Application";
    }
}
