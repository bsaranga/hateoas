using System.Buffers;
using Lissic;

namespace Hateoas.Web;

/// <summary>
/// What an endpoint returns to send an HTML page: the minimal-API counterpart of
/// MVC's View(). The page is rendered fully in memory before anything is written,
/// so a render error becomes a clean 500 instead of half a page with a 200.
/// </summary>
public sealed class ViewResult(LissicTemplate view) : IResult
{
    public string? Title { get; init; }
    public int StatusCode { get; init; } = StatusCodes.Status200OK;

    /// <summary>False renders the view alone (fragments, emails).</summary>
    public bool UseLayout { get; init; } = true;

    public async Task ExecuteAsync(HttpContext http)
    {
        // The layout is just another view that takes the page as a part.
        LissicTemplate page = UseLayout
            ? new Layout
            {
                Title = Title ?? "Hateoas",
                Header = new Header(),
                Nav = Nav.For(http.Request.Path),
                Content = view,
                Footer = Footer.For(DateTimeOffset.UtcNow.Year),
            }
            : view;

        // Scoped service: the processor is not thread-safe, so one per request.
        var lissic = http.RequestServices.GetRequiredService<ILissicProcessor>();
        var buffer = new ArrayBufferWriter<byte>(4096);
        lissic.RenderToBuffer(page, buffer);

        http.Response.StatusCode = StatusCode;
        http.Response.ContentType = "text/html; charset=utf-8";
        await http.Response.Body.WriteAsync(buffer.WrittenMemory, http.RequestAborted);
    }
}

/// <summary>Shorthand for endpoints: <c>return Page.View(ProductListPage.From(...), "Products");</c></summary>
public static class Page
{
    public static ViewResult View(LissicTemplate view, string? title = null, int statusCode = StatusCodes.Status200OK) =>
        new(view) { Title = title, StatusCode = statusCode };

    /// <summary>A view with no layout, e.g. an HTML fragment for htmx or fetch().</summary>
    public static ViewResult Fragment(LissicTemplate view) => new(view) { UseLayout = false };
}
