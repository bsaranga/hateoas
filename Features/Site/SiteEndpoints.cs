using Hateoas.Web;

namespace Hateoas.Features.Site;

public static class SiteEndpoints
{
    public static IEndpointRouteBuilder MapSite(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/", () => Page.View(HomePage.From(), "Home"));
        routes.MapGet("/about", () => Page.View(new AboutPage(), "About"));
        return routes;
    }
}
