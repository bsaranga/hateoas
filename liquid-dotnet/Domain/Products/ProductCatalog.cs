namespace Hateoas.Liquid.Domain.Products;

/// <summary>
/// The operations the application offers on products. Each method is one thing a user can
/// do. This is where rules that need more than one object are enforced (a name must be
/// unique across the catalog) and where loading, deciding and saving are put in order.
/// It knows nothing about HTTP, forms or HTML, so it can be called from an endpoint, a
/// background job or a test in the same way.
/// </summary>
public sealed class ProductCatalog(IProductRepository products)
{
    public Task<IReadOnlyList<Product>> ListAsync(CancellationToken ct) => products.ListAsync(ct);

    /// <summary>One page of the catalog. Out-of-range pages are clamped by storage to a real page.</summary>
    public Task<ProductPage> SearchAsync(ProductQuery query, CancellationToken ct) =>
        products.SearchAsync(query, ct);

    public async Task<Result<Product>> AddAsync(string? name, decimal unitPrice, int stock, CancellationToken ct)
    {
        var created = Product.Create(name, unitPrice, stock);
        if (!created.IsSuccess) return created;

        if (await products.NameExistsAsync(created.Value.Name, ct))
        {
            return Result<Product>.Fail(new DomainError(
                "product.name.taken", "A product with this name already exists.", nameof(Product.Name)));
        }

        await products.AddAsync(created.Value, ct);
        return created;
    }

    public async Task<Result> SellOneAsync(int id, CancellationToken ct)
    {
        var product = await products.FindAsync(id, ct);
        if (product is null)
            return Result.Fail(new DomainError("product.not_found", "That product no longer exists."));

        var sold = product.Sell(1);
        if (sold.IsSuccess) await products.SaveAsync(product, ct);
        return sold;
    }

    /// <summary>Removing something already gone is not an error: the caller's goal is met.</summary>
    public Task RemoveAsync(int id, CancellationToken ct) => products.RemoveAsync(id, ct);
}
