using Hateoas.Domain.Products;
using Hateoas.Features.Examples;
using Hateoas.Infrastructure;
using Hateoas.Web;
using Lissic;
using Lissic.Parsing;

// Kestrel + routing + config + logging. No AddControllers, AddMvc or AddRazorPages anywhere.
var builder = WebApplication.CreateSlimBuilder(args);

builder.Services.AddAntiforgery();
// Domain services are scoped: one per request, like the unit of work they coordinate.
// The in-memory repository is a singleton because it is the storage itself; a
// database-backed one would be scoped, alongside its connection or DbContext.
builder.Services.AddSingleton<IProductRepository, InMemoryProductRepository>();
builder.Services.AddScoped<ProductCatalog>();

// Parses every template once, registers the filters (including the HTML-escaping ones)
// and ILissicProcessor. The processor is scoped because it is not thread-safe.
await builder.Services.AddLissicAsync();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
}

if (app.Environment.IsDevelopment())
{
    // Re-read template files from the source folder on every request, so an edit shows on
    // refresh. Lissic only reloads in Debug builds, and reloading is not safe while other
    // requests render, which is acceptable on a developer machine and nowhere else.
    // Adding, renaming or removing a {{ tag }} still needs a rebuild.
    var templates = app.Services.GetRequiredService<TemplateCache>();
    var manifest = new TemplateManifest();
    app.Use(async (http, next) =>
    {
        templates.ReloadPathTemplates(manifest, http.RequestAborted);
        await next();
    });
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapGet("/", () => Results.Redirect("/examples"));
app.MapExamples();

app.Map("/error", () => Page.View(new ErrorPage(), "Something went wrong", StatusCodes.Status500InternalServerError));
app.MapFallback((HttpContext http) =>
    Page.View(new NotFoundPage { Path = http.Request.Path.Value ?? "" }, "Not found", StatusCodes.Status404NotFound));

app.Run();

// Lets a test project host the app in memory with WebApplicationFactory<Program>.
public partial class Program;
