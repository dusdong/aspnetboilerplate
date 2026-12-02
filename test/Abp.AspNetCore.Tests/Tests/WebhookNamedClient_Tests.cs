using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Abp.AspNetCore.App;
using Abp.AspNetCore.Configuration;
using Abp.AspNetCore.TestBase;
using Abp.AspNetCore.Webhook;
using Abp.Tests.Webhooks;
using Abp.Webhooks;
using Castle.MicroKernel.Registration;
using Castle.Windsor.MsDependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Abp.AspNetCore.Tests;

public class WebhookNamedClient_Tests
{
    [Fact]
    public async Task Should_Keep_The_Registered_Default_Transport_With_Additional_Handlers()
    {
        using var fixture = new WebhookTransportTestFixture();
        var handler = new RecordingHandler();
        using var host = CreateHost(fixture, client => client.AddHttpMessageHandler(() => handler));
        var sender = host.Services.GetRequiredService<IWebhookSender>();
        sender.ShouldBeAssignableTo<AspNetCoreWebhookSender>();
        fixture.Args.WebhookUri = fixture.LocalUri;

        await fixture.AssertFailureAsync(sender);

        handler.Calls.ShouldBe(1);
        fixture.AssertPolicyFailure("outside the public address policy");
        fixture.AssertNoDelivery();

        using var namedClient = host.Services.GetRequiredService<IHttpClientFactory>()
            .CreateClient(AspNetCoreWebhookSender.WebhookSenderHttpClientName);
        namedClient.DefaultRequestHeaders.GetValues("X-Configured-Client").ShouldContain("fixture");
        await Should.ThrowAsync<HttpRequestException>(() => namedClient.GetAsync(fixture.LocalUri));
        handler.Calls.ShouldBe(2);
        fixture.AssertNoDelivery();
    }

    [Fact]
    public async Task Should_Deliver_Through_The_Named_Pipeline_With_The_Protected_Test_Connection()
    {
        using var fixture = new WebhookTransportTestFixture();
        var handler = new RecordingHandler();
        using var host = CreateHost(fixture, client => client
            .ConfigurePrimaryHttpMessageHandler(() => fixture.CreateProtectedClientHandler())
            .AddHttpMessageHandler(() => handler));
        var receive = fixture.ReceiveAsync(HttpStatusCode.Accepted, "named received");

        var attemptId = await host.Services.GetRequiredService<IWebhookSender>().SendWebhookAsync(fixture.Args);

        var request = await receive;
        fixture.AssertNotification(request);
        fixture.AssertAttempt(attemptId, HttpStatusCode.Accepted, "named received");
        request.Headers["X-Configured-Client"].ShouldBe("fixture");
        request.Headers["X-Additional-Handler"].ShouldBe("fixture");
        handler.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task Should_Record_Unresolved_Destination_With_No_Named_Client_Delivery()
    {
        using var fixture = new WebhookTransportTestFixture();
        using var host = CreateHost(fixture, client => client
            .ConfigurePrimaryHttpMessageHandler(() => fixture.CreateProtectedClientHandler(resolveDestination: false)));

        await fixture.AssertFailureAsync(host.Services.GetRequiredService<IWebhookSender>());

        fixture.AssertPolicyFailure("could not be resolved");
        fixture.AssertNoDelivery();
    }

    [Fact]
    public async Task Should_Prevent_Named_Client_Delivery_To_A_Following_Destination()
    {
        using var first = new WebhookTransportTestFixture();
        using var following = new WebhookTransportTestFixture();
        using var host = CreateHost(first, client => client.ConfigurePrimaryHttpMessageHandler(() => first.CreateProtectedClientHandler()));
        var receive = first.ReceiveAsync(HttpStatusCode.TemporaryRedirect, "redirect", following.LocalUri);

        await first.AssertFailureAsync(host.Services.GetRequiredService<IWebhookSender>());

        first.AssertNotification(await receive);
        first.AssertPolicyFailure("automatic redirection is disabled");
        following.AssertNoDelivery();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Should_Keep_An_Explicit_Application_Primary_Handler(bool registerBeforeAbp)
    {
        using var fixture = new WebhookTransportTestFixture();
        using var host = CreateHost(fixture,
            client => client.ConfigurePrimaryHttpMessageHandler(() => new ApplicationTransport()),
            registerBeforeAbp);
        fixture.Args.WebhookUri = fixture.LocalUri;

        var attemptId = await host.Services.GetRequiredService<IWebhookSender>().SendWebhookAsync(fixture.Args);

        fixture.AssertAttempt(attemptId, HttpStatusCode.Accepted, "application transport receipt");
        fixture.AssertNoDelivery();
    }

    private static TestServer CreateHost(
        WebhookTransportTestFixture fixture, Action<IHttpClientBuilder> configure, bool registerBeforeAbp = true)
    {
        void ConfigureClient(IServiceCollection services)
        {
            var client = services.AddHttpClient(AspNetCoreWebhookSender.WebhookSenderHttpClientName,
                httpClient => httpClient.DefaultRequestHeaders.Add("X-Configured-Client", "fixture"));
            configure(client);
        }

        return new TestServer(new WebHostBuilder()
            .UseStartup(_ => new WebhookTestStartup(fixture, ConfigureClient, registerBeforeAbp)));
    }

    private sealed class WebhookTestStartup(
        WebhookTransportTestFixture fixture, Action<IServiceCollection> configure, bool registerBeforeAbp)
    {
        public IServiceProvider ConfigureServices(IServiceCollection services)
        {
            services.AddMvc();
            if (registerBeforeAbp)
            {
                configure(services);
            }

            services.AddAbpWithoutCreatingServiceProvider<AppModule>(options => options.SetupTest());
            if (!registerBeforeAbp)
            {
                configure(services);
            }

            var bootstrapper = (AbpBootstrapper)services.Single(service =>
                service.ServiceType == typeof(AbpBootstrapper)).ImplementationInstance;
            bootstrapper.IocManager.IocContainer.Register(Component.For<IWebhookManager>().Instance(fixture.Manager).IsDefault());
            return WindsorRegistrationHelper.CreateServiceProvider(bootstrapper.IocManager.IocContainer, services);
        }

        public void Configure(IApplicationBuilder app)
        {
            app.UseAbp();
        }
    }

    private sealed class RecordingHandler : DelegatingHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            request.Headers.Add("X-Additional-Handler", "fixture");
            return base.SendAsync(request, cancellationToken);
        }
    }

    private sealed class ApplicationTransport : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = new StringContent("application transport receipt")
            });
        }
    }
}
