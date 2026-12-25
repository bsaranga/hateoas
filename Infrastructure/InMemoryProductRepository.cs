using Hateoas.Domain.Products;

namespace Hateoas.Infrastructure;

/// <summary>
/// Keeps products in memory for the life of the process. Good for a first run and for
/// tests; replace it with a database-backed implementation of the same interface for real use.
/// Registered as a singleton because it is the storage itself.
/// </summary>
public sealed class InMemoryProductRepository : IProductRepository
{
    private readonly object _gate = new();
    private readonly List<Product> _items = [];
    private int _nextId;

    public InMemoryProductRepository()
    {
        Seed("Espresso beans <1kg>", 18.50m, 12);
        Seed("Paper filters", 4.25m, 0);
    }

    public Task<IReadOnlyList<Product>> ListAsync(CancellationToken ct)
    {
        lock (_gate) return Task.FromResult<IReadOnlyList<Product>>(_items.OrderBy(p => p.Id).ToList());
    }

    public Task<Product?> FindAsync(int id, CancellationToken ct)
    {
        lock (_gate) return Task.FromResult(_items.FirstOrDefault(p => p.Id == id));
    }

    public Task<bool> NameExistsAsync(string name, CancellationToken ct)
    {
        lock (_gate) return Task.FromResult(_items.Any(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)));
    }

    public Task AddAsync(Product product, CancellationToken ct)
    {
        lock (_gate)
        {
            product.AssignId(++_nextId);
            _items.Add(product);
        }
        return Task.CompletedTask;
    }

    // Objects are held by reference, so a change made to a loaded product is already stored.
    // A database implementation writes the row here.
    public Task SaveAsync(Product product, CancellationToken ct) => Task.CompletedTask;

    public Task<bool> RemoveAsync(int id, CancellationToken ct)
    {
        lock (_gate) return Task.FromResult(_items.RemoveAll(p => p.Id == id) > 0);
    }

    private void Seed(string name, decimal unitPrice, int stock) =>
        AddAsync(Product.Create(name, unitPrice, stock).Value, CancellationToken.None);
}
