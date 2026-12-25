using Microsoft.AspNetCore.Antiforgery;

namespace Hateoas.Liquid.Rendering;

public static class AntiforgeryExtensions
{
    /// <summary>
    /// Enforces the antiforgery token on an endpoint that does not bind a form.
    /// Minimal APIs only check the token automatically when the handler has a
    /// [FromForm] / IFormFile parameter, so a bare POST such as a logout or delete
    /// button is otherwise unprotected. The page with the button still needs the hidden field.
    /// </summary>
    public static RouteHandlerBuilder RequireAntiforgery(this RouteHandlerBuilder builder) =>
        builder.AddEndpointFilter(async (context, next) =>
        {
            var antiforgery = context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>();
            return await antiforgery.IsRequestValidAsync(context.HttpContext)
                ? await next(context)
                : Results.BadRequest();
        });
}
