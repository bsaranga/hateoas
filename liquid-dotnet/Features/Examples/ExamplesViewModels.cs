using System.Globalization;
using Hateoas.Liquid.Domain.Products;

namespace Hateoas.Liquid.Features.Examples;

// View models: exactly what each template displays, already formatted. Decisions and
// hrefs live here so the server still hands out every next action (HATEOAS), and the
// Liquid files stay a straight projection of these values.

public sealed record ExampleCard(string Title, string Href, string Text);

public sealed record ExamplesIndexViewModel(IReadOnlyList<ExampleCard> Examples)
{
    public static ExamplesIndexViewModel From() => new(
    [
        new ExampleCard(
            "Searchable catalog",
            "/examples/catalog",
            "Search by name, sort any column, and page through results. Every control is a link or GET form the server rendered — the list still works with JavaScript off."),
    ]);
}

public sealed record CatalogRow(
    int Id,
    string Name,
    string Price,
    int Stock,
    bool InStock,
    bool CanSell);

public sealed record PageLink(string Label, string Href, bool IsCurrent);

public sealed record NoticeViewModel(string Kind, string Message);

public sealed record CatalogViewModel(
    string Search,
    string Sort,
    string Dir,
    string Range,
    string NameSortHref,
    string PriceSortHref,
    string StockSortHref,
    string NameSortAria,
    string PriceSortAria,
    string StockSortAria,
    bool IsEmpty,
    IReadOnlyList<CatalogRow> Rows,
    PageLink? PrevLink,
    PageLink? NextLink,
    IReadOnlyList<PageLink> Pages,
    NoticeViewModel? Notice)
{
    public string ClearHref => CatalogLinks.BasePath;

    public static CatalogViewModel From(
        ProductPage page,
        string? search,
        ProductSortField sort,
        bool descending,
        NoticeViewModel? notice)
    {
        var searchValue = search ?? "";
        return new CatalogViewModel(
            Search: searchValue,
            Sort: CatalogLinks.Field(sort),
            Dir: descending ? "desc" : "asc",
            Range: page.TotalCount == 0
                ? "No products"
                : string.Create(CultureInfo.InvariantCulture,
                    $"Showing {(page.Page - 1) * page.PageSize + 1}–{Math.Min(page.Page * page.PageSize, page.TotalCount)} of {page.TotalCount}"),
            NameSortHref: CatalogLinks.Sort(searchValue, ProductSortField.Name, sort, descending, 1),
            PriceSortHref: CatalogLinks.Sort(searchValue, ProductSortField.Price, sort, descending, 1),
            StockSortHref: CatalogLinks.Sort(searchValue, ProductSortField.Stock, sort, descending, 1),
            NameSortAria: Aria(sort, ProductSortField.Name, descending),
            PriceSortAria: Aria(sort, ProductSortField.Price, descending),
            StockSortAria: Aria(sort, ProductSortField.Stock, descending),
            IsEmpty: page.Items.Count == 0,
            Rows: page.Items.Select(p => new CatalogRow(
                p.Id,
                p.Name,
                p.UnitPrice.ToString("C", CultureInfo.GetCultureInfo("en-US")),
                p.Stock,
                p.InStock,
                CanSell: p.InStock)).ToList(),
            PrevLink: page.HasPrevious
                ? new PageLink("Previous", CatalogLinks.For(searchValue, sort, descending, page.Page - 1), IsCurrent: false)
                : null,
            NextLink: page.HasNext
                ? new PageLink("Next", CatalogLinks.For(searchValue, sort, descending, page.Page + 1), IsCurrent: false)
                : null,
            Pages: BuildPageLinks(page, searchValue, sort, descending),
            Notice: notice);
    }

    private static string Aria(ProductSortField current, ProductSortField column, bool descending) =>
        current != column ? "none" : descending ? "descending" : "ascending";

    private static IReadOnlyList<PageLink> BuildPageLinks(
        ProductPage page, string search, ProductSortField sort, bool descending)
    {
        var links = new List<PageLink>();
        for (var i = 1; i <= page.TotalPages; i++)
        {
            links.Add(new PageLink(
                i.ToString(CultureInfo.InvariantCulture),
                CatalogLinks.For(search, sort, descending, i),
                IsCurrent: i == page.Page));
        }
        return links;
    }
}

/// <summary>Query-string hrefs that carry the full catalog state. No client-side route table.</summary>
public static class CatalogLinks
{
    public const string BasePath = "/examples/catalog";

    public static string Field(ProductSortField sort) => sort switch
    {
        ProductSortField.Price => "price",
        ProductSortField.Stock => "stock",
        _ => "name",
    };

    public static string For(string? search, ProductSortField sort, bool descending, int page)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(search))
            parts.Add("q=" + Uri.EscapeDataString(search.Trim()));
        parts.Add("sort=" + Field(sort));
        parts.Add("dir=" + (descending ? "desc" : "asc"));
        parts.Add("page=" + page);
        return BasePath + "?" + string.Join('&', parts);
    }

    /// <summary>Clicking a new column sorts ascending; clicking the current one flips direction.</summary>
    public static string Sort(string? search, ProductSortField column, ProductSortField current, bool descending, int page)
    {
        var same = column == current;
        return For(search, column, same ? !descending : false, page);
    }
}

public sealed record NewProductViewModel(
    ProductForm Form,
    IReadOnlyDictionary<string, string> Errors)
{
    public static NewProductViewModel Empty() => new(new ProductForm(), new Dictionary<string, string>());
}
