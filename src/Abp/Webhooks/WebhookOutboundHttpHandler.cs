using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Abp.Webhooks;

internal sealed class WebhookOutboundHttpHandler : HttpMessageHandler
{
    // 默认路径只连接普通公网单播地址。保留地址和地址转换前缀按拒绝处理。
    private static readonly IPNetwork[] NonPublicIpv4Networks =
    [
        IPNetwork.Parse("0.0.0.0/8"),
        IPNetwork.Parse("10.0.0.0/8"),
        IPNetwork.Parse("100.64.0.0/10"),
        IPNetwork.Parse("127.0.0.0/8"),
        IPNetwork.Parse("169.254.0.0/16"),
        IPNetwork.Parse("172.16.0.0/12"),
        IPNetwork.Parse("192.0.0.0/24"),
        IPNetwork.Parse("192.0.2.0/24"),
        IPNetwork.Parse("192.88.99.0/24"),
        IPNetwork.Parse("192.168.0.0/16"),
        IPNetwork.Parse("198.18.0.0/15"),
        IPNetwork.Parse("198.51.100.0/24"),
        IPNetwork.Parse("203.0.113.0/24"),
        IPNetwork.Parse("224.0.0.0/3")
    ];

    private static readonly IPNetwork GlobalIpv6Network = IPNetwork.Parse("2000::/3");

    private static readonly IPNetwork[] NonPublicIpv6Networks =
    [
        IPNetwork.Parse("2001::/23"),
        IPNetwork.Parse("2001:db8::/32"),
        IPNetwork.Parse("2002::/16"),
        IPNetwork.Parse("3ffe::/16"),
        IPNetwork.Parse("3fff::/20")
    ];

    private readonly Func<Uri, bool> _isDirectConnection;
    private readonly HttpMessageInvoker _transport;

    internal WebhookOutboundHttpHandler()
        : this(uri => HttpClient.DefaultProxy.IsBypassed(uri),
            (host, token) => Dns.GetHostAddressesAsync(host, token), ConnectAsync)
    {
    }

    internal WebhookOutboundHttpHandler(
        Func<Uri, bool> isDirectConnection,
        Func<string, CancellationToken, Task<IPAddress[]>> resolve,
        Func<IPAddress[], int, CancellationToken, ValueTask<Stream>> connect)
    {
        _isDirectConnection = isDirectConnection;
        _transport = new HttpMessageInvoker(new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseProxy = false,
            ConnectCallback = async (context, cancellationToken) =>
            {
                IPAddress[] addresses;
                try
                {
                    addresses = await resolve(context.DnsEndPoint.Host, cancellationToken).ConfigureAwait(false);
                }
                catch (SocketException)
                {
                    throw new OutboundPolicyException("the destination address could not be resolved.");
                }

                if (addresses.Length == 0)
                {
                    throw new OutboundPolicyException("the destination address could not be resolved.");
                }

                if (addresses.Any(address => !IsPublicAddress(address)))
                {
                    throw new OutboundPolicyException("the destination address is outside the public address policy.");
                }

                // 使用已核验的地址建立连接，避免传输再次按主机名解析。
                return await connect(addresses, context.DnsEndPoint.Port, cancellationToken).ConfigureAwait(false);
            }
        });
    }

    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        return SendAsync(request, cancellationToken).GetAwaiter().GetResult();
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri is not { IsAbsoluteUri: true, Scheme: "http" or "https" } uri)
        {
            throw new OutboundPolicyException("the destination must use HTTP or HTTPS.");
        }

        if (!_isDirectConnection(uri))
        {
            throw new OutboundPolicyException("the destination requires a proxy.");
        }

        // HTTP/3 不调用 ConnectCallback，默认传输只能协商经该回调建立的连接。
        if (request.Version.Major > 2 || request.VersionPolicy == HttpVersionPolicy.RequestVersionOrHigher)
        {
            throw new OutboundPolicyException("the requested HTTP protocol does not guarantee destination verification.");
        }

        HttpResponseMessage response;
        try
        {
            response = await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException exception) when (exception.InnerException is OutboundPolicyException policyFailure)
        {
            // 底层异常信息可能带有主机名。失败登记只保留固定的策略原因。
            throw new HttpRequestException(policyFailure.Message, exception);
        }

        if ((int)response.StatusCode is >= 300 and < 400 && response.Headers.Contains("Location"))
        {
            response.Dispose();
            throw new OutboundPolicyException("automatic redirection is disabled.");
        }

        return response;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _transport.Dispose();
        }

        base.Dispose(disposing);
    }

    private static bool IsPublicAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return address.AddressFamily switch
        {
            AddressFamily.InterNetwork => !NonPublicIpv4Networks.Any(network => network.Contains(address)),
            AddressFamily.InterNetworkV6 => address.ScopeId == 0 && GlobalIpv6Network.Contains(address) &&
                                            !NonPublicIpv6Networks.Any(network => network.Contains(address)),
            _ => false
        };
    }

    private static async ValueTask<Stream> ConnectAsync(
        IPAddress[] addresses, int port, CancellationToken cancellationToken)
    {
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(addresses, port, cancellationToken).ConfigureAwait(false);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    private sealed class OutboundPolicyException(string reason) : HttpRequestException("Webhook outbound policy: " + reason);
}
