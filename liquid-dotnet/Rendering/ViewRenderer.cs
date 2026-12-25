namespace Hateoas.Liquid.Rendering;

/// <summary>
/// Renders a view and, optionally, wraps it in a layout. The layout step is done
/// here rather than with engine-specific layout tags so it works with any engine:
/// the view is rendered to a string, then handed to the layout as "content".
/// </summary>
public sealed class ViewRenderer(ITemplateEngine engine)
{
    public async Task<string> RenderAsync(
        string view,
        object? model,
        string? layout = null,
        IReadOnlyDictionary<string, object?>? extras = null)
    {
        var globals = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (extras is not null)
        {
            foreach (var (key, value) in extras) globals[key] = value;
        }
        globals["model"] = model;

        using var body = new StringWriter();
        await engine.RenderAsync(view, globals, body);
        if (layout is null) return body.ToString();

        // Already-rendered HTML: the layout must output it unescaped.
        globals["content"] = body.ToString();

        using var page = new StringWriter();
        await engine.RenderAsync(layout, globals, page);
        return page.ToString();
    }
}
