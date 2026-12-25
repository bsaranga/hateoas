using Hateoas.Domain.Products;
using Hateoas.Web;
using Microsoft.AspNetCore.Mvc;

namespace Hateoas.Features.Products;

// Plays the role a controller would. A handler does four things and no more:
// read the request, call the domain, build a view from the answer, return it.
// Any "if" about business rules belongs in the domain, not here.
public static class ProductEndpoints
{
    private static readonly Dictionary<string, string> NoErrors = new();

    // One-time messages shown after a redirect. The URL carries only the key.
    private static readonly Dictionary<string, Notice> Notices = new()
    {
        ["added"] = Notice.Info("Product added."),
        ["sold"] = Notice.Info("One unit sold."),
        ["deleted"] = Notice.Info("Product deleted."),
        ["product.out_of_stock"] = Notice.Error("That product is out of stock."),
        ["product.not_found"] = Notice.Error("That product no longer exists."),
    };

    public static IEndpointRouteBuilder MapProducts(this IEndpointRouteBuilder routes)
    {
        var products = routes.MapGroup("/products");

        products.MapGet("/", async (string? notice, ProductCatalog catalog, HttpContext http, CancellationToken ct) =>
            Page.View(
                ProductListPage.From(await catalog.ListAsync(ct), Notices.GetValueOrDefault(notice ?? ""), AntiforgeryField.For(http)),
                "Products"));

        products.MapGet("/new", (HttpContext http) =>
            Page.View(NewProductPage.From(new ProductForm(), NoErrors, AntiforgeryField.For(http)), "New product"));

        // [FromForm] binds the posted fields and makes the antiforgery middleware
        // validate the token before this handler runs.
        products.MapPost("/", async ([FromForm] ProductForm form, ProductCatalog catalog, HttpContext http, CancellationToken ct) =>
        {
            // 1. Can the text be read at all?
            if (!form.TryRead(out var unitPrice, out var stock, out var errors))
                return Invalid(form, errors, http);

            // 2. Does the domain accept it?
            var added = await catalog.AddAsync(form.Name, unitPrice, stock, ct);
            if (!added.IsSuccess)
                return Invalid(form, added.FieldErrors(), http);

            // 3. Post/Redirect/Get: a refresh after saving must not re-submit the form.
            return Results.Redirect("/products?notice=added");
        });

        // No form fields to bind, so the token is not checked automatically: ask for it.
        products.MapPost("/{id:int}/sell", async (int id, ProductCatalog catalog, CancellationToken ct) =>
        {
            var sold = await catalog.SellOneAsync(id, ct);
            return Results.Redirect("/products?notice=" + (sold.IsSuccess ? "sold" : sold.Errors[0].Code));
        }).RequireAntiforgery();

        products.MapPost("/{id:int}/delete", async (int id, ProductCatalog catalog, CancellationToken ct) =>
        {
            await catalog.RemoveAsync(id, ct);
            return Results.Redirect("/products?notice=deleted");
        }).RequireAntiforgery();

        return routes;
    }

    // Re-render the same page with what was typed. 422 keeps it out of caches and lets
    // htmx/fetch callers tell failure from success.
    private static IResult Invalid(ProductForm form, IReadOnlyDictionary<string, string> errors, HttpContext http) =>
        Page.View(NewProductPage.From(form, errors, AntiforgeryField.For(http)), "New product",
            StatusCodes.Status422UnprocessableEntity);
}
