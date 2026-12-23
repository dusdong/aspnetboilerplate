#nullable enable annotations
using Abp.Observability;
using Abp.OpenTelemetry.Metric;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Diagnostics.Metrics;

namespace Abp.OpenTelemetry
{
    public static class OpenTelemetrySetup
    {
        public static void AddOpenTelemetrySetup(this IServiceCollection services,
            IConfigurationRoot configuration, string[] assemblyPrefix)
        {
            var remote = OtlpSettings.Read(configuration);
            if (remote == null)
                return;

            if (services.Any(service => service.ServiceType == typeof(TracerProvider) ||
                                        service.ServiceType == typeof(MeterProvider)))
                throw new InvalidOperationException("OpenTelemetry 已注册。");
            var settings = configuration.GetSection("OpenTelemetry");
            var sources = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetName().Name)
                .Where(name => assemblyPrefix.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
                .Concat(settings.GetSection("Tracing:Source").Get<string[]>() ?? [])
                .Append("Abp.OpenTelemetry").Distinct().ToArray();
            var meters = settings.GetSection("Metrics:Source").Get<string[]>() ?? [];

            void Export(OtlpExporterOptions options, string signal)
            {
                options.Protocol = remote.Grpc ? OtlpExportProtocol.Grpc : OtlpExportProtocol.HttpProtobuf;
                options.Endpoint = remote.Signal(signal);
                options.TimeoutMilliseconds = 1800;
                options.HttpClientFactory = () => new HttpClient(remote.Handler(signal));
            }

            services.AddSingleton<IStartupFilter, BusinessRequests>();
            services.AddHostedService(_ => new MetricProbeHostedService(configuration));
            services.AddOpenTelemetry()
                .ConfigureResource(resource => resource.AddAttributes(remote.Identity))
                .WithTracing(builder => builder.AddSource(sources)
                    .AddAspNetCoreInstrumentation(options =>
                    {
                        options.Filter = context => !BusinessRequests.Ignore(context.Request.Path);
                        options.EnrichWithException = DiagnosticSpans.ExceptionType;
                    })
                    .AddHttpClientInstrumentation(options =>
                    {
                        options.FilterHttpRequestMessage = request => !BusinessRequests.Ignore(request.RequestUri.AbsolutePath)
                            && !remote.Endpoint.IsBaseOf(request.RequestUri);
                        options.EnrichWithException = DiagnosticSpans.ExceptionType;
                    })
                    .AddSqlClientInstrumentation(options =>
                    {
                        options.Filter = command => command is not SqlCommand sql ||
                            sql.Connection?.Database.Contains("Hangfire", StringComparison.OrdinalIgnoreCase) != true;
                        options.EnrichWithSqlCommand = (activity, _) => activity.SetCustomProperty("abp.sql", true);
                    })
#if !DU_STABLE_OBSERVABILITY
                    .AddHangfireInstrumentation(options => options.DisplayNameFunc = _ => "Hangfire")
#endif
                    .AddProcessor(new DiagnosticSpans())
                    .AddOtlpExporter(options =>
                    {
                        Export(options, "traces");
                        options.BatchExportProcessorOptions.ScheduledDelayMilliseconds = 1000;
                        options.BatchExportProcessorOptions.ExporterTimeoutMilliseconds = 2000;
                    }))
                .WithMetrics(builder => builder
                    .AddMeter(["Microsoft.AspNetCore.Hosting", "Microsoft.AspNetCore.Server.Kestrel", "System.Net.Http",
                        "System.Runtime", "AutoMetrics.Instrumentation", BusinessRequests.Name, .. meters])
                    .SetExemplarFilter(ExemplarFilterType.AlwaysOff)
                    .AddView(BusinessRequests.View)
                    .AddOtlpExporter((options, reader) =>
                    {
                        Export(options, "metrics");
                        reader.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds = 5000;
                        reader.PeriodicExportingMetricReaderOptions.ExportTimeoutMilliseconds = 2000;
                    }));
        }
    }
}

namespace Abp.OpenTelemetry.Metric
{
    public class MetricProbeHostedService : IHostedService, IDisposable
    {
        private readonly IConfiguration settings;
        private Timer? timer;
        private Meter? meter;

        public MetricProbeHostedService(IConfiguration configuration, ILogger<MetricProbeHostedService>? logger = null)
            => settings = configuration;

        public Task StartAsync(CancellationToken cancellationToken)
        {
            if (settings.GetValue<bool>("OpenTelemetry:IsEnabled") && settings.GetValue<bool>("OpenTelemetry:Probe:Enabled"))
            {
                var probe = settings.GetSection("OpenTelemetry:Probe");
                var interval = TimeSpan.FromSeconds(Math.Clamp(probe.GetValue("IntervalSeconds", 30), 1, 86400));
                meter = new Meter(BusinessRequests.Name);
                var ticks = meter.CreateCounter<long>(probe["MetricName"] ?? "abp.probe.count");
                timer = new Timer(_ => ticks.Add(1), null, TimeSpan.Zero, interval);
            }
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            Dispose();
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            timer?.Dispose();
            meter?.Dispose();
        }
    }
}
