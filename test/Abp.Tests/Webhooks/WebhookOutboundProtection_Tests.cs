using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Transactions;
using Abp.Domain.Uow;
using Abp.Webhooks;
using Abp.Webhooks.BackgroundWorker;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Abp.Tests.Webhooks;

public class WebhookOutboundProtection_Tests
{
    [Fact]
    public async Task Should_Deliver_And_Store_The_Signed_Notification()
    {
        using var fixture = new WebhookTransportTestFixture();
        var receive = fixture.ReceiveAsync(HttpStatusCode.Accepted, "received");

        var attemptId = await fixture.CreateCoreSender().SendWebhookAsync(fixture.Args);

        fixture.AssertNotification(await receive);
        fixture.AssertAttempt(attemptId, HttpStatusCode.Accepted, "received");
        fixture.ConnectionCount.ShouldBe(1);
    }

    [Fact]
    public async Task Should_Record_The_Receiver_Failure_Response()
    {
        using var fixture = new WebhookTransportTestFixture();
        var receive = fixture.ReceiveAsync(HttpStatusCode.ServiceUnavailable, "try again");

        await fixture.AssertFailureAsync(fixture.CreateCoreSender());

        fixture.AssertNotification(await receive);
        fixture.AssertAttempt(fixture.Attempts.Single().Id, HttpStatusCode.ServiceUnavailable, "try again");
    }

    [Fact]
    public async Task Should_Report_Timeout_Using_The_Configured_Duration()
    {
        using var fixture = new WebhookTransportTestFixture();
        fixture.Configuration.TimeoutDuration = TimeSpan.FromMilliseconds(400);
        var connected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var handler = fixture.CreateProtectedHandler(async (_, token) =>
        {
            connected.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return [];
        });

        await fixture.AssertFailureAsync(new DefaultWebhookSender(fixture.Configuration, fixture.Manager, () => handler))
            .WaitAsync(TimeSpan.FromSeconds(5));

        connected.Task.IsCompletedSuccessfully.ShouldBeTrue();
        fixture.AssertAttempt(fixture.Attempts.Single().Id, HttpStatusCode.RequestTimeout, "Request Timeout");
        fixture.AssertNoDelivery();
    }

    [Fact]
    public async Task Should_Reject_The_Default_Local_Destination()
    {
        using var fixture = new WebhookTransportTestFixture();
        fixture.Args.WebhookUri = fixture.LocalUri;

        await fixture.AssertFailureAsync(new DefaultWebhookSender(fixture.Configuration, fixture.Manager));

        fixture.AssertPolicyFailure("outside the public address policy");
        fixture.AssertNoDelivery();
    }

    [Fact]
    public async Task Should_Reject_Mixed_Public_And_Private_Dns_Answers()
    {
        using var fixture = new WebhookTransportTestFixture();

        await fixture.AssertFailureAsync(fixture.CreateCoreSender([WebhookTransportTestFixture.PublicAddress, IPAddress.Loopback]));

        fixture.AssertPolicyFailure("outside the public address policy");
        fixture.AssertNoDelivery();
    }

    [Fact]
    public async Task Should_Record_An_Unresolved_Destination_Without_Delivery()
    {
        using var fixture = new WebhookTransportTestFixture();
        int resolveCount = 0;
        using var handler = fixture.CreateProtectedHandler((_, _) =>
        {
            resolveCount++;
            throw new SocketException((int)SocketError.HostNotFound);
        });

        await fixture.AssertFailureAsync(new DefaultWebhookSender(fixture.Configuration, fixture.Manager, () => handler));

        resolveCount.ShouldBe(1);
        fixture.AssertPolicyFailure("could not be resolved");
        fixture.AssertNoDelivery();
    }

