#nullable enable annotations
using Abp.Dependency;
using Abp.Modules;
using Abp.Runtime.Session;
using Castle.Windsor;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Serilog.Core;

namespace Abp.Serilog;

public class AbpAspNetCoreSerilogOptions
{
    public AllEnricherPropertyNames EnricherPropertyNames { get; } = new();

    public class AllEnricherPropertyNames
    {
        public string TenantId { get; set; } = nameof(TenantId);
        public string UserId { get; set; } = nameof(UserId);
        public string ClientId { get; set; } = nameof(ClientId);
        public string CorrelationId { get; set; } = nameof(CorrelationId);
        public string TenantName { get; set; } = nameof(TenantName);
        public string ImpersonatorTenantId { get; set; } = nameof(ImpersonatorTenantId);
        public string ImpersonatorUserId { get; set; } = nameof(ImpersonatorUserId);
    }
}

public class AbpSerilogMiddleware(IOptions<AbpAspNetCoreSerilogOptions> options, IAbpSession abpSession)
    : IMiddleware, ITransientDependency
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var current = new RequestLog(context, options.Value.EnricherPropertyNames, abpSession);
        var prior = RequestLog.Current.Value;
        RequestLog.Current.Value = current;
        var failed = true;
        try
        {
            await next(context);
            failed = false;
        }
        finally
        {
            try { current.Complete(failed); }
            finally
            {
                current.Clear();
                RequestLog.Current.Value = prior;
            }
        }
    }
}

public class AbpSerilogModule : AbpModule
{
    public override void Initialize() => IocManager.RegisterAssemblyByConvention(typeof(AbpSerilogModule).Assembly);
}

public static class SerilogConfigurer
{
    public static Logger Configure(IWindsorContainer iocContainer, IConfigurationRoot configuration)
        => Pipeline.Configure(iocContainer, configuration);
}
