using Hateoas.Liquid.Models;

namespace Hateoas.Liquid.Services;

/// <summary>
/// Server-owned search over the catalog. The client only sends the query string;
/// matching and ranking are authoritative here.
/// </summary>
public sealed class SearchService
{
    private static readonly List<SearchItem> Catalog =
    [
        new SearchItem(1, "Widget", "A versatile widget for everyday tasks.", "/items/1"),
        new SearchItem(2, "Gadget", "A sleek gadget for the modern workspace.", "/items/2"),
        new SearchItem(3, "Gizmo", "A clever gizmo for small jobs.", "/items/3"),
        new SearchItem(4, "Widget stand", "A stand that holds your widget upright.", "/items/4"),
        new SearchItem(5, "Gadget stand", "A stand that holds your gadget upright.", "/items/5"),
        new SearchItem(6, "Gizmo stand", "A stand that holds your gizmo upright.", "/items/6"),
    ];

    public IReadOnlyList<SearchItem> Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return [];

        var q = query.Trim().ToLowerInvariant();
        return Catalog
            .Where(i => i.Title.ToLowerInvariant().Contains(q))
            .OrderBy(i => i.Title.ToLowerInvariant().StartsWith(q) ? 0 : 1)
            .ToList();
    }
}
