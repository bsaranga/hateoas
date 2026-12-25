namespace Hateoas.Liquid.Domain.Products;

/// <summary>
/// What the domain needs from storage, stated in the domain's terms. The interface lives
/// here; implementations live in Infrastructure. Swapping the in-memory store for a
/// database means writing a new implementation and changing one registration.
/// </summary>
public interface IProductRepository
{
    Task<IReadOnlyList<Product>> ListAsync(CancellationToken ct);
    Task<ProductPage> SearchAsync(ProductQuery query, CancellationToken ct);
    Task<Product?> FindAsync(int id, CancellationToken ct);
    Task<bool> NameExistsAsync(string name, CancellationToken ct);
    Task AddAsync(Product product, CancellationToken ct);
    Task SaveAsync(Product product, CancellationToken ct);
    Task<bool> RemoveAsync(int id, CancellationToken ct);
}
