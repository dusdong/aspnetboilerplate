#nullable enable annotations
namespace Abp.OpenTelemetry.Constants
{
    public static class OpenTelemetryAttributeName
    {
        public static class Deployment
        {
            public const string Environment = "deployment.environment";
        }
        public static class EndUser
        {
            public const string Id = "enduser.id";
            public const string Role = "enduser.role";
            public const string Scope = "enduser.scope";
        }
        public static class Host
        {
            public const string Name = "host.name";
        }
        public static class Http
        {
            public const string Scheme = "http.scheme";
            public const string Flavor = "http.flavor";
            public const string ClientIP = "http.client_ip";
            public const string RequestContentLength = "http.request_content_length";
            public const string RequestContentType = "http.request_content_type";
            public const string ResponseContentLength = "http.response_content_length";
            public const string ResponseContentType = "http.response_content_type";
        }
        public static class Service
        {
            public const string Name = "service.name";
        }
    }
}

namespace Abp.OpenTelemetry.Metric.SLO
{
    public enum ObjectiveType
    {
        SuccessRate = 0,
        LatencyThreshold = 1,
        SuccessAndLatency = 2,
    }
    public enum ObjectivePercentile
    {
        P90 = 900,
        P95 = 950,
        P99 = 990,
        P99_9 = 999,
    }
    public enum ObjectiveLatency
    {
        Ms5 = 5,
        Ms10 = 10,
        Ms25 = 25,
        Ms50 = 50,
        Ms75 = 75,
        Ms100 = 100,
        Ms250 = 250,
        Ms500 = 500,
        Ms750 = 750,
        Ms1000 = 1000,
        Ms2500 = 2500,
        Ms5000 = 5000,
        Ms7500 = 7500,
        Ms10000 = 10000,
    }
}
