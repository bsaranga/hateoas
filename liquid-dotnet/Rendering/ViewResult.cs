namespace Hateoas.Liquid.Rendering;

/// <summary>
/// What an endpoint returns to send an HTML page. The page is rendered fully in
/// memory before anything is written, so a template error becomes a clean 500.
/// </summary>
public sealed class ViewResult(string view, object? model = null) : IResult
{
    /// <summary>Layout template name; null renders the view alone.</summary>
    public string? Layout { get; init; } = "_layout";
    public string? Title { get; init; }
    public int StatusCode { get; init; } = StatusCodes.Status200OK;

    public async Task ExecuteAsync(HttpContext http)
    {
        // Top-level variables every template can read.
        var extras = new Dictionary<string, object?>
        {
            ["title"] = Title ?? "Hateoas",
            ["year"] = DateTimeOffset.UtcNow.Year,
            ["path"] = http.Request.Path.Value,
        };

        var renderer = http.RequestServices.GetRequiredService<ViewRenderer>();
        var html = await renderer.RenderAsync(view, model, Layout, extras);

        http.Response.StatusCode = StatusCode;
        http.Response.ContentType = "text/html; charset=utf-8";
        await http.Response.WriteAsync(html, http.RequestAborted);
    }
}

/// <summary>Shorthand for endpoints: <c>return Page.View("home", model, "Home");</c></summary>
public static class Page
{
    public static ViewResult View(string view, object? model = null, string? title = null, int statusCode = StatusCodes.Status200OK) =>
        new(view, model) { Title = title, StatusCode = statusCode };

    /// <summary>
    /// Renders the view inside a specific layout template (name relative to Views/, no extension).
    /// Pass <c>null</c> to render the view alone — no layout at all.
    /// </summary>
    public static ViewResult View(string view, object? model, string? title, string? layout, int statusCode = StatusCodes.Status200OK) =>
        new(view, model) { Title = title, Layout = layout, StatusCode = statusCode };
}
