using System.Reflection;
using BTCPayServer.Plugins.LightningTerminal.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BTCPayServer.Plugins.LightningTerminal.UnitTests;

/// <summary>
/// Pins that nothing the controller serves is kept by the browser.
/// </summary>
/// <remarks>
/// Connect's redirect, the minted-session page and a revealed account macaroon carry credentials in
/// the response itself. Losing the attribute changes nothing anyone would see, so only a test notices.
/// </remarks>
public class ResponseCachingTests
{
    [Fact]
    public void EveryResponseIsSentNoStore()
    {
        // Runs the filter the controller's attribute creates and reads the header it writes, rather than
        // checking the attribute's properties - the header is what the browser acts on.
        var attribute = typeof(UILightningTerminalController).GetCustomAttribute<ResponseCacheAttribute>();
        Assert.NotNull(attribute);

        var services = new ServiceCollection().AddLogging().AddOptions().BuildServiceProvider();
        var filter = (IActionFilter)attribute.CreateInstance(services);
        var httpContext = new DefaultHttpContext();
        var context = new ActionExecutingContext(
            new ActionContext(httpContext, new RouteData(), new ActionDescriptor()),
            [filter],
            new Dictionary<string, object?>(),
            controller: new object());

        filter.OnActionExecuting(context);

        var directives = httpContext.Response.Headers.CacheControl.ToString()
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains("no-store", directives);
    }

    [Fact]
    public void NoActionReplacesTheControllersNoStore()
    {
        // MVC applies only the closest ResponseCache attribute, so one on an action would replace the
        // controller's outright rather than add to it.
        var overriding = typeof(UILightningTerminalController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<ResponseCacheAttribute>() is { NoStore: false })
            .Select(method => method.Name)
            .ToArray();

        Assert.Empty(overriding);
    }
}
