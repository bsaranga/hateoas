using Hateoas.Liquid.Domain.Products;
using Hateoas.Liquid.Rendering;
using Microsoft.AspNetCore.Mvc;

namespace Hateoas.Liquid.Features.Examples;

// Same HATEOAS routes as the Lissic app: the response is HTML whose links and forms
// carry the search, sort and page state. Nothing about next steps lives in the client.

public static class ExamplesEndpoints
{
    private static readonly Dictionary<string, string> NoErrors = new();

    private static readonly Dictionary<string, NoticeViewModel> Notices = new()
    {
        ["added"] = new("info", "Product added."),
        ["sold"] = new("info", "One unit sold."),
        ["deleted"] = new("info", "Product deleted."),
        ["product.out_of_stock"] = new("error", "That product is out of stock."),
        ["product.not_found"] = new("error", "That product no longer exists."),
    };

    public static IEndpointRouteBuilder MapExamples(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/examples", () =>
            Page.View("examples/index", ExamplesIndexViewModel.From(), "Hypermedia Examples"));

        // Search, sort and paginate through query-string state the page itself hands out.
        routes.MapGet("/examples/catalog", async (
            string? q, string? sort, string? dir, int? page,
            string? notice,
            ProductCatalog catalog, CancellationToken ct) =>
        {
            var query = new ProductQuery(
                Search: q,
                Sort: ParseSort(sort),
                Descending: string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase),
                Page: page ?? 1,
                PageSize: ProductQuery.DefaultPageSize);

            var result = await catalog.SearchAsync(query, ct);
            // Page.Form: the listing has sell/delete POSTs that need the token.
            return Page.Form(
                "examples/catalog",
                CatalogViewModel.From(result, q, query.Sort, query.Descending, Notices.GetValueOrDefault(notice ?? "")),
                "Catalog");
        });

        routes.MapGet("/examples/catalog/new", () =>
            Page.Form("examples/new", NewProductViewModel.Empty(), "New product"));

        routes.MapPost("/examples/catalog", async ([FromForm] ProductForm form, ProductCatalog catalog, CancellationToken ct) =>
        {
            if (!form.TryRead(out var unitPrice, out var stock, out var errors))
                return Invalid(form, errors);

            var added = await catalog.AddAsync(form.Name, unitPrice, stock, ct);
            if (!added.IsSuccess)
                return Invalid(form, added.FieldErrors());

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

        return routes;
    }

    private static ProductSortField ParseSort(string? sort) => sort switch
    {
        "price" => ProductSortField.Price,
        "stock" => ProductSortField.Stock,
        _ => ProductSortField.Name,
    };

    private static IResult Invalid(ProductForm form, IReadOnlyDictionary<string, string> errors) =>
        Page.Form("examples/new", new NewProductViewModel(form, errors), "New product",
            StatusCodes.Status422UnprocessableEntity);
}

/// <summary>Domain errors as "field name -> message" for the new-product form.</summary>
public static class ResultExtensions
{
    public static Dictionary<string, string> FieldErrors(this Hateoas.Liquid.Domain.Result result)
    {
        var errors = new Dictionary<string, string>();
        foreach (var error in result.Errors)
        {
            errors.TryAdd(error.Field ?? "", error.Message);
        }
        return errors;
    }
}
