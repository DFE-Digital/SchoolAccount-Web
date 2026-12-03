using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace SchoolAccount.Web.Mvc.Features.Shared.Analytics;

/// <summary>
/// Turns <c>analytics-id="footer.link.privacy-notice"</c> into
/// <c>data-ai-id="journey.footer.link.privacy-notice"</c>, prefixed with the page's
/// <c>AnalyticsPage</c>. Nothing is written unless the page sets <c>EnableApplicationInsights</c>.
/// </summary>
[HtmlTargetElement(Attributes = IdAttributeName)]
public sealed class AnalyticsIdTagHelper : TagHelper
{
    private const string IdAttributeName = "analytics-id";

    /// <summary>
    /// Runs ahead of the GOV.UK tag helpers so they render the attribute this one adds.
    /// </summary>
    public override int Order => -1000;

    /// <summary>
    /// The ID without the page prefix, for example <c>header.button.sign-out</c>.
    /// </summary>
    [HtmlAttributeName(IdAttributeName)]
    public string? Id { get; set; }

    /// <summary>
    /// The attribute to write the ID to. Defaults to <c>data-ai-id</c>, which the click
    /// analytics plugin reads; use another name when script needs to move the ID elsewhere.
    /// </summary>
    [HtmlAttributeName("analytics-id-attribute")]
    public string OutputAttribute { get; set; } = "data-ai-id";

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var analyticsPage = ViewContext.ViewData["AnalyticsPage"]?.ToString();
        var analyticsEnabled = ViewContext.ViewData["EnableApplicationInsights"] is true;

        if (
            !analyticsEnabled
            || string.IsNullOrWhiteSpace(analyticsPage)
            || string.IsNullOrWhiteSpace(Id)
        )
        {
            return;
        }

        output.Attributes.SetAttribute(OutputAttribute, $"{analyticsPage}.{Id}");
    }
}
