using AngleSharp.Html.Dom;
using NSubstitute;
using SchoolAccount.Application.Features.Collect.GetCensusJourney;
using SchoolAccount.IntegrationTests.Common;
using SchoolAccount.IntegrationTests.Common.Extensions;
using SchoolAccount.IntegrationTests.Common.Pages;
using SchoolAccount.IntegrationTests.Common.Stubs;
using Shouldly;
using static System.Net.HttpStatusCode;
using static SchoolAccount.IntegrationTests.Common.Builders.Features.Collect.GetCensusJourney.Responses.GetCensusJourneyResponseBuilder;
using static SchoolAccount.TestCommon.Constants.UrlConstants;

namespace SchoolAccount.IntegrationTests.Features.CrossCutting;

public class FooterTests : IClassFixture<SchoolAccountWebApplicationFactory<Program>>
{
    private readonly CancellationToken _cancellationToken = TestContext.Current.CancellationToken;
    private readonly SchoolAccountWebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly CensusJourneyHandler _getCensusJourneyHandler = Stub.CensusJourneyHandler();

    public FooterTests(SchoolAccountWebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateAuthorisedClient(services =>
            services.StubQueryHandler(_getCensusJourneyHandler)
        );
    }

    [Theory]
    [InlineData(JourneyUrl)]
    public async Task Footer_is_displayed_on_pages_across_the_service(string pageUrl)
    {
        // Arrange
        _getCensusJourneyHandler
            .Handle(Arg.Any<GetCensusJourneyQuery>(), Arg.Any<CancellationToken>())
            .Returns(AGetCensusJourneyResponse().AsSuccess());

        // Act
        var response = await _client.GetAsync(pageUrl, _cancellationToken);

        var page = await AngleSharpPage.FromResponseAsync<CommonPage>(response, _cancellationToken);

        // Assert
        response.StatusCode.ShouldBe(OK);
        page.GetFooter().ShouldNotBeNull();
    }

    [Fact]
    public async Task Footer_is_displayed_on_the_start_page()
    {
        // Arrange
        var client = _factory.CreateUnauthenticatedClient();

        // Act
        var response = await client.GetAsync(StartUrl, _cancellationToken);

        var page = await AngleSharpPage.FromResponseAsync<CommonPage>(response, _cancellationToken);

        // Assert
        response.StatusCode.ShouldBe(OK);
        page.GetFooter().ShouldNotBeNull();
    }

    [Fact]
    public async Task Footer_includes_an_accessibility_statement()
    {
        // Arrange
        _getCensusJourneyHandler
            .Handle(Arg.Any<GetCensusJourneyQuery>(), Arg.Any<CancellationToken>())
            .Returns(AGetCensusJourneyResponse().AsSuccess());

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);

        var page = await AngleSharpPage.FromResponseAsync<CommonPage>(response, _cancellationToken);

        // Assert
        response.StatusCode.ShouldBe(OK);

        var accessibilityLink =
            page.GetElementContainingText(".govuk-footer__link", "Accessibility statement")
            as IHtmlAnchorElement;

        accessibilityLink.ShouldNotBeNull();

        accessibilityLink.Href.ShouldBe(
            "https://accessibility-statements.education.gov.uk/statement/12"
        );
    }

    [Fact]
    public async Task Footer_includes_a_privacy_notice()
    {
        // Arrange
        _getCensusJourneyHandler
            .Handle(Arg.Any<GetCensusJourneyQuery>(), Arg.Any<CancellationToken>())
            .Returns(AGetCensusJourneyResponse().AsSuccess());

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);

        var page = await AngleSharpPage.FromResponseAsync<CommonPage>(response, _cancellationToken);

        // Assert
        response.StatusCode.ShouldBe(OK);

        var privacyNoticeLink =
            page.GetElementContainingText(".govuk-footer__link", "Privacy notice")
            as IHtmlAnchorElement;

        privacyNoticeLink.ShouldNotBeNull();

        privacyNoticeLink.Href.ShouldBe(
            "https://www.gov.uk/government/publications/privacy-information-education-providers-workforce-including-teachers/privacy-information-education-providers-workforce-including-teachers"
        );
    }

    [Theory]
    [InlineData("Accessibility statement", "journey.footer.link.accessibility-statement")]
    [InlineData("Privacy notice", "journey.footer.link.privacy-notice")]
    public async Task Footer_link_carries_its_analytics_id_on_the_page_that_turns_analytics_on(
        string linkText,
        string expectedAnalyticsId
    )
    {
        // Arrange
        _getCensusJourneyHandler
            .Handle(Arg.Any<GetCensusJourneyQuery>(), Arg.Any<CancellationToken>())
            .Returns(AGetCensusJourneyResponse().AsSuccess());

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);

        var page = await AngleSharpPage.FromResponseAsync<CommonPage>(response, _cancellationToken);

        // Assert
        response.StatusCode.ShouldBe(OK);

        var footerLink = page.GetElementContainingText(".govuk-footer__link", linkText);

        footerLink.ShouldNotBeNull();
        footerLink.GetAttribute("data-ai-id").ShouldBe(expectedAnalyticsId);
    }
}
