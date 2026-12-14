using NSubstitute;
using SchoolAccount.Application.Abstractions.Clients;
using SchoolAccount.Application.Features.Collect.Actions.GetAction;
using SchoolAccount.Application.Features.Collect.CensusStatuses;
using SchoolAccount.Application.Features.Collect.GetCensusJourney;
using SchoolAccount.Application.Features.Collect.GetCensusJourney.Responses;
using SchoolAccount.SharedKernel;
using SchoolAccount.SharedKernel.Authentication;
using Shouldly;
using static SchoolAccount.Application.UnitTests.Common.Builders.Features.Collect.GetCensusJourney.Responses.GetAcademyEstablishmentResponseBuilder;
using static SchoolAccount.Application.UnitTests.Common.Builders.Features.Collect.GetCensusJourney.Responses.GetAcademyTrustResponseBuilder;
using static SchoolAccount.TestCommon.Builders.Features.Collect.Actions.GetAction.GetActionResponseBuilder;
using static SchoolAccount.TestCommon.Builders.Features.Collect.CensusStatuses.CensusStatusesResponseBuilder;
using static SchoolAccount.TestCommon.Builders.Features.Collect.GetCensusJourney.Responses.GetCensusJourneyContentResponseBuilder;

namespace SchoolAccount.Application.UnitTests.Features.Collect.GetCensusJourney;

public class GetCensusJourneyHandlerTests
{
    private static readonly GetCensusJourneyQuery _matQuery = CreateMatQuery();

    private readonly IAcademiesApiClient _academiesApiClient =
        Substitute.For<IAcademiesApiClient>();

    private readonly CancellationToken _cancellationToken = TestContext.Current.CancellationToken;
    private readonly ICollectApiClient _collectApiClient = Substitute.For<ICollectApiClient>();

    public GetCensusJourneyHandlerTests()
    {
        MockGetAcademiesResponse(AnAcademyTrust().Build());
        MockGetActionResponse(AnActionResponse().Build());
        MockCensusStatusesResponse(ACensusStatusResponse().Build());
        MockGetCensusJourneyContentResponse(ACensusJourneyContentResponse().Build());
    }

    [Fact]
    public async Task Academies_api_is_called_when_the_organisation_is_not_of_an_establishment_category()
    {
        // Arrange
        var handler = CreateHandler();

        // Act
        await handler.Handle(_matQuery, _cancellationToken);

        // Assert
        await _academiesApiClient
            .Received(1)
            .GetTrustDetails(_matQuery.Organisation.Ukprn!, _cancellationToken);
    }

