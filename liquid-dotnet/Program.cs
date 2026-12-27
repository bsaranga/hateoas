using Hateoas.Liquid.Rendering;
using Hateoas.Liquid.Models;
using Hateoas.Liquid.Services;
using Microsoft.Extensions.FileProviders;

// Endpoint → ViewResult → ViewRenderer → FluidTemplateEngine → HTML.
// Search is the same URL either way: a fragment for htmx, a full page for everyone else.

var builder = WebApplication.CreateSlimBuilder(args);

builder.Services.AddSingleton<ITemplateEngine>(sp =>
{
    var env = sp.GetRequiredService<IWebHostEnvironment>();
    var views = new PhysicalFileProvider(Path.Combine(env.ContentRootPath, "Views"));
    return new FluidTemplateEngine(views, cache: !env.IsDevelopment());
});
builder.Services.AddSingleton<ViewRenderer>();
builder.Services.AddSingleton<SearchService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
}

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(Path.Combine(app.Environment.ContentRootPath, "static")),
    RequestPath = "/static",
});

app.MapGet("/", () => Page.View("home", HomeModel.Sample(), "Home"));

app.MapGet("/search", (HttpContext http, string? q, SearchService search) =>
{
    var model = new SearchModel(q ?? "", search.Search(q ?? ""));

    // One URL, two representations. Branch on HX-Request-Type, not HX-Request:
    // boosted links send HX-Request too and must get the full page.
    http.Response.Headers.Vary = "HX-Request-Type";
    var isFragment = string.Equals(http.Request.Headers["HX-Request-Type"], "partial", StringComparison.OrdinalIgnoreCase);

    return isFragment
        ? Page.View("search-fragment", model, title: null, layout: null)
        : Page.View("search", model, "Search");
});

// Empty 200 so htmx can clear #results on blur. 204 would mean "do not swap".
app.MapGet("/search/clear", () => Results.Content("", "text/html; charset=utf-8"));

app.Map("/error", () => Page.View("errors/500", null, "Something went wrong", 500));
app.MapFallback(() => Page.View("errors/404", null, "Not found", 404));

app.Run();

/// <summary>What the home page shows. Formatting and copy live here, not in the template.</summary>
public sealed record HomeModel(string Message, MessageCard Card)
{
    public static HomeModel Sample() => new(
        Message: "A minimal Kestrel + Fluid page. The layout wraps the view; one partial is included below.",
        Card: new MessageCard(
            Title: "Included partial",
            Body: "This block is rendered by partials/message.liquid. An {% include %} sees the same variables as the page that includes it."));
}

public sealed record MessageCard(string Title, string Body);
