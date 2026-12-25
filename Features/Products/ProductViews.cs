using System.Globalization;
using Hateoas.Domain.Products;
using Hateoas.Web;
using Lissic;

namespace Hateoas.Features.Products;

// The views of this feature. A view class is also its own view model: the generated
// properties are exactly what the template displays, and the From(...) factory is where
// domain objects are turned into display-ready values (formatted money, which branch to take).
// Domain objects stop here; no template ever receives one.

[TemplatePath("products/list.html")]
public partial class ProductListPage
{
    public static ProductListPage From(IReadOnlyList<Product> products, Notice? notice, AntiforgeryField antiforgery) => new()
    {
        Notice = notice,
        // "Show a table or an empty notice" is decided here by choosing which view fills the part.
        Body = products.Count == 0
            ? new EmptyProductList()
            : new ProductTable { Rows = products.Select(p => (LissicTemplate)ProductRow.From(p, antiforgery)).ToList() },
    };
}

[TemplateText("""<p>No products yet. <a href="/products/new">Add the first one</a>.</p>""")]
public partial class EmptyProductList { }

[TemplatePath("products/table.html")]
public partial class ProductTable { }

[TemplatePath("products/row.html")]
public partial class ProductRow
{
    public static ProductRow From(Product product, AntiforgeryField antiforgery) => new()
    {
        Id = product.Id,
        Name = product.Name,
        Price = product.UnitPrice.ToString("C", CultureInfo.GetCultureInfo("en-US")),
        Stock = product.Stock,
        Availability = product.InStock ? "in" : "out",
        Antiforgery = antiforgery,
    };
}

[TemplatePath("products/new.html")]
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
