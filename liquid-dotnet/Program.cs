using Hateoas.Liquid.Rendering;
using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.Builder;

// The smallest app that shows Fluid's view pipeline:
// endpoint → ViewResult → ViewRenderer → FluidTemplateEngine → HTML.

var builder = WebApplication.CreateSlimBuilder(args);

builder.Services.AddSingleton<ITemplateEngine>(sp =>
{
    var env = sp.GetRequiredService<IWebHostEnvironment>();
    var views = new PhysicalFileProvider(Path.Combine(env.ContentRootPath, "Views"));
    return new FluidTemplateEngine(views, cache: !env.IsDevelopment());
});
builder.Services.AddSingleton<ViewRenderer>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
}

app.UseStaticFiles(new StaticFileOptions {
    FileProvider = new PhysicalFileProvider(Path.Combine(app.Environment.ContentRootPath, "static")),
    RequestPath = "/static"
});

app.MapGet("/", () => Page.View("home", HomeModel.Sample(), "Home"));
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
