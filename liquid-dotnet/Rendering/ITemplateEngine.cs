namespace Hateoas.Liquid.Rendering;

/// <summary>
/// The seam between the app and whichever templating library is in use.
/// Everything above this interface is engine-agnostic; swapping engines means
/// writing one new implementation and changing one DI registration.
/// </summary>
public interface ITemplateEngine
{
    /// <param name="name">Template name relative to the Views folder, without extension, e.g. "products/list".</param>
    /// <param name="globals">Top-level variables the template can read, e.g. "model", "title", "content".</param>
    ValueTask RenderAsync(string name, IReadOnlyDictionary<string, object?> globals, TextWriter output);
}
