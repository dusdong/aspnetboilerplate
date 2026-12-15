using System.Security.Cryptography;
using System.Text.Json;
using Abp.Dependency;
using Abp.Hangfire;
using Abp.Modules;
using Abp.Runtime.Session;
using Abp.TestBase;
using Hangfire;

using var fixture = new Fixture();
fixture.Verify();

var loaded = AppDomain.CurrentDomain.GetAssemblies();
var expected = new[] { "Abp", "Abp.HangFire", "Abp.TestBase", "Hangfire.Core" };
if (loaded.Any(a => a.GetName().Name == "Abp.HangFire.AspNetCore"))
{
    throw new InvalidOperationException("测试进程引入了宿主版 HangFire。");
}

var hashes = expected.ToDictionary(name => name, name =>
{
    var assembly = loaded.Single(a => a.GetName().Name == name);
    if (assembly.Location != Path.Combine(AppContext.BaseDirectory, name + ".dll"))
    {
        throw new InvalidOperationException($"装载路径异常 {name}");
    }
    return Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location)));
});
Console.WriteLine(JsonSerializer.Serialize(hashes));

[DependsOn(typeof(AbpTestBaseModule), typeof(AbpHangfireModule))]
public sealed class TestModule : AbpModule
{
    public override void PreInitialize() => Configuration.BackgroundJobs.IsJobExecutionEnabled = false;

    public override void Initialize() => IocManager.Register<ProbeJob>(DependencyLifeStyle.Transient);
}

public sealed class ProbeJob(IAbpSession session) : IDisposable
{
    public long? UserId => session.UserId;
    public int Releases { get; private set; }
    public void Dispose() => Releases++;
}

internal sealed class Fixture : AbpIntegratedTestBase<TestModule>
{
    public void Verify()
    {
        AbpSession.UserId = 42;
        if (JobActivator.Current is not HangfireIocJobActivator)
        {
            throw new InvalidOperationException("模块未设置经典作业激活器。");
        }

        var activator = new HangfireIocJobActivator(LocalIocManager);
        var direct = (ProbeJob)activator.ActivateJob(typeof(ProbeJob));
        try
        {
            if (direct.UserId != 42 || direct.Releases != 0)
            {
                throw new InvalidOperationException("直接激活的作业未使用测试会话或过早释放。");
            }
        }
        finally
        {
            LocalIocManager.Release(direct);
        }
        if (direct.Releases != 1)
        {
            throw new InvalidOperationException("容器应恰好释放一次直接激活的作业。");
        }

        ProbeJob job;
        using (var scope = activator.BeginScope((JobActivatorContext)null!))
        {
            job = (ProbeJob)scope.Resolve(typeof(ProbeJob));
            if (job.UserId != 42 || job.Releases != 0)
            {
                throw new InvalidOperationException("作业未使用测试会话或过早释放。");
            }
        }
        if (job.Releases != 1)
        {
            throw new InvalidOperationException("作用域应恰好释放一次作业。");
        }
    }
}