    [Theory]
    [InlineData("192.0.2.10")]
    [InlineData("100.64.12.34")]
    [InlineData("fe80::20")]
    [InlineData("fd00::20")]
    [InlineData("::ffff:127.0.0.1")]
    [InlineData("2001:db8::20")]
    [InlineData("224.0.0.1")]
    public async Task Should_Reject_Non_Public_Address_Classes(string address)
    {
        using var fixture = new WebhookTransportTestFixture();

        await fixture.AssertFailureAsync(fixture.CreateCoreSender([IPAddress.Parse(address)]));

        fixture.AssertPolicyFailure("outside the public address policy");
        fixture.AssertNoDelivery();
    }

    [Fact]
    public async Task Should_Refuse_Proxy_And_Unverified_Http_Protocol()
    {
        using var fixture = new WebhookTransportTestFixture();
        var resolveCount = 0;
        Func<string, CancellationToken, Task<IPAddress[]>> resolve = (_, _) =>
        {
            resolveCount++;
            return Task.FromResult(new[] { WebhookTransportTestFixture.PublicAddress });
        };
        using var proxied = new HttpClient(fixture.CreateProtectedHandler(resolve, _ => false));
        using var direct = new HttpClient(fixture.CreateProtectedHandler(resolve));

        var proxy = await Should.ThrowAsync<HttpRequestException>(() => proxied.GetAsync(fixture.Args.WebhookUri));
        proxy.Message.ShouldBe("Webhook outbound policy: the destination requires a proxy.");
        using var request = new HttpRequestMessage(HttpMethod.Post, fixture.Args.WebhookUri)
        {
            Version = HttpVersion.Version30,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact
        };
        var protocol = await Should.ThrowAsync<HttpRequestException>(() => direct.SendAsync(request));
        protocol.Message.ShouldStartWith("Webhook outbound policy:");
        resolveCount.ShouldBe(0);
        fixture.AssertNoDelivery();
    }

    [Fact]
    public async Task Should_Record_Redirection_And_Never_Deliver_To_The_Following_Receiver()
    {
        using var first = new WebhookTransportTestFixture();
        using var following = new WebhookTransportTestFixture();
        var receive = first.ReceiveAsync(HttpStatusCode.TemporaryRedirect, "redirect", following.LocalUri);

        await first.AssertFailureAsync(first.CreateCoreSender());

        first.AssertNotification(await receive);
        first.AssertPolicyFailure("automatic redirection is disabled");
        following.AssertNoDelivery();
    }

    [Fact]
    public async Task Should_Keep_Retry_Once_And_Deactivation_In_The_Original_Tenant()
    {
        using var fixture = new WebhookTransportTestFixture();
        var subscription = Substitute.For<IWebhookSubscriptionManager>();
        var job = new WebhookSenderJob(
            fixture.Configuration, subscription, fixture.Store, fixture.CreateCoreSender([IPAddress.Loopback]))
        {
            UnitOfWorkManager = fixture.UnitOfWorkManager
        };
        var args = fixture.Args;
        fixture.Configuration.IsAutomaticSubscriptionDeactivationEnabled = true;
        fixture.Configuration.MaxSendAttemptCount = 2;
        fixture.Configuration.MaxConsecutiveFailCountBeforeDeactivateSubscription = 2;
        fixture.Store.HasXConsecutiveFailAsync(args.TenantId, args.WebhookSubscriptionId, 2)
            .Returns(_ => fixture.Attempts.Count >= 2);

        await Should.ThrowAsync<Exception>(() => job.ExecuteAsync(args));
        fixture.Attempts.Count.ShouldBe(1);
        await subscription.DidNotReceive().ActivateWebhookSubscriptionAsync(args.WebhookSubscriptionId, false);

        await job.ExecuteAsync(args);
        fixture.Attempts.Count.ShouldBe(2);
        fixture.UnitOfWorkManager.Current.Received(1).SetTenantId(args.TenantId);
        await subscription.Received(1).ActivateWebhookSubscriptionAsync(args.WebhookSubscriptionId, false);

        fixture.Configuration.MaxSendAttemptCount = 1;
        await job.ExecuteAsync(args);
        fixture.Attempts.Count.ShouldBe(2);
        await fixture.Store.Received(3).GetSendAttemptCountAsync(args.TenantId, args.WebhookEventId, args.WebhookSubscriptionId);

        args.TryOnce = true;
        fixture.Configuration.IsAutomaticSubscriptionDeactivationEnabled = false;
        await job.ExecuteAsync(args);
        fixture.Attempts.Count.ShouldBe(3);
        await fixture.Store.Received(3).GetSendAttemptCountAsync(args.TenantId, args.WebhookEventId, args.WebhookSubscriptionId);
        fixture.Attempts.ShouldAllBe(attempt => attempt.TenantId == args.TenantId && attempt.ResponseStatusCode == null);
        fixture.AssertNoDelivery();
    }
}

