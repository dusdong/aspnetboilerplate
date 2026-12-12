using Abp.Observability;
using Serilog.Sinks.OpenTelemetry;
using Castle.Facilities.Logging;
using Castle.Services.Logging.SerilogIntegration;
using Castle.Windsor;
using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Compact;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Observability.Tests")]

namespace Abp.Serilog;

internal static class Pipeline
{
    internal static Logger Configure(IWindsorContainer container, IConfigurationRoot config, ILogEventSink export = null)
    {
        if (container.Kernel.GetFacilities().OfType<LoggingFacility>().Any())
            throw new InvalidOperationException("LoggingFacility 已注册。");
        var remote = OtlpSettings.Read(config);

        var section = config.GetSection("Serilog");
        var builder = new LoggerConfiguration().MinimumLevel.Is(
            section.GetValue("MinimumLevel:Default", section.GetValue("MinimumLevel", LogEventLevel.Information)));
        foreach (var level in section.GetSection("MinimumLevel:Override").GetChildren())
            builder.MinimumLevel.Override(level.Key, Enum.Parse<LogEventLevel>(level.Value, true));

        var console = section.GetValue<bool>("Console:IsEnabled");
        var files = new Dictionary<string, IConfigurationSection>(StringComparer.OrdinalIgnoreCase);
        foreach (var destination in section.GetSection("WriteTo").GetChildren())
        {
            var args = destination.GetSection("Args");
            switch (destination["Name"] ?? destination.Value)
            {
                case "Console" when !console:
                    console = true;
                    break;
                case "File" when !string.IsNullOrWhiteSpace(args["path"]) &&
                                 files.TryAdd(Path.GetFullPath(args["path"]), args):
                    break;
                case "Seq" when remote == null:
                    // 关闭远端导出时忽略旧版远端目标。
                    break;
                default:
                    throw new InvalidOperationException("Serilog:WriteTo 目标重复或无效。");
            }
        }

        var outputs = new LoggerConfiguration().MinimumLevel.Verbose();
        var format = new CompactJsonFormatter();
        if (console)
            outputs.WriteTo.Console(format);
        var synthetic = section.GetValue<bool>("SyntheticIdentity");
        var names = new HashSet<string>(section.GetSection("EventNames").Get<string[]>() ?? []);
        try
        {
            AddFiles(outputs, format, files);
            if (remote != null)
                outputs.WriteTo.OpenTelemetry(options =>
                {
                    options.Protocol = remote.Grpc ? OtlpProtocol.Grpc : OtlpProtocol.HttpProtobuf;
                    options.Endpoint = null;
                    options.LogsEndpoint = remote.Signal("logs").AbsoluteUri;
                    options.ResourceAttributes = remote.Identity;
                    options.HttpMessageHandler = remote.Handler("logs");
                    options.BatchingOptions.RetryTimeLimit = TimeSpan.Zero;
                }, false);
            if (export != null)
                outputs.WriteTo.Sink(export);
        }
        catch
        {
            // 前面的文件可能已经打开，失败时也要释放。
            DiagnosticSink.Close(outputs.CreateLogger());
            throw;
        }

        var sink = new DiagnosticSink(outputs.CreateLogger(), names, synthetic);
        try
        {
            var logger = builder.WriteTo.Sink(sink).CreateLogger();
            container.AddFacility(new OwnedLoggingFacility(logger));
            return logger;
        }
        catch
        {
            sink.Dispose();
            throw;
        }
    }

    private static void AddFiles(LoggerConfiguration outputs, CompactJsonFormatter format,
        Dictionary<string, IConfigurationSection> files)
    {
        foreach (var (path, args) in files)
        {
            outputs.WriteTo.File(format, path,
                rollingInterval: args.GetValue("rollingInterval", RollingInterval.Infinite),
                retainedFileCountLimit: args.GetValue("retainedFileCountLimit", 31),
                fileSizeLimitBytes: args.GetValue("fileSizeLimitBytes", 1073741824L),
                rollOnFileSizeLimit: args.GetValue<bool>("rollOnFileSizeLimit"),
                shared: args.GetValue<bool>("shared"));
        }
    }

    private sealed class OwnedLoggingFacility : LoggingFacility
    {
        private readonly Logger _logger;

        public OwnedLoggingFacility(Logger logger)
        {
            _logger = logger;
            LogUsing(new SerilogFactory(logger));
        }

        protected override void Dispose()
        {
            try { base.Dispose(); }
            finally { _logger.Dispose(); }
        }
    }
}