    [Fact]
    public async Task Academies_api_is_not_called_when_the_organisation_ukprn_is_null()
    {
        // Arrange
        var query = _matQuery with { Organisation = _matQuery.Organisation with { Ukprn = null } };

        var handler = CreateHandler();

        // Act
        await handler.Handle(query, _cancellationToken);

        // Assert
        await _academiesApiClient
            .DidNotReceive()
            .GetTrustDetails(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Academies_api_is_bypassed_when_the_organisation_is_of_establishment_category()
    {
        // Arrange
        var query = _matQuery with
        {
            Organisation = _matQuery.Organisation with
            {
                Category = new Category { Id = "001", Name = "Establishment" },
            },
        };

        var handler = CreateHandler();

        // Act
        await handler.Handle(query, _cancellationToken);

        // Assert
        await _academiesApiClient
            .DidNotReceive()
            .GetTrustDetails(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task The_trusts_establishments_are_used_as_the_census_status_organisations()
    {
        // Arrange
        MockGetAcademiesResponse(
            AnAcademyTrust()
                .WithEstablishments(
                    AnAcademyEstablishment().WithName("First Establishment"),
                    AnAcademyEstablishment().WithName("Second Establishment")
                )
                .Build()
        );
        var handler = CreateHandler();

        // Act
        await handler.Handle(_matQuery, _cancellationToken);

        // Assert
        await _collectApiClient
            .Received(1)
            .GetCensusStatuses(
                _matQuery.ActionId,
                _matQuery.Id,
                _matQuery.EmailAddress,
                Arg.Is<IReadOnlyList<Organisation>>(organisations =>
                    organisations.Count == 2
                    && organisations[0].Name == "First Establishment"
                    && organisations[1].Name == "Second Establishment"
                ),
                _cancellationToken
            );
    }

    [Fact]
    public async Task The_content_and_statuses_are_mapped_into_a_successful_response()
    {
        // Arrange
        var content = ACensusJourneyContentResponse().Build();
        var status = ACensusStatusResponse().Build();
        MockGetCensusJourneyContentResponse(content);
        MockCensusStatusesResponse(status);
        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(_matQuery, _cancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Content.ShouldBe(content);
        result.Value.SchoolStatuses.ShouldBe([status]);
    }

    [Fact]
    public async Task The_action_is_fetched_for_the_queried_action_and_organisations()
    {
        // Arrange
        var handler = CreateHandler();

        // Act
        await handler.Handle(_matQuery, _cancellationToken);

        // Assert
        await _collectApiClient
            .Received(1)
            .GetAction(
                _matQuery.ActionId,
                _matQuery.Id,
                _matQuery.EmailAddress,
                Arg.Any<IReadOnlyList<Organisation>>(),
                _cancellationToken
            );
    }

    [Fact]
    public async Task The_actions_guidance_url_is_used_to_fetch_the_content()
    {
        // Arrange
        var guidanceUrl = new Uri("https://guidance.example.com/SchoolCensus2026_Autumn.json");
        MockGetActionResponse(AnActionResponse().WithGuidanceUrl(guidanceUrl).Build());
        var handler = CreateHandler();

        // Act
        await handler.Handle(_matQuery, _cancellationToken);

        // Assert
        await _collectApiClient
            .Received(1)
            .GetCensusJourneyContent(
                _matQuery.ActionId,
                guidanceUrl,
                _matQuery.Id,
                _matQuery.EmailAddress,
                Arg.Any<IReadOnlyList<Organisation>>(),
                _cancellationToken
            );
    }

    [Fact]
    public async Task The_action_is_returned_with_the_census_journey()
    {
        // Arrange
        var action = AnActionResponse().WithActionName("SchoolCensus2026_Autumn").Build();
        MockGetActionResponse(action);
        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(_matQuery, _cancellationToken);

        // Assert
        result.Value.Action.ShouldBe(action);
    }

    [Fact]
    public async Task An_unknown_action_fails_without_fetching_statuses_or_content()
    {
        // Arrange
        _collectApiClient
            .GetAction(
                _matQuery.ActionId,
                _matQuery.Id,
                _matQuery.EmailAddress,
                Arg.Any<IReadOnlyList<Organisation>>(),
                _cancellationToken
            )
            .Returns(
                Result.Failure<GetActionResponse>(
                    Error.NotFound("Collect.ActionNotFound", "Action was not found")
                )
            );
        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(_matQuery, _cancellationToken);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.NotFound);
        await _collectApiClient
            .DidNotReceiveWithAnyArgs()
            .GetCensusStatuses(default!, default!, default!, default!, _cancellationToken);
        await _collectApiClient
            .DidNotReceiveWithAnyArgs()
            .GetCensusJourneyContent(
                default!,
                default,
                default!,
                default!,
                default!,
                _cancellationToken
            );
    }

    [Fact]
    public async Task Missing_guidance_content_fails_the_census_journey()
    {
        // Arrange
        _collectApiClient
            .GetCensusJourneyContent(
                _matQuery.ActionId,
                Arg.Any<Uri?>(),
                _matQuery.Id,
                _matQuery.EmailAddress,
                Arg.Any<IReadOnlyList<Organisation>>(),
                _cancellationToken
            )
            .Returns(
                Result.Failure<GetCensusJourneyContentResponse>(
                    Error.NotFound("Collect.GuidanceNotFound", "No guidance content was found")
                )
            );
        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(_matQuery, _cancellationToken);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.NotFound);
    }

    private GetCensusJourneyHandler CreateHandler()
    {
        return new GetCensusJourneyHandler(_collectApiClient, _academiesApiClient);
    }

    private void MockGetAcademiesResponse(GetAcademyTrustResponse trust)
    {
        _academiesApiClient
            .GetTrustDetails(_matQuery.Organisation.Ukprn!, _cancellationToken)
            .Returns(Result.Success(trust));
    }

    private void MockCensusStatusesResponse(params GetCensusStatusesResponse[] statuses)
    {
        _collectApiClient
            .GetCensusStatuses(
                _matQuery.ActionId,
                _matQuery.Id,
                _matQuery.EmailAddress,
                Arg.Any<IReadOnlyList<Organisation>>(),
                _cancellationToken
            )
            .Returns(statuses.ToList());
    }

    private void MockGetActionResponse(GetActionResponse action)
    {
        _collectApiClient
            .GetAction(
                _matQuery.ActionId,
                _matQuery.Id,
                _matQuery.EmailAddress,
                Arg.Any<IReadOnlyList<Organisation>>(),
                _cancellationToken
            )
            .Returns(Result.Success(action));
    }

    private void MockGetCensusJourneyContentResponse(GetCensusJourneyContentResponse content)
    {
        _collectApiClient
            .GetCensusJourneyContent(
                _matQuery.ActionId,
                Arg.Any<Uri?>(),
                _matQuery.Id,
                _matQuery.EmailAddress,
                Arg.Any<IReadOnlyList<Organisation>>(),
                _cancellationToken
            )
            .Returns(Result.Success(content));
    }

    private static GetCensusJourneyQuery CreateMatQuery()
    {
        return new GetCensusJourneyQuery
        {
            ActionId = "test-action-id",
            Id = "test-user-id",
            EmailAddress = "test-user@example.com",
            Organisation = new Organisation
            {
                Id = "test-org-id",
                Name = "Test School",
                Ukprn = "1234567",
                Category = new Category { Id = "010", Name = "Multi Academy Trust" },
            },
        };
    }
}
