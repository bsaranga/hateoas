using Hateoas.Liquid.Domain.Products;

namespace Hateoas.Liquid.Infrastructure;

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
        Seed("Ceramic mug", 12.00m, 40);
        Seed("French press", 32.00m, 8);
        Seed("Cold brew bottle", 9.75m, 25);
        Seed("Milk frother", 22.00m, 15);
        Seed("Pour-over dripper", 16.50m, 20);
        Seed("Travel tumbler", 24.00m, 30);
        Seed("Green tea leaves <100g>", 7.80m, 50);
        Seed("Herbal tea sampler", 11.25m, 18);
        Seed("Sugar cubes", 3.50m, 100);
        Seed("Biscotti pack", 6.00m, 0);
        Seed("Hand grinder", 45.00m, 6);
        Seed("Gooseneck kettle", 48.00m, 4);
    }

    public Task<IReadOnlyList<Product>> ListAsync(CancellationToken ct)
    {
        lock (_gate) return Task.FromResult<IReadOnlyList<Product>>(_items.OrderBy(p => p.Id).ToList());
    }

    public Task<ProductPage> SearchAsync(ProductQuery query, CancellationToken ct)
    {
        lock (_gate)
        {
            IEnumerable<Product> found = _items;

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var term = query.Search.Trim();
                found = found.Where(p => p.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            IOrderedEnumerable<Product> ordered = (query.Sort, query.Descending) switch
            {
                (ProductSortField.Price, false) => found.OrderBy(p => p.UnitPrice),
                (ProductSortField.Price, true) => found.OrderByDescending(p => p.UnitPrice),
                (ProductSortField.Stock, false) => found.OrderBy(p => p.Stock),
                (ProductSortField.Stock, true) => found.OrderByDescending(p => p.Stock),
                (ProductSortField.Name, true) => found.OrderByDescending(p => p.Name),
                _ => found.OrderBy(p => p.Name),
            };

            // Secondary order by id so equal names stay stable across pages.
            var all = ordered.ThenBy(p => p.Id).ToList();
            var pageSize = Math.Max(1, query.PageSize);
            var totalPages = Math.Max(1, (int)Math.Ceiling(all.Count / (double)pageSize));
            // A page past the end lands on the last real page instead of an empty one.
            var page = Math.Clamp(query.Page, 1, totalPages);
            var items = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            return Task.FromResult(new ProductPage(items, all.Count, page, pageSize));
        }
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
