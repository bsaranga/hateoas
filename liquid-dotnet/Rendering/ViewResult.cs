using Microsoft.AspNetCore.Antiforgery;

namespace Hateoas.Liquid.Rendering;

/// <summary>
/// What an endpoint returns to send an HTML page: the minimal-API counterpart of
/// MVC's View(). The page is rendered fully in memory before anything is written,
/// so a template error becomes a clean 500 instead of half a page with a 200.
/// </summary>
public sealed class ViewResult(string view, object? model = null) : IResult
{
    /// <summary>Layout template name; null renders the view alone (fragments, emails).</summary>
    public string? Layout { get; init; } = "_layout";
    public string? Title { get; init; }
    public int StatusCode { get; init; } = StatusCodes.Status200OK;

    /// <summary>Set on pages that contain a POST form. Exposes antiforgery.field / antiforgery.token.</summary>
    public bool Antiforgery { get; init; }

    public async Task ExecuteAsync(HttpContext http)
    {
        var path = http.Request.Path;
        var extras = new Dictionary<string, object?>
        {
            ["title"] = Title ?? "Hateoas",
            ["path"] = path.Value,
            ["year"] = DateTimeOffset.UtcNow.Year,
            // Which nav link is current; decided here so every page shares one rule.
            ["nav_current"] = path.Value switch
            {
                "/examples" => "examples",
                "/examples/catalog/new" => "new",
                _ when path.StartsWithSegments("/examples/catalog") => "catalog",
                _ => "",
            },
        };

        if (Antiforgery)
        {
            // Sets a cookie, so it has to happen before the response starts.
            var tokens = http.RequestServices.GetRequiredService<IAntiforgery>().GetAndStoreTokens(http);
            extras["antiforgery"] = new Dictionary<string, object?>
            {
                ["field"] = tokens.FormFieldName,
                ["token"] = tokens.RequestToken,
            };
        }

        var renderer = http.RequestServices.GetRequiredService<ViewRenderer>();
        var html = await renderer.RenderAsync(view, model, Layout, extras);

        http.Response.StatusCode = StatusCode;
        http.Response.ContentType = "text/html; charset=utf-8";
        await http.Response.WriteAsync(html, http.RequestAborted);
    }
}

/// <summary>Shorthand for endpoints: <c>return Page.View("products/list", vm, "Products");</c></summary>
public static class Page
{
    public static ViewResult View(string view, object? model = null, string? title = null) =>
        new(view, model) { Title = title };

    /// <summary>A page with a POST form: includes the antiforgery token.</summary>
    public static ViewResult Form(string view, object? model = null, string? title = null, int statusCode = StatusCodes.Status200OK) =>
        new(view, model) { Title = title, Antiforgery = true, StatusCode = statusCode };

    /// <summary>A view with no layout, e.g. an HTML fragment for htmx or fetch().</summary>
    public static ViewResult Fragment(string view, object? model = null) =>
        new(view, model) { Layout = null };
}