// 在本机接收实际 HTTP 字节。测试替身将已核验的合成地址映射至环回监听器。
public sealed class WebhookTransportTestFixture : IDisposable
{
    internal static readonly IPAddress PublicAddress = IPAddress.Parse("45.0.0.1");
    private const string Secret = "component-fixture-only";
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    public string LocalUri { get; }
    public int ConnectionCount { get; private set; }
    public WebhookSenderArgs Args { get; }
    public IWebhooksConfiguration Configuration { get; } = new WebhooksConfiguration();
    public IWebhookSendAttemptStore Store { get; } = Substitute.For<IWebhookSendAttemptStore>();
    public IUnitOfWorkManager UnitOfWorkManager { get; } = Substitute.For<IUnitOfWorkManager>();
    public WebhookManager Manager { get; }
    public List<WebhookSendAttempt> Attempts { get; } = [];

    public WebhookTransportTestFixture()
    {
        _listener.Start();
        LocalUri = $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/notification";
        Args = new WebhookSenderArgs
        {
            WebhookUri = $"http://receiver.test:{((IPEndPoint)_listener.LocalEndpoint).Port}/notification",
            TenantId = 42,
            WebhookEventId = Guid.NewGuid(),
            WebhookSubscriptionId = Guid.NewGuid(),
            WebhookName = "Fixture.Notification",
            SendExactSameData = true,
            Data = "{\"event\":\"component check\"}",
            Secret = Secret,
            Headers = new Dictionary<string, string> { ["X-Notification-Type"] = "component-check" }
        };
        Configuration.TimeoutDuration = TimeSpan.FromSeconds(5);
        UnitOfWorkManager.Current.Returns(Substitute.For<IActiveUnitOfWork>());
        UnitOfWorkManager.Begin().Returns(Substitute.For<IUnitOfWorkCompleteHandle>());
        UnitOfWorkManager.Begin(TransactionScopeOption.Required).Returns(Substitute.For<IUnitOfWorkCompleteHandle>());
        Store.InsertAsync(Arg.Do<WebhookSendAttempt>(attempt =>
        {
            attempt.Id = Guid.NewGuid();
            Attempts.Add(attempt);
        })).Returns(Task.CompletedTask);
        Store.GetAsync(Arg.Any<int?>(), Arg.Any<Guid>()).Returns(call => Attempts.Single(attempt =>
            attempt.TenantId == call.ArgAt<int?>(0) && attempt.Id == call.ArgAt<Guid>(1)));
        Store.GetSendAttemptCountAsync(Args.TenantId, Args.WebhookEventId, Args.WebhookSubscriptionId)
            .Returns(_ => Attempts.Count);
        Manager = new WebhookManager(Configuration, Store) { UnitOfWorkManager = UnitOfWorkManager };
    }

    internal DefaultWebhookSender CreateCoreSender(IPAddress[] addresses = null)
    {
        return new DefaultWebhookSender(Configuration, Manager, () =>
            CreateProtectedHandler((_, _) => Task.FromResult(addresses ?? [PublicAddress])));
    }

    public HttpMessageHandler CreateProtectedClientHandler(bool resolveDestination = true)
    {
        return CreateProtectedHandler((_, _) =>
            Task.FromResult(resolveDestination ? new[] { PublicAddress } : []));
    }

