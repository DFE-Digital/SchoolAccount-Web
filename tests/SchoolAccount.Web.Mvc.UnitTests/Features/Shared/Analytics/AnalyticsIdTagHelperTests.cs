using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using SchoolAccount.Web.Mvc.Features.Shared.Analytics;
using Shouldly;

namespace SchoolAccount.Web.Mvc.UnitTests.Features.Shared.Analytics;

public class AnalyticsIdTagHelperTests
{
    [Fact]
    public void Id_is_prefixed_with_the_analytics_page_when_analytics_is_enabled()
    {
        // Arrange
        var tagHelper = CreateTagHelper(enableApplicationInsights: true, analyticsPage: "journey");
        tagHelper.Id = "footer.link.privacy-notice";

        // Act
        var output = Process(tagHelper);

        // Assert
        output.Attributes["data-ai-id"].Value.ShouldBe("journey.footer.link.privacy-notice");
    }

    [Theory]
    [InlineData(false, "journey")]
    [InlineData(null, "journey")]
    [InlineData(true, null)]
    [InlineData(true, " ")]
    public void No_id_is_written_when_the_page_has_not_turned_analytics_on(
        bool? enableApplicationInsights,
        string? analyticsPage
    )
    {
        // Arrange
        var tagHelper = CreateTagHelper(enableApplicationInsights, analyticsPage);
        tagHelper.Id = "footer.link.privacy-notice";

        // Act
        var output = Process(tagHelper);

        // Assert
        output.Attributes.ContainsName("data-ai-id").ShouldBeFalse();
    }

    [Fact]
    public void Id_is_written_to_the_requested_attribute_when_one_is_given()
    {
        // Arrange
        var tagHelper = CreateTagHelper(enableApplicationInsights: true, analyticsPage: "journey");
        tagHelper.Id = "step-by-step.button.toggle-all";
        tagHelper.OutputAttribute = "data-toggle-all-analytics-id";

        // Act
        var output = Process(tagHelper);

        // Assert
        output.ShouldSatisfyAllConditions(
            tagOutput =>
                tagOutput
                    .Attributes["data-toggle-all-analytics-id"]
                    .Value.ShouldBe("journey.step-by-step.button.toggle-all"),
            tagOutput => tagOutput.Attributes.ContainsName("data-ai-id").ShouldBeFalse()
        );
    }

    private static AnalyticsIdTagHelper CreateTagHelper(
        bool? enableApplicationInsights,
        string? analyticsPage
    )
    {
        var viewData = new ViewDataDictionary(
            new EmptyModelMetadataProvider(),
            new ModelStateDictionary()
        );

        if (enableApplicationInsights is not null)
        {
            viewData["EnableApplicationInsights"] = enableApplicationInsights;
        }

        if (analyticsPage is not null)
        {
            viewData["AnalyticsPage"] = analyticsPage;
        }

        return new AnalyticsIdTagHelper { ViewContext = new ViewContext { ViewData = viewData } };
    }

    private static TagHelperOutput Process(AnalyticsIdTagHelper tagHelper)
    {
        var context = new TagHelperContext(
            new TagHelperAttributeList(),
            new Dictionary<object, object>(),
            "test"
        );

        var output = new TagHelperOutput(
            "a",
            new TagHelperAttributeList(),
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent())
        );

        tagHelper.Process(context, output);

        return output;
    }
}
