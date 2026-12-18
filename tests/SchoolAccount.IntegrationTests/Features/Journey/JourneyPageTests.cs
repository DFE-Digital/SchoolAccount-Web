using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using SchoolAccount.Application.Abstractions.Clients.RegisteredUsers;
using SchoolAccount.Application.Features.Actions.GetAction;
using SchoolAccount.IntegrationTests.Common;
using SchoolAccount.IntegrationTests.Common.Extensions;
using SchoolAccount.IntegrationTests.Common.Fakes;
using SchoolAccount.IntegrationTests.Common.Pages;
using SchoolAccount.IntegrationTests.Common.Stubs;
using SchoolAccount.SharedKernel;
using SchoolAccount.TestCommon.Builders.Abstractions.Clients.Collect;
using SchoolAccount.TestCommon.Constants;
using SchoolAccount.Web.Mvc.Features.Journey;
using SchoolAccount.Web.Mvc.Hosting.Options;
using SchoolAccount.Web.Mvc.Infrastructure;
using Shouldly;
using static System.Net.HttpStatusCode;
using static SchoolAccount.TestCommon.Builders.Abstractions.Clients.Collect.GetActionStatusesResponseBuilder;
using static SchoolAccount.TestCommon.Builders.Abstractions.Clients.Guidance.GuidanceContentBuilder;
using static SchoolAccount.TestCommon.Builders.Abstractions.Clients.Guidance.GuidanceImportantDateBuilder;
using static SchoolAccount.TestCommon.Builders.Abstractions.Clients.Guidance.GuidanceUnderstandStatusBuilder;
using static SchoolAccount.TestCommon.Builders.Features.Actions.GetAction.GetActionResponseBuilder;
using static SchoolAccount.TestCommon.Constants.UrlConstants;
using static SchoolAccount.Web.Mvc.Features.Shared.Formatting.StatusFormatter;

namespace SchoolAccount.IntegrationTests.Features.Journey;

public class JourneyPageTests : IClassFixture<SchoolAccountWebApplicationFactory<Program>>
{
    private readonly CancellationToken _cancellationToken = TestContext.Current.CancellationToken;
    private readonly HttpClient _client;
    private readonly SchoolAccountWebApplicationFactory<Program> _factory;
    private readonly TestFeatureFlags _featureFlags = new();
    private readonly ActionHandler _getActionHandler = Stub.ActionHandler();
    private readonly IRegisteredUsersClient _registeredUsersClient =
        Substitute.For<IRegisteredUsersClient>();
    private readonly Uri _testUri = new("https://www.gov.uk/");
    private readonly FakeTimeProvider _timeProvider = new();

    public JourneyPageTests(SchoolAccountWebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateAuthorisedClient(services =>
        {
            services.StubQueryHandler(_getActionHandler);
            services.AddSingleton<TimeProvider>(_timeProvider);
            services.UseTestFeatureFlags(_featureFlags);
            services.AddScoped(_ => _registeredUsersClient);
        });
        UserIsNotRegistered();
    }

