namespace Hateoas.Liquid.Domain.Products;

/// <summary>
/// A product in the catalog. The rules about what a product may be, and what may happen
/// to it, live here and nowhere else: there is no public setter and no public constructor,
/// so an invalid product cannot be built and stock cannot be changed behind the rules' back.
/// </summary>
public sealed class Product
{
    public const int MaxNameLength = 80;
    public const decimal MinPrice = 0.01m;
    public const decimal MaxPrice = 100_000m;
    public const int MaxStock = 100_000;

    private Product(string name, decimal unitPrice, int stock)
    {
        Name = name;
        UnitPrice = unitPrice;
        Stock = stock;
    }

    /// <summary>0 until the repository stores the product and assigns one.</summary>
    public int Id { get; private set; }
    public string Name { get; }
    public decimal UnitPrice { get; }
    public int Stock { get; private set; }

    public bool InStock => Stock > 0;

    /// <summary>Checks every rule and reports all the broken ones at once, each tied to its field.</summary>
    public static Result<Product> Create(string? name, decimal unitPrice, int stock)
    {
        var errors = new List<DomainError>();

        name = name?.Trim() ?? "";
        if (name.Length == 0)
            errors.Add(new("product.name.required", "Name is required.", nameof(Name)));
        else if (name.Length > MaxNameLength)
            errors.Add(new("product.name.too_long", $"Name must be {MaxNameLength} characters or fewer.", nameof(Name)));

        if (unitPrice is < MinPrice or > MaxPrice)
            errors.Add(new("product.price.out_of_range", "Price must be between 0.01 and 100,000.", nameof(UnitPrice)));

        if (stock is < 0 or > MaxStock)
            errors.Add(new("product.stock.out_of_range", "Stock must be between 0 and 100,000.", nameof(Stock)));

        return errors.Count > 0
            ? Result<Product>.Fail(errors)
            : Result<Product>.Ok(new Product(name, unitPrice, stock));
    }

    /// <summary>Takes units out of stock. Refused, with nothing changed, if there are not enough.</summary>
    public Result Sell(int quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity)); // a caller bug, not a business refusal

        if (quantity > Stock)
            return Result.Fail(new DomainError("product.out_of_stock", $"{Name} is out of stock."));

        Stock -= quantity;
        return Result.Ok();
    }

    /// <summary>For the repository only: records the identity the store assigned.</summary>
    internal void AssignId(int id) => Id = id;
}