    internal WebhookOutboundHttpHandler CreateProtectedHandler(
        Func<string, CancellationToken, Task<IPAddress[]>> resolve, Func<Uri, bool> isDirect = null)
    {
        return new WebhookOutboundHttpHandler(isDirect ?? (_ => true), resolve, async (addresses, port, token) =>
        {
            addresses.ShouldBe([PublicAddress]);
            port.ShouldBe(((IPEndPoint)_listener.LocalEndpoint).Port);
            var client = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                await client.ConnectAsync(IPAddress.Loopback, port, token);
                ConnectionCount++;
                return new NetworkStream(client, ownsSocket: true);
            }
            catch
            {
                client.Dispose();
                throw;
            }
        });
    }

    public async Task<RecordedRequest> ReceiveAsync(HttpStatusCode status, string content, string location = null)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var client = await _listener.AcceptTcpClientAsync(timeout.Token);
        using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        var requestLine = await reader.ReadLineAsync(timeout.Token);
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string header;
        while (!string.IsNullOrEmpty(header = await reader.ReadLineAsync(timeout.Token)))
        {
            var parts = header.Split(':', 2);
            headers[parts[0]] = parts[1].Trim();
        }

        var body = new char[int.Parse(headers["Content-Length"])];
        await reader.ReadBlockAsync(body, timeout.Token);
        var disposition = location == null ? "" : $"Location: {location}\r\n";
        var response = $"HTTP/1.1 {(int)status} Fixture\r\nContent-Length: {Encoding.UTF8.GetByteCount(content)}\r\n" +
                       $"Connection: close\r\n{disposition}\r\n{content}";
        await stream.WriteAsync(Encoding.UTF8.GetBytes(response), timeout.Token);
        return new RecordedRequest(requestLine, headers, new string(body));
    }

    public void AssertNotification(RecordedRequest request)
    {
        request.RequestLine.ShouldBe("POST /notification HTTP/1.1");
        request.Headers["Content-Type"].ShouldBe("application/json; charset=utf-8");
        request.Headers["X-Notification-Type"].ShouldBe("component-check");
        request.Body.ShouldBe(Args.Data);
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(Secret), Encoding.UTF8.GetBytes(request.Body));
        request.Headers["abp-webhook-signature"].ShouldBe("sha256=" + BitConverter.ToString(hash));
    }

    public void AssertAttempt(Guid attemptId, HttpStatusCode? status, string response)
    {
        var attempt = Attempts.Single();
        attempt.Id.ShouldBe(attemptId);
        attempt.TenantId.ShouldBe(Args.TenantId);
        attempt.WebhookEventId.ShouldBe(Args.WebhookEventId);
        attempt.WebhookSubscriptionId.ShouldBe(Args.WebhookSubscriptionId);
        attempt.ResponseStatusCode.ShouldBe(status);
        attempt.Response.ShouldBe(response);
        Store.Received(1).GetAsync(Args.TenantId, attemptId);
        Store.Received(1).UpdateAsync(attempt);
    }

    public async Task AssertFailureAsync(IWebhookSender sender)
    {
        var failure = await Should.ThrowAsync<Exception>(() => sender.SendWebhookAsync(Args));
        failure.Message.ShouldBe($"Webhook sending attempt failed. WebhookSendAttempt id: {Attempts.Single().Id}");
    }

    public void AssertPolicyFailure(string reason)
    {
        var attempt = Attempts.Single();
        attempt.Response.ShouldStartWith("Webhook outbound policy:");
        attempt.Response.ShouldContain(reason);
        attempt.Response.ShouldNotContain(Secret);
        attempt.Response.ShouldNotContain(Args.Data);
        AssertAttempt(attempt.Id, null, attempt.Response);
    }

    public void AssertNoDelivery()
    {
        ConnectionCount.ShouldBe(0);
        _listener.Pending().ShouldBeFalse();
    }

    public void Dispose()
    {
        _listener.Dispose();
    }

    public sealed record RecordedRequest(string RequestLine, Dictionary<string, string> Headers, string Body);
}
