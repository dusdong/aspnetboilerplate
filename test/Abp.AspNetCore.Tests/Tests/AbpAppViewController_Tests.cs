using System;
using System.Net;
using System.Threading.Tasks;
using Abp.AspNetCore.App;
using Abp.AspNetCore.Configuration;
using Abp.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Abp.AspNetCore.Tests;

public class AbpAppViewController_Tests
{
    private const string Url = "/AbpAppView/Load";
    private const string OverviewView = "~/App/Views/Overview.cshtml";
    private const string SharedView = "~/Shared/Views/Welcome.cshtml";
    private const string NonRazorView = "~/App/Views/Overview.html";
    private const string OverviewContent = "<p ng-bind=\"overview.title\">App overview</p>";
    private const string SharedContent = "<p>Welcome</p>";

    [Fact]
    public async Task Should_Reject_A_Registered_View_By_Default()
    {
        await AssertRejectedAsync(OverviewView);
    }

    [Fact]
    public async Task Should_Reject_A_Registered_View_When_Explicitly_Disabled()
    {
        await AssertRejectedAsync(OverviewView, options =>
        {
            options.IsAppViewLoadingEnabled = false;
            options.AppViewAllowedPathPrefixes.Add("/App/Views/");
        });
    }

    [Theory]
    [InlineData(OverviewView)]
    [InlineData("/App/Views/Overview.cshtml")]
    [InlineData("App/Views/Overview.cshtml")]
    public async Task Should_Render_A_Registered_View_When_Enabled_With_An_Empty_List(string viewUrl)
    {
        var viewEngine = new RecordingViewEngine();
        using var server = CreateServer(viewEngine, options => options.IsAppViewLoadingEnabled = true);
        using var client = server.CreateClient();
        using var response = await client.GetAsync(QueryHelpers.AddQueryString(Url, "viewUrl", viewUrl));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldBe(OverviewContent);
        viewEngine.SelectionCount.ShouldBe(1);
        viewEngine.RenderCount.ShouldBe(1);
    }

    [Fact]
    public async Task Should_Ignore_Blank_Prefixes_And_Use_The_Configured_Directory()
    {
        var viewEngine = new RecordingViewEngine();
        using var server = CreateServer(viewEngine, options =>
        {
            options.IsAppViewLoadingEnabled = true;
            options.AppViewAllowedPathPrefixes.AddRange(new[] { "", "  ", " ~/App/Views ", null });
        });
        using var client = server.CreateClient();
        using var denied = await client.GetAsync(QueryHelpers.AddQueryString(Url, "viewUrl", SharedView));

        denied.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        viewEngine.SelectionCount.ShouldBe(0);
        viewEngine.RenderCount.ShouldBe(0);

        using var allowed = await client.GetAsync(QueryHelpers.AddQueryString(Url, "viewUrl", OverviewView));

        allowed.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await allowed.Content.ReadAsStringAsync()).ShouldBe(OverviewContent);
        viewEngine.SelectionCount.ShouldBe(1);
        viewEngine.RenderCount.ShouldBe(1);
    }

    [Fact]
    public async Task Should_Reject_An_Adjacent_Directory_With_A_Common_Name_Prefix()
    {
        await AssertRejectedAsync(OverviewView, options =>
        {
            options.IsAppViewLoadingEnabled = true;
            options.AppViewAllowedPathPrefixes.Add("/App/View");
        });
    }

    [Fact]
    public async Task Should_Reject_A_Directory_With_Different_Casing()
    {
        await AssertRejectedAsync(OverviewView, options =>
        {
            options.IsAppViewLoadingEnabled = true;
            options.AppViewAllowedPathPrefixes.Add("/app/views/");
        });
    }

    [Fact]
    public async Task Should_Reject_A_View_When_All_Configured_Prefixes_Are_Blank()
    {
        await AssertRejectedAsync(OverviewView, options =>
        {
            options.IsAppViewLoadingEnabled = true;
            options.AppViewAllowedPathPrefixes.AddRange(new[] { null, "", "  " });
        });
    }

    [Fact]
    public async Task Should_Reject_A_Registered_Non_Razor_Resource()
    {
        await AssertRejectedAsync(NonRazorView, options => options.IsAppViewLoadingEnabled = true);
    }

    [Fact]
    public async Task Should_Reject_A_Request_Without_A_View_Value()
    {
        await AssertRejectedAsync(null, options => options.IsAppViewLoadingEnabled = true);
    }

    [Fact]
    public void Should_Allow_Existing_Construction_And_Inheritance_Without_A_Request()
    {
        new AbpAppViewController().Load(OverviewView).ShouldBeOfType<NotFoundResult>();
        new DerivedAppViewController().Load(OverviewView).ShouldBeOfType<NotFoundResult>();
    }

    [Fact]
    public void Should_Reject_A_Request_Without_Request_Services()
    {
        var controller = new AbpAppViewController
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        controller.Load(OverviewView).ShouldBeOfType<NotFoundResult>();
    }

    [Fact]
    public void Should_Reject_A_Request_Without_An_Options_Service()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var controller = new AbpAppViewController
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { RequestServices = services }
            }
        };

        controller.Load(OverviewView).ShouldBeOfType<NotFoundResult>();
    }

    private static async Task AssertRejectedAsync(string viewUrl, Action<AbpAppViewOptions> configure = null)
    {
        var viewEngine = new RecordingViewEngine();
        using var server = CreateServer(viewEngine, configure);
        using var client = server.CreateClient();
        var requestUrl = viewUrl == null ? Url : QueryHelpers.AddQueryString(Url, "viewUrl", viewUrl);
        using var response = await client.GetAsync(requestUrl);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        viewEngine.SelectionCount.ShouldBe(0);
        viewEngine.RenderCount.ShouldBe(0);
    }

    private static TestServer CreateServer(RecordingViewEngine viewEngine, Action<AbpAppViewOptions> configure)
    {
        return new TestServer(new WebHostBuilder()
            .UseStartup<Startup>()
            .ConfigureServices(services =>
            {
                if (configure != null)
                {
                    services.Configure<AbpAppViewOptions>(configure);
                }

                services.PostConfigure<MvcViewOptions>(options => options.ViewEngines.Insert(0, viewEngine));
            }));
    }

    private sealed class DerivedAppViewController : AbpAppViewController
    {
    }

    private sealed class RecordingViewEngine : IViewEngine
    {
        public int SelectionCount { get; private set; }

        public int RenderCount { get; private set; }

        public ViewEngineResult FindView(ActionContext context, string viewName, bool isMainPage)
        {
            return SelectView(viewName);
        }

        public ViewEngineResult GetView(string executingFilePath, string viewPath, bool isMainPage)
        {
            return SelectView(viewPath);
        }

        private ViewEngineResult SelectView(string viewPath)
        {
            SelectionCount++;
            var content = viewPath switch
            {
                OverviewView => OverviewContent,
                SharedView => SharedContent,
                NonRazorView => "<p>Static overview</p>",
                _ => null
            };

            return content == null
                ? ViewEngineResult.NotFound(viewPath, Array.Empty<string>())
                : ViewEngineResult.Found(viewPath, new RecordingView(this, viewPath, content));
        }

        private sealed class RecordingView(RecordingViewEngine engine, string path, string content) : IView
        {
            public string Path { get; } = path;

            public Task RenderAsync(ViewContext context)
            {
                engine.RenderCount++;
                return context.Writer.WriteAsync(content);
            }
        }
    }
}
