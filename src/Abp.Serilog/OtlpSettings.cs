using Microsoft.Extensions.Configuration;
using System.Text.RegularExpressions;

namespace Abp.Observability;

// 两个程序集各自编译此内部实现，避免增加运行时依赖。
internal sealed class OtlpSettings
{
    internal bool Grpc { get; private init; }
    internal Uri Endpoint { get; private init; }
    internal Dictionary<string, object> Identity { get; } = new();
    private readonly Dictionary<string, string> _headers = new(StringComparer.OrdinalIgnoreCase);

    internal Uri Signal(string name) => Grpc ? Endpoint : new Uri(Endpoint.AbsoluteUri.TrimEnd('/') + "/v1/" + name);

    internal static OtlpSettings Read(IConfiguration config)
    {
        var section = config.GetSection("OpenTelemetry");
        if (!bool.TryParse(section["IsEnabled"] ?? "false", out var enabled))
            throw Invalid("IsEnabled");
        if (!enabled)
            return null;

        // SDK 和 sink 都可能读取宿主环境，禁止同时提供第二套出口。
        if (config.GetChildren().Select(c => c.Key).Concat(Environment.GetEnvironmentVariables().Keys.Cast<string>())
            .Any(key => key.StartsWith("OTEL_EXPORTER_OTLP", StringComparison.OrdinalIgnoreCase) ||
                        key.Equals("OTEL_RESOURCE_ATTRIBUTES", StringComparison.OrdinalIgnoreCase)))
            throw Invalid("OTEL_EXPORTER_OTLP / OTEL_RESOURCE_ATTRIBUTES");

        foreach (var name in new[] { "Logs", "Tracing", "Metrics" })
            if (section.GetSection(name).GetChildren().Any(c =>
                    !c.Key.Equals("Source", StringComparison.OrdinalIgnoreCase)))
                throw Invalid(name);
        if (config.GetSection("Serilog:WriteTo").GetChildren().Any(c =>
                (c["Name"] ?? c.Value)?.ToLowerInvariant() is "seq" or "opentelemetry"))
            throw new InvalidOperationException("Serilog:WriteTo");
        var otlp = section.GetSection("Otlp");
        if (otlp.GetChildren().Any(x => x.Key.ToLowerInvariant() is not ("endpoint" or "headers" or "protocol")))
            throw Invalid("Otlp");
        var grpc = otlp["Protocol"]?.ToLowerInvariant() switch
        {
            null or "http/protobuf" => false,
            "grpc" => true,
            _ => throw Invalid("Otlp:Protocol")
        };
        if (!Uri.TryCreate(otlp["Endpoint"], UriKind.Absolute, out var endpoint) ||
            endpoint.Scheme is not ("http" or "https") || endpoint.UserInfo != "" ||
            endpoint.Query != "" || endpoint.Fragment != "" ||
            Regex.IsMatch(endpoint.AbsolutePath, @"/v1/(logs|metrics|traces)(/|$)", RegexOptions.IgnoreCase) ||
            (grpc && (!endpoint.IsLoopback || endpoint.AbsolutePath != "/")))
            throw Invalid("Otlp:Endpoint");

        var result = new OtlpSettings { Endpoint = endpoint, Grpc = grpc };
        foreach (var field in new[] { "Name", "Version", "Instance" })
        {
            var value = section["Service:" + field];
            if (!Regex.IsMatch(value ?? "", @"\A[A-Za-z0-9_.-][A-Za-z0-9_. -]{0,127}\z"))
                throw Invalid("Service:" + field);
            result.Identity.Add(field == "Instance" ? "service.instance.id" : "service." + field.ToLowerInvariant(), value);
        }

        foreach (var name in new[] { config["OTEL_SERVICE_NAME"], Environment.GetEnvironmentVariable("OTEL_SERVICE_NAME") })
            if (name != null && name != section["Service:Name"])
                throw Invalid("OTEL_SERVICE_NAME");
        foreach (var pair in (otlp["Headers"] ?? "").Split(','))
        {
            var parts = pair.Split('=', 2);
            var key = parts[0].Trim(' ');
            if (parts.Length != 2 || !Regex.IsMatch(key, @"\A[A-Za-z][A-Za-z0-9_-]*\z") ||
                !Regex.IsMatch(parts[1], @"\A[!-~][ -~]*\z") ||
                key.ToLowerInvariant() is "host" or "connection" or "transfer-encoding" or "te" or "trailer" ||
                key.StartsWith("Content-", StringComparison.OrdinalIgnoreCase) ||
                key.StartsWith("grpc-", StringComparison.OrdinalIgnoreCase) ||
                !result._headers.TryAdd(key, parts[1]))
                throw Invalid("Otlp:Headers");
        }
        return result;

        static Exception Invalid(string field) => new InvalidOperationException("OpenTelemetry:" + field);
    }

    internal HttpMessageHandler Handler(string signal) => new Transport(signal, Grpc, _headers);

    private sealed class Transport(string signal, bool grpc, Dictionary<string, string> headers)
        : DelegatingHandler(new SocketsHttpHandler
        {
            AllowAutoRedirect = false, UseCookies = false, UseProxy = false, ActivityHeadersPropagator = null
        })
    {
        private long _next;

        private void Report(string reason)
        {
            long now = Environment.TickCount64, next = Volatile.Read(ref _next);
            if (now >= next && Interlocked.CompareExchange(ref _next, now + 30000, next) == next)
                Console.Error.WriteLine($"OTLP {signal} 导出失败 ({reason})");
        }

        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken token) =>
            SendAsync(request, token).GetAwaiter().GetResult();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(1500);
            try
            {
                foreach (var header in headers)
                    if (!request.Headers.TryAddWithoutValidation(header.Key, header.Value))
                        throw new InvalidOperationException("Otlp:Headers");
                var response = await base.SendAsync(request, timeout.Token).ConfigureAwait(false);
                try
                {
                    await response.Content.LoadIntoBufferAsync(65536, timeout.Token).ConfigureAwait(false);
                    if (!response.IsSuccessStatusCode)
                        Report("HTTP " + (int)response.StatusCode);
                    else if (grpc && (!(response.TrailingHeaders.TryGetValues("grpc-status", out var status) ||
                                        response.Headers.TryGetValues("grpc-status", out status)) || status.First() != "0"))
                        Report("gRPC");
                    return response;
                }
                catch
                {
                    response.Dispose();
                    throw;
                }
            }
            catch (Exception e)
            {
                Report(e is OperationCanceledException ? "超时" : "传输");
                throw;
            }
        }
    }
}
