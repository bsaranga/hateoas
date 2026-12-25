using Hateoas.Liquid.Domain.Products;
using Hateoas.Liquid.Features.Examples;
using Hateoas.Liquid.Infrastructure;
using Hateoas.Liquid.Rendering;
using Microsoft.Extensions.FileProviders;

// Kestrel + routing + config + logging. No AddControllers, AddMvc or AddRazorPages anywhere.
var builder = WebApplication.CreateSlimBuilder(args);

builder.Services.AddAntiforgery();
builder.Services.AddSingleton<IProductRepository, InMemoryProductRepository>();
builder.Services.AddScoped<ProductCatalog>();

// The only line that knows which templating engine is in use.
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

app.UseStaticFiles();
app.UseAntiforgery();

app.MapGet("/", () => Results.Redirect("/examples"));
app.MapExamples();

app.Map("/error", () => new ViewResult("errors/500") { Title = "Something went wrong", StatusCode = 500 });
app.MapFallback((HttpContext http) =>
    new ViewResult("errors/404") { Title = "Not found", StatusCode = 404 });

app.Run();

// Lets a test project host the app in memory with WebApplicationFactory<Program>.
public partial class Program;
