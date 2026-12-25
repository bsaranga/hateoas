using Hateoas.Web;
using Lissic;

namespace Hateoas.Features.Site;

// The content pages of the site. The copy lives here rather than in the templates so the
// factories stay the one place where display values are decided.

[TemplatePath("site/home.html")]
public partial class HomePage
{
    public static HomePage From() => new()
    {
        Headline = "Server-rendered pages, end to end",
        Lead = "A small web application on Kestrel with Lissic templates: one shared layout, "
             + "a product catalog with real business rules, and forms that hold on to what you typed.",
        Cards = new List<LissicTemplate>
        {
            (LissicTemplate)FeatureCard.From("Typed views",
                "Every template tag becomes a C# property, so a missing value is a compile error instead of a blank spot on the page."),
            (LissicTemplate)FeatureCard.From("A plain domain",
                "Entities and services decide what is allowed and return results — including refusals — without knowing anything about HTTP or HTML."),
            (LissicTemplate)FeatureCard.From("Forms that hold on",
                "Unreadable or refused input is shown again beside the field it came from, with the domain's own message."),
            (LissicTemplate)FeatureCard.From("One layout",
                "Header, navigation, content and footer come from a single layout shared by every page on the site."),
        },
    };
}

[TemplatePath("site/card.html")]
public partial class FeatureCard
{
    public static FeatureCard From(string title, string text) => new()
    {
        Title = title,
        Text = text,
    };
}

[TemplatePath("site/about.html")]
public partial class AboutPage { }