    [Fact]
    public async Task The_action_id_in_the_url_is_passed_to_the_action_query()
    {
        // Arrange
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(AnActionResponse().AsSuccess());

        // Act
        await _client.GetAsync("/Journey/Test-Census_Action", _cancellationToken);

        // Assert
        await _getActionHandler
            .Received(1)
            .Handle(
                Arg.Is<GetActionQuery>(query => query.ActionId == "Test-Census_Action"),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task The_journey_without_an_action_id_shows_the_current_open_census()
    {
        // Arrange
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(AnActionResponse().AsSuccess());
        var client = _factory.CreateAuthorisedClient(services =>
        {
            services.StubQueryHandler(_getActionHandler);
            services.UseCurrentOpenCensus("Configured_Action");
            services.UseTestFeatureFlags(_featureFlags);
        });

        // Act
        var response = await client.GetAsync("/Journey", _cancellationToken);

        // Assert
        response.StatusCode.ShouldBe(OK);
        await _getActionHandler
            .Received(1)
            .Handle(
                Arg.Is<GetActionQuery>(query => query.ActionId == "Configured_Action"),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task An_unknown_action_id_shows_the_not_found_page()
    {
        // Arrange
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                Result.Failure<GetActionResponse>(
                    SharedKernel.Error.NotFound("Collect.ActionNotFound", "Action was not found")
                )
            );

        // Act
        var response = await _client.GetAsync("/Journey/Unknown_Action", _cancellationToken);

        // Assert
        response.StatusCode.ShouldBe(NotFound);
    }

    [Theory]
    [InlineData("Unknown%0AAction")]
    [InlineData("SchoolCensus2026_Autumn%0A")]
    [InlineData("Unknown%20Action")]
    [InlineData("Unknown%3CAction")]
    public async Task An_action_id_with_other_characters_shows_the_not_found_page(string actionId)
    {
        // Act
        var response = await _client.GetAsync($"/Journey/{actionId}", _cancellationToken);

        // Assert
        response.StatusCode.ShouldBe(NotFound);
        await _getActionHandler
            .DidNotReceive()
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task The_journey_page_shows_the_census_content()
    {
        // Arrange
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(
                        AGuidanceContent()
                            .WithTitle("Test Journey Title")
                            .WithCaption("This is a test caption")
                            .WithOverview("This is a test overview")
                            .WithSupportServiceTitle("Test Support Service")
                    )
                    .WithSchoolStatus(TheSignedInSchoolsStatus("Test Status"))
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage.ShouldSatisfyAllConditions(
            page => page.GetPageTitle().ShouldBe("Journey"),
            page => page.GetFirstHeading().ShouldBe("Test Journey Title"),
            page => page.GetFirstBodyParagraph().ShouldBe("This is a test overview"),
            page => page.GetFirstCaption().ShouldBe("This is a test caption"),
            page => page.GetFirstTag().ShouldBe("Test Status"),
            page =>
                page.GetElementContentByText(".govuk-heading-m", "Test Support Service")
                    .ShouldBe("Test Support Service")
        );
    }

    [Theory]
    [InlineData("")]
    [InlineData("      ")]
    public async Task The_overview_is_hidden_when_it_is_blank(string overview)
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(AGuidanceContent().WithOverview(overview))
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);

        var overviewHeading = journeyPage.GetElementContentByText(".govuk-heading-m", "Overview");
        overviewHeading.ShouldBeNull();
    }

    [Fact]
    public async Task Important_dates_are_visible_on_the_journey_page()
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(
                        AGuidanceContent()
                            .WithImportantDate(
                                AnImportantDate()
                                    .WithLabel("Test Important Date")
                                    .WithDate(2026, 10, 1)
                            )
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);

        var importantDates = journeyPage.GetSummaryListPairs();
        importantDates.ShouldNotBeNull();
        importantDates.Count.ShouldBe(1);
        importantDates.ShouldContainKeyAndValue<string, string>(
            "Test Important Date",
            "1 October 2026"
        );
    }

    [Fact]
    public async Task Important_dates_do_not_render_when_empty()
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(AnActionResponse().WithGuidance(AGuidanceContent()).AsSuccess());

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);

