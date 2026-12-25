using Lissic;
using Microsoft.AspNetCore.Antiforgery;

namespace Hateoas.Web;

// Each view is a partial class bound to a file under Templates/. Lissic's source generator
// gives the class one property per {{ tag }} in the file, so a view's inputs are checked
// by the compiler. The static factories are hand-written and decide what goes in.

[TemplatePath("shared/layout.html")]
public partial class Layout { }

[TemplatePath("shared/header.html")]
public partial class Header { }

[TemplatePath("shared/footer.html")]
public partial class Footer
{
    public static Footer For(int year) => new() { Year = year };
}

[TemplatePath("shared/nav.html")]
public partial class Nav
{
    public static Nav For(PathString path) => new()
    {
        Current = path.Value switch
        {
            "/examples" => "examples",
            "/examples/catalog/new" => "new",
            _ when path.StartsWithSegments("/examples/catalog") => "catalog",
            _ => "",
        },
    };
}

[TemplateText("""<input type="hidden" name="{{ Field | htmlAttrSafe }}" value="{{ Token | htmlAttrSafe }}">""")]
public partial class AntiforgeryField
{
    /// <summary>Issues the token (and its cookie). Call before the response starts.</summary>
    public static AntiforgeryField For(HttpContext http)
    {
        var tokens = http.RequestServices.GetRequiredService<IAntiforgery>().GetAndStoreTokens(http);
        return new() { Field = tokens.FormFieldName, Token = tokens.RequestToken! };
    }
}

[TemplateText("""<p class="error">{{ Message | htmlTextSafe }}</p>""")]
public partial class FieldError
{
    /// <summary>The error block for one field, or null (renders nothing) when the field is fine.</summary>
    public static FieldError? For(IReadOnlyDictionary<string, string> errors, string field) =>
        errors.TryGetValue(field, out var message) ? new() { Message = message } : null;
}

[TemplateText("""<p class="notice{{ branch.Kind [error=>' error', _=>''] }}" role="status">{{ Message | htmlTextSafe }}</p>""")]
public partial class Notice
{
    public static Notice Info(string message) => new() { Kind = "info", Message = message };
    public static Notice Error(string message) => new() { Kind = "error", Message = message };
}

[TemplatePath("errors/404.html")]
public partial class NotFoundPage { }

[TemplatePath("errors/500.html")]
public partial class ErrorPage { }
