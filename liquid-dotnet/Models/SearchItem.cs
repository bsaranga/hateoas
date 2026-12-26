namespace Hateoas.Liquid.Models;

/// <summary>A single searchable item.</summary>
public sealed record SearchItem(int Id, string Title, string Description, string Url);