        var importantDates = journeyPage.GetSummaryListPairs();
        importantDates.ShouldBeEmpty();
    }

    [Fact]
    public async Task Every_important_date_is_shown()
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(
                        AGuidanceContent()
                            .WithImportantDates(
                                AnImportantDate().WithLabel("Census due").WithDate(2026, 10, 1),
                                AnImportantDate().WithLabel("Return date").WithDate(2026, 10, 28)
                            )
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);

        var importantDates = journeyPage.GetSummaryListPairs();
        importantDates.ShouldSatisfyAllConditions(
            dateList => dateList.Count.ShouldBe(2),
            dateList =>
                dateList.ShouldContainKeyAndValue<string, string>("Census due", "1 October 2026"),
            dateList =>
                dateList.ShouldContainKeyAndValue<string, string>("Return date", "28 October 2026")
        );
    }

    [Fact]
    public async Task Important_dates_are_shown_earliest_first()
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(
                        AGuidanceContent()
                            .WithImportantDates(
                                AnImportantDate().WithLabel("Later").WithDate(2026, 11, 15),
                                AnImportantDate().WithLabel("Earlier").WithDate(2026, 10, 1)
                            )
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);

        var importantDateRows = journeyPage.GetSummaryListRows();
        importantDateRows.ShouldNotBeNull();
        importantDateRows[0].ShouldBe(("Earlier", "1 October 2026"));
        importantDateRows[1].ShouldBe(("Later", "15 November 2026"));
    }

    [Fact]
    public async Task Call_to_action_button_is_visible_on_the_journey_page()
    {
        // Arrange
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(
                        AGuidanceContent()
                            .WithCallToActionLabel("Test Call To Action")
                            .WithCallToActionUrl(_testUri)
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);

        var callToActionButton = journeyPage.GetElementByHref(
            "a.govuk-button",
            _testUri.ToString()
        );

        callToActionButton.ShouldNotBeNull();
        journeyPage.GetTextOf(callToActionButton).ShouldBe("Test Call To Action opens in new tab");
    }

    [Fact]
    public async Task Call_to_action_button_has_hidden_opens_in_new_tab_text_for_screen_readers()
    {
        // Arrange
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(AnActionResponse().AsSuccess());

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);

        var callToActionButton = journeyPage.GetElementByHref(
            "a.govuk-button",
            "https://www.gov.uk/guidance/complete-the-school-census/generate-and-submit-your-return"
        );

        callToActionButton.ShouldNotBeNull();
        journeyPage
            .GetTextOf(callToActionButton)
            .ShouldBe("Go to Autumn Census 2026 opens in new tab");
        journeyPage.GetVisuallyHiddenTextOnElement(callToActionButton).ShouldBe("opens in new tab");
    }

    [Fact]
    public async Task Call_to_action_button_is_hidden_for_MAT_users()
    {
        // Arrange
        _client.WithOrganisation(OrganisationConstants.TrustJson);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(AnActionResponse().AsSuccess());

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);

        var callToActionButton = journeyPage.GetElementByHref(
            "a.govuk-button",
            "https://www.gov.uk/guidance/complete-the-school-census/generate-and-submit-your-return"
        );

        callToActionButton.ShouldBeNull();
    }

    [Theory]
    [InlineData(GuidanceStyles.StepByStep)]
    [InlineData(GuidanceStyles.Links)]
    public async Task The_page_is_marked_with_the_users_guidance_style(string guidanceVariant)
    {
        // Arrange
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        UserHasGuidanceVariant(guidanceVariant);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(AnActionResponse().AsSuccess());

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage.GetGuidanceStyle().ShouldBe(guidanceVariant);
    }

    [Fact]
    public async Task A_trust_users_page_is_marked_with_their_guidance_style()
    {
        // Arrange
        _client.WithOrganisation(OrganisationConstants.TrustJson);
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        UserHasGuidanceVariant(GuidanceStyles.Links);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(AnActionResponse().AsSuccess());

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage.GetGuidanceStyle().ShouldBe(GuidanceStyles.Links);
    }

    [Theory]
    [InlineData(OrganisationConstants.TrustJson)]
    [InlineData(OrganisationConstants.SingleSchoolJson)]
    public async Task A_user_marked_with_links_style_can_see_the_guidance_links(
        string organisationJson
    )
    {
        // Arrange
        _client.WithOrganisation(organisationJson);
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        UserHasGuidanceVariant(GuidanceStyles.Links);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(
                        AGuidanceContent()
                            .WithLink(
                                "Test link",
                                "https://test.example",
                                "New description",
                                new DateOnly(2026, 10, 1)
                            )
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage.GetGuidanceStyle().ShouldBe(GuidanceStyles.Links);

        var links = journeyPage.GetGuidanceLinksComponent().GetLinks();
        links.Count.ShouldBe(1);
        links[0]
            .ShouldSatisfyAllConditions(
                link => link.GetTitle().ShouldBe("Test link"),
                link => link.GetHref().ShouldBe("https://test.example/"),
                link => link.GetDescription().ShouldBe("New description"),
                link => link.GetLastUpdated().ShouldBe("Last updated: 1 October 2026")
            );
    }

    [Fact]
    public async Task Each_guidance_link_opens_in_a_new_tab()
    {
        // Arrange
        _client.WithOrganisation(OrganisationConstants.TrustJson);
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        UserHasGuidanceVariant(GuidanceStyles.Links);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(
                        AGuidanceContent()
                            .WithLink(
                                "Test link",
                                "https://test.example",
                                "New description",
                                new DateOnly(2026, 10, 1)
                            )
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage.GetGuidanceStyle().ShouldBe(GuidanceStyles.Links);

        var links = journeyPage.GetGuidanceLinksComponent().GetLinks();
        links.ShouldNotBeEmpty();
        links.ShouldAllBe(link =>
            link.GetTarget() == "_blank" && link.GetRel() == "noreferrer noopener"
        );
    }

    [Fact]
    public async Task Browser_analytics_are_tagged_with_the_users_guidance_style()
    {
        // Arrange
        var client = _factory.CreateAuthorisedClient(services =>
        {
            services.StubQueryHandler(_getActionHandler);
            services.AddSingleton<TimeProvider>(_timeProvider);
            services.UseTestFeatureFlags(_featureFlags);
            services.AddScoped(_ => _registeredUsersClient);
            services.Configure<ClientAnalyticsOptions>(options =>
            {
                options.Enabled = true;
                options.ConnectionString = "InstrumentationKey=test";
            });
        });

        _featureFlags.Disable(FeatureFlags.CensusClosure);
        UserHasGuidanceVariant(GuidanceStyles.Links);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(AnActionResponse().AsSuccess());

        // Act
        var response = await client.GetAsync(JourneyUrl, _cancellationToken);
        var html = await response.Content.ReadAsStringAsync(_cancellationToken);

        // Assert
        response.StatusCode.ShouldBe(OK);
        html.ShouldContain("const guidanceStyle = \"links\";");
        html.ShouldContain("properties.guidanceStyle = guidanceStyle;");
    }

    [Fact]
    public async Task A_user_who_is_not_registered_gets_step_by_step_guidance()
    {
        // Arrange
        UserIsNotRegistered();
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(AnActionResponse().AsSuccess());

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage.GetGuidanceStyle().ShouldBe(GuidanceStyles.StepByStep);
    }

    [Fact]
    public async Task There_are_steps_on_the_page_by_default()
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(AnActionResponse().WithGuidance(AGuidanceContent().WithSteps()).AsSuccess());

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);

        var component = journeyPage.GetStepsComponent();
        component.IsPresent.ShouldBeTrue();

        var steps = component.GetSteps();
        steps.Count.ShouldBeGreaterThan(0);
        steps
            .Select(x => x.GetTitle())
            .ShouldBeSubsetOf(["This is a fake step 1", "This is a fake step 2"]);
    }

    [Fact]
    public async Task Each_step_is_identified_by_its_key_so_content_can_link_to_it()
    {
        // Arrange
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(
                        AGuidanceContent()
                            .WithStep("check-census-dates", "Check the census dates")
                            .WithStep(string.Empty, "Step without a key")
                            .WithStep("submit-return", "Submit your return")
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        journeyPage
            .GetStepsComponent()
            .GetSteps()
            .Select(step => step.GetId())
            .ShouldBe(["check-census-dates", "step-2", "submit-return"]);
    }

    [Fact]
    public async Task The_school_status_table_is_not_shown_to_a_single_school()
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithSchoolStatuses(
                        AnActionStatusesResponse()
                            .WithName("Test School 1")
                            .WithAction(
                                "Autumn Census 2026",
                                "Not Started",
                                1,
                                2,
                                new DateTime(2026, 10, 3, 9, 0, 0, DateTimeKind.Utc)
                            )
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);

        journeyPage.GetTableHeaders().ShouldBeEmpty();
        journeyPage.GetTableRows().ShouldBeEmpty();
        journeyPage.GetTableCellByHeader().ShouldBeEmpty();
    }

    [Fact]
    public async Task School_statuses_are_displayed_for_multi_academy_trust()
    {
        // Arrange
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        var octoberFirst2026 = new DateTime(2026, 10, 1, 2, 0, 0, DateTimeKind.Utc);
        var octoberFourth2026 = new DateTime(2026, 10, 4, 9, 0, 0, DateTimeKind.Utc);

        _timeProvider.SetUtcNow(octoberFourth2026);
        _client.WithOrganisation(OrganisationConstants.TrustJson);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithSchoolStatuses(
                        AnActionStatusesResponse()
                            .WithName("Test School 1")
                            .WithAction("Autumn Census 2026", "Unknown"),
                        AnActionStatusesResponse()
                            .WithName("Test School 2")
                            .WithAction("Autumn Census 2026", "Submitted", 1, 2, octoberFirst2026)
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);

        var tableHeadings = journeyPage.GetTableHeaders();
        tableHeadings.ShouldSatisfyAllConditions(
            headings => headings[0].ShouldBe("Name"),
            headings => headings[1].ShouldBe("Status"),
            headings => headings[2].ShouldBe("Last Changed"),
            headings => headings[3].ShouldBe("Errors"),
            headings => headings[4].ShouldBe("Queries")
        );

        var tableRows = journeyPage.GetTableRows();
        tableRows.Count.ShouldBe(2);

        var schoolStatus = journeyPage.GetTableCellByHeader();
        schoolStatus.Count.ShouldBe(2);
        schoolStatus[0]
            .ShouldSatisfyAllConditions(
                status => status["Name"].ShouldBe("Test School 1"),
                status => status["Status"].ShouldBe("Unknown"),
                status => status["Last Changed"].ShouldBe(""),
                status => status["Errors"].ShouldBe(""),
                status => status["Queries"].ShouldBe("")
            );
        schoolStatus[1]
            .ShouldSatisfyAllConditions(
                status => status["Name"].ShouldBe("Test School 2"),
                status => status["Status"].ShouldBe("Submitted"),
                status => status["Last Changed"].ShouldBe("4 days ago"),
                status => status["Errors"].ShouldBe("1"),
                status => status["Queries"].ShouldBe("2")
            );
    }

    [Fact]
    public async Task No_schools_message_is_displayed_when_trust_has_no_schools()
    {
        // Arrange
        _client.WithOrganisation(OrganisationConstants.TrustJson);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(AnActionResponse().AsSuccess());

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);

        journeyPage.HasTable().ShouldBeFalse();
        journeyPage
            .GetElementContentByText(
                ".govuk-inset-text p",
                "There are currently no schools to display for Test Multi Academy Trust."
            )
            .ShouldNotBeNull();

        var contactLink = journeyPage
            .GetElementByHref("a.govuk-link", "https://help.signin.education.gov.uk/contact-us")
            .ShouldNotBeNull();
        journeyPage
            .GetTextOf(contactLink)
            .ShouldBe("contact the DfE Sign In team (opens in a new tab)");
    }

    [Fact]
    public async Task Status_explanations_are_shown_when_the_census_is_available()
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(
                        AGuidanceContent()
                            .WithUnderstandStatus(
                                AUnderstandStatus()
                                    .WithName("Test Status")
                                    .WithDescription("Test status description.")
                            )
                    )
                    .WithSchoolStatus(TheSignedInSchoolsStatus("Authorised"))
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage
            .GetElementContentByText("li", "Test Status")
            .ShouldBe("Test Status: Test status description.");
    }

    [Fact]
    public async Task Status_explanations_are_shown_for_a_multi_academy_trust()
    {
        // Arrange
        _client.WithOrganisation(OrganisationConstants.TrustJson);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(
                        AGuidanceContent()
                            .WithUnderstandStatus(
                                AUnderstandStatus()
                                    .WithName("Test Status")
                                    .WithDescription("Test status description.")
                            )
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage
            .GetElementContentByText("li", "Test Status")
            .ShouldBe("Test Status: Test status description.");
    }

    [Fact]
    public async Task Status_explanations_unavailable_overview_is_shown_when_all_schools_under_a_trust_have_unavailable_statuses()
    {
        // Arrange
        _client.WithOrganisation(OrganisationConstants.TrustJson);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithSchoolStatuses(
                        AnActionStatusesResponse()
                            .WithName("Test School 1")
                            .WithAction("Autumn Census 2026", CollectUnavailableStatus)
                    )
                    .WithGuidance(
                        AGuidanceContent()
                            .WithUnderstandStatus(
                                AUnderstandStatus()
                                    .WithName("Test Status")
                                    .WithDescription("Test status description.")
                            )
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage
            .GetElementContentByText(
                "p",
                "Statuses are currently unavailable. When we can display status information, you can see what they mean below."
            )
            .ShouldNotBeNull();
        journeyPage
            .GetElementContentByText("li", "Test Status")
            .ShouldBe("Test Status: Test status description.");
    }

    [Fact]
    public async Task Status_explanations_are_not_shown_for_a_trust_when_no_explanations_have_been_retrieved()
    {
        // Arrange
        _client.WithOrganisation(OrganisationConstants.TrustJson);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithSchoolStatuses(
                        AnActionStatusesResponse()
                            .WithName("Test School 1")
                            .WithAction("Autumn Census 2026", CollectUnavailableStatus)
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage.GetElementContentByText(".govuk-heading-m", "About your status").ShouldBeNull();
        journeyPage
            .GetElementContentByText(
                "p",
                "Statuses are currently unavailable. When we can display status information, you can see what they mean below."
            )
            .ShouldBeNull();
    }

    [Fact]
    public async Task Status_explanations_unavailable_overview_is_not_shown_when_one_school_under_a_trust_does_not_have_an_unavailable_status()
    {
        // Arrange
        _client.WithOrganisation(OrganisationConstants.TrustJson);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithSchoolStatuses(
                        AnActionStatusesResponse()
                            .WithName("Test School 1")
                            .WithAction("Autumn Census 2026", CollectUnavailableStatus),
                        AnActionStatusesResponse()
                            .WithName("Test School 2")
                            .WithAction("Autumn Census 2026", "Approved")
                    )
                    .WithGuidance(
                        AGuidanceContent()
                            .WithUnderstandStatus(
                                AUnderstandStatus()
                                    .WithName("Test Status")
                                    .WithDescription("Test status description.")
                            )
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage
            .GetElementContentByText(
                "p",
                "Statuses are currently unavailable. When we can display status information, you can see what they mean below."
            )
            .ShouldBeNull();
    }

    [Fact]
    public async Task Status_explanations_unavailable_overview_is_shown_when_a_single_school_has_an_unavailable_status()
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(
                        AGuidanceContent()
                            .WithUnderstandStatus(
                                AUnderstandStatus()
                                    .WithName("Test Status")
                                    .WithDescription("Test status description.")
                            )
                    )
                    .WithSchoolStatus(TheSignedInSchoolsStatus(CollectUnavailableStatus))
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage
            .GetElementContentByText(
                "p",
                "Statuses are currently unavailable. When we can display status information, you can see what they mean below."
            )
            .ShouldNotBeNull();
        journeyPage
            .GetElementContentByText("li", "Test Status")
            .ShouldBe("Test Status: Test status description.");
    }

    [Fact]
    public async Task Status_explanations_unavailable_overview_is_not_shown_when_a_single_school_does_not_have_an_unavailable_status()
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(
                        AGuidanceContent()
                            .WithUnderstandStatus(
                                AUnderstandStatus()
                                    .WithName("Test Status")
                                    .WithDescription("Test status description.")
                            )
                    )
                    .WithSchoolStatus(TheSignedInSchoolsStatus("Approved"))
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage
            .GetElementContentByText(
                "p",
                "Statuses are currently unavailable. When we can display status information, you can see what they mean below."
            )
            .ShouldBeNull();
    }

    [Fact]
    public async Task Status_explanations_are_not_shown_for_a_single_school_when_no_explanations_have_been_retrieved()
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(AGuidanceContent())
                    .WithSchoolStatus(TheSignedInSchoolsStatus("Approved"))
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage.GetElementContentByText(".govuk-heading-m", "About your status").ShouldBeNull();
    }

    [Fact]
    public async Task Status_explanations_are_not_shown_for_a_single_school_when_no_explanations_have_been_retrieved_and_there_is_an_unavailable_status()
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(AGuidanceContent())
                    .WithSchoolStatus(TheSignedInSchoolsStatus(CollectUnavailableStatus))
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage.GetElementContentByText(".govuk-heading-m", "About your status").ShouldBeNull();
        journeyPage
            .GetElementContentByText(
                "p",
                "Statuses are currently unavailable. When we can display status information, you can see what they mean below."
            )
            .ShouldBeNull();
    }

    [Fact]
    public async Task Census_closure_banner_is_shown_when_the_closure_feature_flag_is_enabled()
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(AGuidanceContent().WithTitle("Autumn school census"))
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);

        journeyPage
            .GetElementContentByText("h2", "The Autumn school census has now closed")
            .ShouldBe("The Autumn school census has now closed");
    }

    [Fact]
    public async Task Help_banner_is_not_shown_when_the_closure_feature_flag_is_enabled()
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(
                        AGuidanceContent()
                            .WithSupportServiceTitle("Get help with the Autumn school census")
                    )
                    .AsSuccess()
            );

        // Act
        var html = await _client.GetStringAsync(JourneyUrl, _cancellationToken);

        // Assert
        html.ShouldNotContain("Get help with the Autumn school census");
    }

    [Fact]
    public async Task Go_to_Collect_button_is_not_shown_when_the_closure_feature_flag_is_enabled()
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(AGuidanceContent().WithCallToActionLabel("Go to COLLECT"))
                    .AsSuccess()
            );

        // Act
        var html = await _client.GetStringAsync(JourneyUrl, _cancellationToken);

        // Assert
        html.ShouldNotContain("Go to COLLECT");
    }

    [Fact]
    public async Task The_school_status_tables_last_updated_date_is_shown_as_a_full_date_when_the_closure_feature_flag_is_enabled()
    {
        // Arrange
        var octoberFirst2026 = new DateTime(2026, 10, 1, 2, 0, 0, DateTimeKind.Utc);
        var octoberFourth2026 = new DateTime(2026, 10, 4, 9, 0, 0, DateTimeKind.Utc);

        _timeProvider.SetUtcNow(octoberFourth2026);
        _client.WithOrganisation(OrganisationConstants.TrustJson);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithSchoolStatuses(
                        AnActionStatusesResponse()
                            .WithName("Test School 2")
                            .WithAction("Autumn Census 2026", "Submitted", 1, 2, octoberFirst2026)
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);

        var schoolStatus = journeyPage.GetTableCellByHeader();
        schoolStatus.Count.ShouldBe(1);
        schoolStatus[0]
            .ShouldSatisfyAllConditions(
                status => status["Name"].ShouldBe("Test School 2"),
                status => status["Status"].ShouldBe("Submitted"),
                status => status["Last Changed"].ShouldBe("1 October 2026"),
                status => status["Errors"].ShouldBe("1"),
                status => status["Queries"].ShouldBe("2")
            );
    }

    [Fact]
    public async Task Give_feedback_button_carries_its_analytics_id()
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(AnActionResponse().AsSuccess());

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);

        var giveFeedbackButton = journeyPage.GetElementContainingText("button", "Give feedback");

        giveFeedbackButton.ShouldNotBeNull();
        giveFeedbackButton
            .GetAttribute("data-ai-id")
            .ShouldBe("journey.feedback.button.give-feedback");
    }

    [Fact]
    public async Task The_status_errors_and_queries_tags_are_visible_for_single_establishments()
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithSchoolStatuses(
                        AnActionStatusesResponse()
                            .WithId(OrganisationConstants.FakeSchoolId)
                            .WithName("Test School 1")
                            .WithAction(
                                "Autumn Census 2026",
                                "Authorised",
                                1,
                                2,
                                new DateTime(2026, 10, 3, 9, 0, 0, DateTimeKind.Utc)
                            )
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage.ShouldSatisfyAllConditions(
            page => page.GetElementContainingText(".govuk-tag", "Authorised").ShouldNotBeNull(),
            page => page.GetElementContainingText(".govuk-tag", "Errors: 1").ShouldNotBeNull(),
            page => page.GetElementContainingText(".govuk-tag", "Queries: 2").ShouldNotBeNull()
        );
    }

    [Theory]
    [InlineData(CollectNoDataStatus, CollectNoDataStatus)]
    [InlineData(CollectUnavailableStatus, StatusUnavailableLabel)]
    public async Task The_errors_and_queries_tags_are_not_visible_when_the_status_is_no_data_or_unavailable(
        string status,
        string displayedStatus
    )
    {
        // Arrange
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithSchoolStatuses(
                        AnActionStatusesResponse()
                            .WithId(OrganisationConstants.FakeSchoolId)
                            .WithName("Test School 1")
                            .WithAction(
                                "Autumn Census 2026",
                                status,
                                1,
                                2,
                                new DateTime(2026, 10, 3, 9, 0, 0, DateTimeKind.Utc)
                            )
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage.ShouldSatisfyAllConditions(
            page => page.GetFirstTag().ShouldBe(displayedStatus),
            page => page.GetElementContainingText(".govuk-tag", "Errors").ShouldBeNull(),
            page => page.GetElementContainingText(".govuk-tag", "Queries").ShouldBeNull()
        );
    }

    [Fact]
    public async Task A_single_school_with_no_status_from_Collect_shows_status_unavailable_without_errors_and_queries()
    {
        // Arrange
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(AnActionResponse().AsSuccess());

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage.ShouldSatisfyAllConditions(
            page => page.GetFirstTag().ShouldBe(StatusUnavailableLabel),
            page => page.GetElementContainingText(".govuk-tag", "Errors").ShouldBeNull(),
            page => page.GetElementContainingText(".govuk-tag", "Queries").ShouldBeNull()
        );
    }

    [Fact]
    public async Task A_single_school_with_no_status_from_Collect_sees_that_statuses_are_unavailable()
    {
        // Arrange
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithGuidance(
                        AGuidanceContent()
                            .WithUnderstandStatus(
                                AUnderstandStatus()
                                    .WithName("Test Status")
                                    .WithDescription("Test status description.")
                            )
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage
            .GetElementContentByText(
                "p",
                "Statuses are currently unavailable. When we can display status information, you can see what they mean below."
            )
            .ShouldNotBeNull();
    }

    [Fact]
    public async Task A_single_school_with_only_an_error_count_sees_errors_without_queries()
    {
        // Arrange
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithSchoolStatus(
                        AnActionStatusesResponse()
                            .WithId(OrganisationConstants.FakeSchoolId)
                            .WithAction(JourneyActionId, "Authorised", errors: 3, queries: null)
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage.ShouldSatisfyAllConditions(
            page => page.GetElementContentByText(".govuk-tag", "Errors").ShouldBe("Errors: 3"),
            page => page.GetElementContainingText(".govuk-tag", "Queries").ShouldBeNull()
        );
    }

    [Fact]
    public async Task A_single_school_without_error_and_query_counts_does_not_show_blank_counts()
    {
        // Arrange
        _featureFlags.Disable(FeatureFlags.CensusClosure);
        _getActionHandler
            .Handle(Arg.Any<GetActionQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                AnActionResponse()
                    .WithSchoolStatus(
                        AnActionStatusesResponse()
                            .WithId(OrganisationConstants.FakeSchoolId)
                            .WithAction(JourneyActionId, "Authorised", errors: null, queries: null)
                    )
                    .AsSuccess()
            );

        // Act
        var response = await _client.GetAsync(JourneyUrl, _cancellationToken);
        var journeyPage = await AngleSharpPage.FromResponseAsync<JourneyPage>(
            response,
            _cancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(OK);
        journeyPage.ShouldSatisfyAllConditions(
            page => page.GetFirstTag().ShouldBe("Authorised"),
            page => page.GetElementContainingText(".govuk-tag", "Errors").ShouldBeNull(),
            page => page.GetElementContainingText(".govuk-tag", "Queries").ShouldBeNull()
        );
    }

    private static GetActionStatusesResponseBuilder TheSignedInSchoolsStatus(string status)
    {
        return AnActionStatusesResponse()
            .WithId(OrganisationConstants.FakeSchoolId)
            .WithAction(JourneyActionId, status);
    }

    private void UserHasGuidanceVariant(string guidanceVariant)
    {
        _registeredUsersClient
            .GetRegisteredUser(
                Arg.Any<SharedKernel.Authentication.Organisation>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(
                new RegisteredUser
                {
                    EmailAddress = "user@example.com",
                    OrganisationKey = "9992001",
                    GuidanceVariant = guidanceVariant,
                }
            );
    }

    private void UserIsNotRegistered()
    {
        _registeredUsersClient
            .GetRegisteredUser(
                Arg.Any<SharedKernel.Authentication.Organisation>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(
                Result.Failure<RegisteredUser>(
                    SharedKernel.Error.NotFound("RegisteredUsers.NotFound", "Not registered")
                )
            );
    }
}
