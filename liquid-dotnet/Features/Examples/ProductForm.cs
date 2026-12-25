using System.Globalization;

namespace Hateoas.Liquid.Features.Examples;

/// <summary>
/// The shape of the "new product" POST body. Every field is a string so that anything
/// the user types binds and can be shown back to them. A typed property (decimal, int)
/// that fails to parse is rejected by the binder with a bare 400 before the handler runs.
///
/// This class only answers "can the text be read as the right kind of value?". Whether
/// the values are acceptable is the domain's decision (Product.Create), so each rule is
/// written once.
/// </summary>
public sealed class ProductForm
{
    public string? Name { get; set; }
    public string? UnitPrice { get; set; }
    public string? Stock { get; set; }

    /// <summary>
    /// Reads the text into typed values, or reports which fields could not be read.
    /// Not named TryParse: minimal APIs treat a method with that name on a bound type as a
    /// binding hook and fail every request to the app if its signature is not the expected one.
    /// </summary>
    public bool TryRead(out decimal unitPrice, out int stock, out Dictionary<string, string> errors)
    {
        errors = new Dictionary<string, string>();

        if (!decimal.TryParse(UnitPrice, NumberStyles.Number, CultureInfo.InvariantCulture, out unitPrice))
            errors[nameof(UnitPrice)] = "Price must be a number, for example 12.50.";

        if (!int.TryParse(Stock, NumberStyles.Integer, CultureInfo.InvariantCulture, out stock))
            errors[nameof(Stock)] = "Stock must be a whole number.";

        return errors.Count == 0;
    }
}
