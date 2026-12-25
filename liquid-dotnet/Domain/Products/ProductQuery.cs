namespace Hateoas.Liquid.Domain.Products;

/// <summary>Which column the catalog listing is ordered by.</summary>
public enum ProductSortField
{
    Name,
    Price,
    Stock,
}

/// <summary>
/// What the caller wants to see: a search term, an order, and one page of results.
/// The HTTP layer turns query strings into this; the domain never sees URLs.
/// </summary>
public sealed record ProductQuery(
    string? Search,
    ProductSortField Sort,
    bool Descending,
    int Page,
    int PageSize)
{
    public const int DefaultPageSize = 5;
}

/// <summary>One page of a filtered, ordered catalog listing, plus enough to build the next links.</summary>
public sealed class ProductPage
{
    public ProductPage(IReadOnlyList<Product> items, int totalCount, int page, int pageSize)
    {
        Items = items;
        TotalCount = totalCount;
        Page = page;
        PageSize = pageSize;
    }

    public IReadOnlyList<Product> Items { get; }
    public int TotalCount { get; }
    public int Page { get; }
    public int PageSize { get; }
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}
