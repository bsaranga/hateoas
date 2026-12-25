using System.Collections.Concurrent;
using System.Text.Encodings.Web;
using Fluid;
using Microsoft.Extensions.FileProviders;

namespace Hateoas.Liquid.Rendering;

/// <summary>Liquid templates via Fluid. Files live in Views/ with a .liquid extension.</summary>
public sealed class FluidTemplateEngine : ITemplateEngine
{
    private const string Extension = ".liquid";

    private readonly FluidParser _parser = new();
    private readonly TemplateOptions _options = new();
    private readonly IFileProvider _views;
    private readonly bool _cache;
    private readonly ConcurrentDictionary<string, IFluidTemplate> _templates = new(StringComparer.Ordinal);

    public FluidTemplateEngine(IFileProvider views, bool cache)
    {
        _views = views;
        _cache = cache;

        // Lets {% include 'partials/nav' %} and {% render %} resolve against Views/.
        _options.FileProvider = views;

        // Fluid only exposes members of types it has been told about. Templates here are
        // written by the app's developers, so allow everything. If end users can author
        // templates, replace this with _options.MemberAccessStrategy.Register<T>() per type.
        _options.MemberAccessStrategy = UnsafeMemberAccessStrategy.Instance;
    }

    public async ValueTask RenderAsync(string name, IReadOnlyDictionary<string, object?> globals, TextWriter output)
    {
        var template = _cache ? _templates.GetOrAdd(name, Load) : Load(name);

        var context = new TemplateContext(_options);
        foreach (var (key, value) in globals) context.SetValue(key, value);

        // Passing an encoder is what turns on HTML auto-escaping for {{ }} output.
        await template.RenderAsync(output, HtmlEncoder.Default, context);
    }

    private IFluidTemplate Load(string name)
    {
        var file = _views.GetFileInfo(name + Extension);
        if (!file.Exists) throw new FileNotFoundException($"View '{name}' not found (looked for {name}{Extension}).");

        using var reader = new StreamReader(file.CreateReadStream());
        if (!_parser.TryParse(reader.ReadToEnd(), out var template, out var error))
        {
            throw new InvalidOperationException($"View '{name}' failed to parse: {error}");
        }
        return template;
    }
}
