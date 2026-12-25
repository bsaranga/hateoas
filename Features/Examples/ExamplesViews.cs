using System.Globalization;
using Hateoas.Domain.Products;
using Hateoas.Web;
using Lissic;

namespace Hateoas.Features.Examples;

// View classes for the Hypermedia Examples index and the searchable catalog.
// Every href on the catalog page is built here: the server decides what the next
// controls are, so the client only ever follows links and submits forms.

[TemplatePath("examples/index.html")]
public partial class ExamplesIndexPage
{
    public static ExamplesIndexPage From() => new()
    {
        Examples = new List<LissicTemplate>
        {
            (LissicTemplate)ExampleCard.From(
                "Searchable catalog",
                "/examples/catalog",
                "Search by name, sort any column, and page through results. Every control is a link or GET form the server rendered — the list still works with JavaScript off."),
        },
    };
}

[TemplatePath("examples/example.html")]
public partial class ExampleCard
{
    public static ExampleCard From(string title, string href, string text) => new()
    {
        Title = title,
        Href = href,
        Text = text,
    };
}

[TemplatePath("examples/catalog.html")]
public partial class CatalogPage
{
    public static CatalogPage From(
        ProductPage page,
        string? search,
        ProductSortField sort,
        bool descending,
        Notice? notice,
        AntiforgeryField antiforgery) => new()
    {
        Search = search ?? "",
        // Form keeps the current order but always restarts at page 1 for a new search.
        Sort = CatalogLinks.Field(sort),
        Dir = descending ? "desc" : "asc",
        Notice = notice,
        Body = page.Items.Count == 0
            ? new EmptyCatalog { ClearHref = CatalogLinks.BasePath }
            : CatalogTable.From(page.Items, search, sort, descending, antiforgery),
        Range = page.TotalCount == 0
            ? "No products"
            : string.Create(CultureInfo.InvariantCulture,
                $"Showing {(page.Page - 1) * page.PageSize + 1}–{Math.Min(page.Page * page.PageSize, page.TotalCount)} of {page.TotalCount}"),
        PrevLink = page.HasPrevious
            ? PageLink.From("Previous", CatalogLinks.For(search, sort, descending, page.Page - 1), isCurrent: false)
            : null,
        NextLink = page.HasNext
            ? PageLink.From("Next", CatalogLinks.For(search, sort, descending, page.Page + 1), isCurrent: false)
            : null,
        Pages = BuildPageLinks(page, search, sort, descending),
    };

    private static List<LissicTemplate> BuildPageLinks(ProductPage page, string? search, ProductSortField sort, bool descending)
    {
        var links = new List<LissicTemplate>();
        for (var i = 1; i <= page.TotalPages; i++)
        {
            links.Add(PageLink.From(
                i.ToString(CultureInfo.InvariantCulture),
                CatalogLinks.For(search, sort, descending, i),
                isCurrent: i == page.Page));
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

[TemplateText("""<p>No products match. <a href="{{ ClearHref | htmlAttrSafe }}">Clear the search</a>.</p>""")]
public partial class EmptyCatalog { }

[TemplatePath("examples/table.html")]
public partial class CatalogTable
{
    public static CatalogTable From(
        IReadOnlyList<Product> items, string? search, ProductSortField sort, bool descending, AntiforgeryField antiforgery) => new()
    {
        NameSortHref = CatalogLinks.Sort(search, ProductSortField.Name, sort, descending, 1),
        PriceSortHref = CatalogLinks.Sort(search, ProductSortField.Price, sort, descending, 1),
        StockSortHref = CatalogLinks.Sort(search, ProductSortField.Stock, sort, descending, 1),
        NameSortAria = Aria(sort, ProductSortField.Name, descending),
        PriceSortAria = Aria(sort, ProductSortField.Price, descending),
        StockSortAria = Aria(sort, ProductSortField.Stock, descending),
        Rows = items.Select(p => (LissicTemplate)CatalogRow.From(p, antiforgery)).ToList(),
    };

    private static string Aria(ProductSortField current, ProductSortField column, bool descending) =>
        current != column ? "none" : descending ? "descending" : "ascending";
}

[TemplatePath("examples/row.html")]
public partial class CatalogRow
{
    public static CatalogRow From(Product product, AntiforgeryField antiforgery) => new()
    {
        Id = product.Id,
        Name = product.Name,
        Price = product.UnitPrice.ToString("C", CultureInfo.GetCultureInfo("en-US")),
        Stock = product.Stock,
        Availability = product.InStock ? "in" : "out",
        SellAction = SellButton.From(product, antiforgery),
        Antiforgery = antiforgery,
    };
}

/// <summary>Only offered when the domain says the product is in stock.</summary>
[TemplateText("""
<form method="post" action="/examples/catalog/{{ Id }}/sell">
  {{ part.Antiforgery }}
  <button type="submit">Sell one</button>
</form>
""")]
public partial class SellButton
{
    public static SellButton? From(Product product, AntiforgeryField antiforgery) =>
        product.InStock ? new SellButton { Id = product.Id, Antiforgery = antiforgery } : null;
}

[TemplatePath("examples/page-link.html")]
public partial class PageLink
{
    public static PageLink From(string label, string href, bool isCurrent) => new()
    {
        Label = label,
        Href = href,
        Current = isCurrent ? "page" : "",
    };
}

[TemplatePath("examples/new.html")]
public partial class NewProductPage
{
    public static NewProductPage From(ProductForm form, IReadOnlyDictionary<string, string> errors, AntiforgeryField antiforgery) => new()
    {
        Antiforgery = antiforgery,
        Name = form.Name ?? "",
        UnitPrice = form.UnitPrice ?? "",
        Stock = form.Stock ?? "",
        NameError = FieldError.For(errors, nameof(ProductForm.Name)),
        UnitPriceError = FieldError.For(errors, nameof(ProductForm.UnitPrice)),
        StockError = FieldError.For(errors, nameof(ProductForm.Stock)),
    };
}
