using Hateoas.Domain.Products;
using Hateoas.Web;
using Microsoft.AspNetCore.Mvc;

namespace Hateoas.Features.Examples;

// The Hypermedia Examples pages. Handlers stay thin: read the request, ask the domain,
// build a view that contains the links and forms for what the user may do next.

public static class ExamplesEndpoints
{
    private static readonly Dictionary<string, string> NoErrors = new();

    private static readonly Dictionary<string, Notice> Notices = new()
    {
        ["added"] = Notice.Info("Product added."),
        ["sold"] = Notice.Info("One unit sold."),
        ["deleted"] = Notice.Info("Product deleted."),
        ["product.out_of_stock"] = Notice.Error("That product is out of stock."),
        ["product.not_found"] = Notice.Error("That product no longer exists."),
    };

    public static IEndpointRouteBuilder MapExamples(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/examples", () => Page.View(ExamplesIndexPage.From(), "Hypermedia Examples"));

        // Search, sort and paginate through query string state the page itself hands out.
        routes.MapGet("/examples/catalog", async (
            string? q, string? sort, string? dir, int? page,
            string? notice,
            ProductCatalog catalog, HttpContext http, CancellationToken ct) =>
        {
            var query = new ProductQuery(
                Search: q,
                Sort: ParseSort(sort),
                Descending: string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase),
                Page: page ?? 1,
                PageSize: ProductQuery.DefaultPageSize);

            var result = await catalog.SearchAsync(query, ct);
            return Page.View(
                CatalogPage.From(result, q, query.Sort, query.Descending,
                    Notices.GetValueOrDefault(notice ?? ""), AntiforgeryField.For(http)),
                "Catalog");
        });

        routes.MapGet("/examples/catalog/new", (HttpContext http) =>
            Page.View(NewProductPage.From(new ProductForm(), NoErrors, AntiforgeryField.For(http)), "New product"));

        routes.MapPost("/examples/catalog", async ([FromForm] ProductForm form, ProductCatalog catalog, HttpContext http, CancellationToken ct) =>
        {
            if (!form.TryRead(out var unitPrice, out var stock, out var errors))
                return Invalid(form, errors, http);

            var added = await catalog.AddAsync(form.Name, unitPrice, stock, ct);
            if (!added.IsSuccess)
                return Invalid(form, added.FieldErrors(), http);

            return Results.Redirect("/examples/catalog?notice=added");
        });

        routes.MapPost("/examples/catalog/{id:int}/sell", async (int id, ProductCatalog catalog, CancellationToken ct) =>
        {
            var sold = await catalog.SellOneAsync(id, ct);
            return Results.Redirect("/examples/catalog?notice=" + (sold.IsSuccess ? "sold" : sold.Errors[0].Code));
        }).RequireAntiforgery();

        routes.MapPost("/examples/catalog/{id:int}/delete", async (int id, ProductCatalog catalog, CancellationToken ct) =>
        {
            await catalog.RemoveAsync(id, ct);
            return Results.Redirect("/examples/catalog?notice=deleted");
        }).RequireAntiforgery();

        // Old bookmark from the starter's product pages.
        routes.MapGet("/products/{**rest}", () => Results.Redirect("/examples/catalog", permanent: false));

        return routes;
    }

    private static ProductSortField ParseSort(string? sort) => sort switch
    {
        "price" => ProductSortField.Price,
        "stock" => ProductSortField.Stock,
        _ => ProductSortField.Name,
    };

    private static IResult Invalid(ProductForm form, IReadOnlyDictionary<string, string> errors, HttpContext http) =>
        Page.View(NewProductPage.From(form, errors, AntiforgeryField.For(http)), "New product",
            StatusCodes.Status422UnprocessableEntity);
}
