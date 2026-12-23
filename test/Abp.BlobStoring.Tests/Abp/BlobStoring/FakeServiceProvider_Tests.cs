using Abp.BlobStoring.Tests.Abp.BlobStoring.Fakes;
using Castle.MicroKernel.Registration;
using Castle.Windsor;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Abp.BlobStoring.Tests.Abp.BlobStoring;

public class FakeServiceProvider_Tests
{
    [Fact]
    public void Should_Resolve_Scope_Factory_From_Its_Own_Container()
    {
        using var first = new WindsorContainer();
        var firstProvider = new FakeServiceProvider(first);
        var firstFactory = new FakeServiceScopeFactory(first);
        first.Register(Component.For<IServiceScopeFactory>().Instance(firstFactory));

        using var second = new WindsorContainer();
        var secondProvider = new FakeServiceProvider(second);

        // 第二个宿主尚未注册工厂时，第一个宿主仍应能创建作用域。
        firstProvider.GetRequiredService<IServiceScopeFactory>().ShouldBeSameAs(firstFactory);

        var secondFactory = new FakeServiceScopeFactory(second);
        second.Register(Component.For<IServiceScopeFactory>().Instance(secondFactory));
        secondProvider.GetRequiredService<IServiceScopeFactory>().ShouldBeSameAs(secondFactory);
        firstProvider.GetRequiredService<IServiceScopeFactory>().ShouldBeSameAs(firstFactory);
    }
}
