namespace Hateoas.Liquid.Models;

/// <summary>Search result model.</summary>
public sealed record SearchModel(string Query, IReadOnlyList<SearchItem> Items)
{
    public bool HasQuery => !string.IsNullOrWhiteSpace(Query);
    public bool IsEmpty => Items.Count == 0;
}
