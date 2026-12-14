using NSubstitute;
using SchoolAccount.Application.Abstractions.Clients;
using SchoolAccount.Application.Features.Collect.Actions.GetAction;
using SchoolAccount.Application.Features.Collect.Guidance;
using SchoolAccount.SharedKernel;
using SchoolAccount.SharedKernel.Authentication;
using SchoolAccount.TestCommon.Builders.Features.Collect.Actions.GetAction;
using Shouldly;

namespace SchoolAccount.Application.UnitTests.Features.Collect.Actions.GetAction;

public class GetActionHandlerTests
{
    private static readonly Uri _guidanceUrl = new("https://example.com/guidance.json");

    private readonly CancellationToken _cancellationToken = TestContext.Current.CancellationToken;
    private readonly ICollectApiClient _collectApiClient = Substitute.For<ICollectApiClient>();
    private readonly IGuidanceClient _guidanceClient = Substitute.For<IGuidanceClient>();

    [Fact]
    public async Task Query_values_are_passed_to_the_collect_client()
    {
        // Arrange
        var query = CreateQuery();
        CollectClientReturns(query, AnActionWithGuidanceUrl());
        GuidanceClientReturns(CreateGuidance());

        // Act
        await CreateHandler().Handle(query, _cancellationToken);

        // Assert
        await _collectApiClient
            .Received(1)
            .GetAction(
                query.ActionId,
                query.Id,
                query.EmailAddress,
                query.Organisations,
                _cancellationToken
            );
    }

    [Fact]
    public async Task Guidance_is_fetched_from_the_actions_guidance_url()
    {
        // Arrange
        var query = CreateQuery();
        CollectClientReturns(query, AnActionWithGuidanceUrl());
        GuidanceClientReturns(CreateGuidance());

        // Act
        await CreateHandler().Handle(query, _cancellationToken);

        // Assert
        await _guidanceClient.Received(1).GetGuidance(_guidanceUrl, _cancellationToken);
    }

    [Fact]
    public async Task The_action_is_returned_with_its_guidance()
    {
        // Arrange
        var query = CreateQuery();
        var action = AnActionWithGuidanceUrl();
        var guidance = CreateGuidance();
        CollectClientReturns(query, action);
        GuidanceClientReturns(guidance);

        // Act
        var result = await CreateHandler().Handle(query, _cancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(action with { Guidance = guidance });
    }

    [Fact]
    public async Task A_failure_from_the_collect_client_is_returned_without_fetching_guidance()
    {
        // Arrange
        var query = CreateQuery();
        var error = Error.NotFound("Action.NotFound", "The action could not be found.");
        CollectClientReturns(query, Result.Failure<GetActionResponse>(error));

        // Act
        var result = await CreateHandler().Handle(query, _cancellationToken);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(error);
        await _guidanceClient
            .DidNotReceive()
            .GetGuidance(Arg.Any<Uri>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task An_action_without_a_guidance_url_is_returned_as_a_problem()
    {
        // Arrange
        var query = CreateQuery();
        var action = GetActionResponseBuilder.AnActionResponse().WithGuidanceUrl(null).Build();
        CollectClientReturns(query, action);

        // Act
        var result = await CreateHandler().Handle(query, _cancellationToken);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldSatisfyAllConditions(
            error => error.Type.ShouldBe(ErrorType.Problem),
            error => error.Code.ShouldBe("Action.GuidanceUrlMissing"),
            error => error.Description.ShouldContain(query.ActionId)
        );
        await _guidanceClient
            .DidNotReceive()
            .GetGuidance(Arg.Any<Uri>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_guidance_failure_is_returned_against_the_action()
    {
        // Arrange
        var query = CreateQuery();
        CollectClientReturns(query, AnActionWithGuidanceUrl());
        GuidanceClientReturns(
            Result.Failure<GuidanceContent>(
                Error.NotFound("Guidance.NotFound", "No guidance content was found")
            )
        );

        // Act
        var result = await CreateHandler().Handle(query, _cancellationToken);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldSatisfyAllConditions(
            error => error.Type.ShouldBe(ErrorType.NotFound),
            error => error.Code.ShouldBe("Guidance.NotFound"),
            error => error.Description.ShouldContain(query.ActionId),
            error => error.Description.ShouldContain("No guidance content was found")
        );
    }

    private static GetActionQuery CreateQuery()
    {
        return new GetActionQuery
        {
            ActionId = "test-action-id",
            Id = "test-user-id",
            EmailAddress = "test-user@example.com",
            Organisations = [new Organisation { Id = "test-org-id", Name = "Test School" }],
        };
    }

    private static GetActionResponse AnActionWithGuidanceUrl()
    {
        return GetActionResponseBuilder.AnActionResponse().WithGuidanceUrl(_guidanceUrl).Build();
    }

    private static GuidanceContent CreateGuidance()
    {
        return new GuidanceContent
        {
            Title = "Autumn school census",
            Caption = "Complete your census return",
            Overview = "The school census collects pupil and school data.",
            SupportService = new GuidanceSupportService
            {
                Title = "Get help with the Autumn school census",
                Description = "Contact the Autumn school census team",
                Url = new Uri("https://support.example.com"),
            },
            CallToAction = new GuidanceCallToAction
            {
                Label = "Go to COLLECT",
                Url = new Uri("https://collect.example.com"),
            },
        };
    }

    private GetActionHandler CreateHandler()
    {
        return new GetActionHandler(_collectApiClient, _guidanceClient);
    }

    private void CollectClientReturns(GetActionQuery query, Result<GetActionResponse> response)
    {
        _collectApiClient
            .GetAction(
                query.ActionId,
                query.Id,
                query.EmailAddress,
                query.Organisations,
                _cancellationToken
            )
            .Returns(response);
    }

    private void GuidanceClientReturns(Result<GuidanceContent> guidance)
    {
        _guidanceClient.GetGuidance(_guidanceUrl, _cancellationToken).Returns(guidance);
    }
}
