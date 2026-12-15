using NSubstitute;
using SchoolAccount.Application.Abstractions.Clients.Collect;
using SchoolAccount.Application.Abstractions.Clients.Guidance;
using SchoolAccount.Application.Features.Actions.GetAction;
using SchoolAccount.Application.Organisations;
using SchoolAccount.SharedKernel;
using SchoolAccount.SharedKernel.Authentication;
using Shouldly;
using static SchoolAccount.SharedKernel.Authentication.Organisation;
using static SchoolAccount.TestCommon.Builders.Abstractions.Clients.Collect.CollectActionBuilder;
using static SchoolAccount.TestCommon.Builders.Abstractions.Clients.Collect.GetActionStatusesResponseBuilder;

namespace SchoolAccount.Application.UnitTests.Features.Actions.GetAction;

public class GetActionHandlerTests
{
    private static readonly Uri _guidanceUrl = new("https://example.com/guidance.json");

    private static readonly Organisation _school = new()
    {
        Id = "test-school-id",
        Name = "Test School",
        Category = new Category { Id = EstablishmentCategoryId, Name = "Establishment" },
    };

    private readonly CancellationToken _cancellationToken = TestContext.Current.CancellationToken;
    private readonly ICollectApiClient _collectClient = Substitute.For<ICollectApiClient>();
    private readonly IGuidanceClient _guidanceClient = Substitute.For<IGuidanceClient>();
    private readonly IOrganisationResolver _organisationResolver =
        Substitute.For<IOrganisationResolver>();

    [Fact]
    public async Task Query_values_are_passed_to_the_collect_client()
    {
        // Arrange
        OrganisationsResolveTo(_school);
        var query = CreateQuery(_school);
        CollectClientReturns(AnActionWithGuidanceUrl());
        GuidanceClientReturns(CreateGuidance());
        StatusesReturn();

        // Act
        await CreateHandler().Handle(query, _cancellationToken);

        // Assert
        await _collectClient
            .Received(1)
            .GetAction(
                query.ActionId,
                query.Id,
                query.EmailAddress,
                Arg.Is<IReadOnlyList<Organisation>>(organisations =>
                    organisations.Single() == _school
                ),
                _cancellationToken
            );
    }

    [Fact]
    public async Task Guidance_is_fetched_from_the_actions_guidance_url()
    {
        // Arrange
        OrganisationsResolveTo(_school);
        CollectClientReturns(AnActionWithGuidanceUrl());
        GuidanceClientReturns(CreateGuidance());
        StatusesReturn();

        // Act
        await CreateHandler().Handle(CreateQuery(_school), _cancellationToken);

        // Assert
        await _guidanceClient.Received(1).GetGuidance(_guidanceUrl, _cancellationToken);
    }

    [Fact]
    public async Task Statuses_are_fetched_for_the_action_and_its_organisations()
    {
        // Arrange
        OrganisationsResolveTo(_school);
        var query = CreateQuery(_school);
        CollectClientReturns(AnActionWithGuidanceUrl());
        GuidanceClientReturns(CreateGuidance());
        StatusesReturn();

        // Act
        await CreateHandler().Handle(query, _cancellationToken);

        // Assert
        await _collectClient
            .Received(1)
            .GetActionStatuses(
                query.ActionId,
                query.Id,
                query.EmailAddress,
                Arg.Is<IReadOnlyList<Organisation>>(organisations =>
                    organisations.Single() == _school
                ),
                _cancellationToken
            );
    }

    [Fact]
    public async Task The_resolved_organisations_are_used_for_the_action_and_its_statuses()
    {
        // Arrange
        var firstAcademy = _school with { Id = "first-academy-id" };
        var secondAcademy = _school with { Id = "second-academy-id" };
        var query = CreateQuery(_school);
        OrganisationsResolveTo(firstAcademy, secondAcademy);
        CollectClientReturns(AnActionWithGuidanceUrl());
        GuidanceClientReturns(CreateGuidance());
        StatusesReturn();

        // Act
        await CreateHandler().Handle(query, _cancellationToken);

        // Assert
        await _organisationResolver.Received(1).GetOrganisations(_school, _cancellationToken);
        await _collectClient
            .Received(1)
            .GetAction(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Is<IReadOnlyList<Organisation>>(organisations =>
                    organisations.SequenceEqual(new[] { firstAcademy, secondAcademy })
                ),
                _cancellationToken
            );
        await _collectClient
            .Received(1)
            .GetActionStatuses(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Is<IReadOnlyList<Organisation>>(organisations =>
                    organisations.SequenceEqual(new[] { firstAcademy, secondAcademy })
                ),
                _cancellationToken
            );
    }

    [Fact]
    public async Task The_action_is_returned_with_its_guidance_and_statuses()
    {
        // Arrange
        OrganisationsResolveTo(_school);
        var openDate = new DateTimeOffset(2026, 10, 1, 9, 0, 0, TimeSpan.FromHours(1));
        var action = ACollectAction()
            .WithActionName("Autumn school census")
            .WithGuidanceUrl(_guidanceUrl)
            .WithCurrentState(ActionState.Familiarisation)
            .WithInterested(false)
            .WithPhase("Open", openDate)
            .Build();
        var guidance = CreateGuidance();
        var status = AnActionStatusesResponse().Build();
        CollectClientReturns(action);
        GuidanceClientReturns(guidance);
        StatusesReturn(status);

        // Act
        var result = await CreateHandler().Handle(CreateQuery(_school), _cancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldSatisfyAllConditions(
            value => value.ActionName.ShouldBe("Autumn school census"),
            value => value.GuidanceUrl.ShouldBe(_guidanceUrl),
            value => value.CurrentState.ShouldBe(ActionState.Familiarisation),
            value => value.Interested.ShouldBeFalse(),
            value => value.Timeline.ShouldHaveSingleItem().Key.ShouldBe("Open"),
            value => value.Timeline.ShouldHaveSingleItem().DateFrom.ShouldBe(openDate),
            value => value.Guidance.ShouldBe(guidance),
            value => value.Statuses.ShouldBe([status])
        );
    }

    [Fact]
    public async Task A_failure_from_the_collect_client_is_returned_without_fetching_more()
    {
        // Arrange
        OrganisationsResolveTo(_school);
        var error = Error.NotFound("Action.NotFound", "The action could not be found.");
        CollectClientReturns(Result.Failure<CollectAction>(error));

        // Act
        var result = await CreateHandler().Handle(CreateQuery(_school), _cancellationToken);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(error);
        await _guidanceClient
            .DidNotReceive()
            .GetGuidance(Arg.Any<Uri>(), Arg.Any<CancellationToken>());
        await _collectClient
            .DidNotReceive()
            .GetActionStatuses(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<IReadOnlyList<Organisation>>(),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task An_action_without_a_guidance_url_is_returned_as_a_problem()
    {
        // Arrange
        OrganisationsResolveTo(_school);
        var query = CreateQuery(_school);
        CollectClientReturns(ACollectAction().WithGuidanceUrl(null).Build());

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
        OrganisationsResolveTo(_school);
        var query = CreateQuery(_school);
        CollectClientReturns(AnActionWithGuidanceUrl());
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

    [Fact]
    public async Task A_statuses_failure_is_returned_as_a_failure()
    {
        // Arrange
        OrganisationsResolveTo(_school);
        var error = Error.Failure("Statuses.Failed", "The statuses could not be fetched");
        CollectClientReturns(AnActionWithGuidanceUrl());
        GuidanceClientReturns(CreateGuidance());
        StatusesReturn(Result.Failure<List<GetActionStatusesResponse>>(error));

        // Act
        var result = await CreateHandler().Handle(CreateQuery(_school), _cancellationToken);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(error);
    }

    private static GetActionQuery CreateQuery(Organisation organisation)
    {
        return new GetActionQuery
        {
            ActionId = "test-action-id",
            Id = "test-user-id",
            EmailAddress = "test-user@example.com",
            Organisation = organisation,
        };
    }

    private static CollectAction AnActionWithGuidanceUrl()
    {
        return ACollectAction().WithGuidanceUrl(_guidanceUrl).Build();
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
        return new GetActionHandler(_collectClient, _guidanceClient, _organisationResolver);
    }

    private void CollectClientReturns(Result<CollectAction> response)
    {
        _collectClient
            .GetAction(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<IReadOnlyList<Organisation>>(),
                _cancellationToken
            )
            .Returns(response);
    }

    private void GuidanceClientReturns(Result<GuidanceContent> guidance)
    {
        _guidanceClient.GetGuidance(_guidanceUrl, _cancellationToken).Returns(guidance);
    }

    private void StatusesReturn(params GetActionStatusesResponse[] statuses)
    {
        StatusesReturn(Result.Success(statuses.ToList()));
    }

    private void StatusesReturn(Result<List<GetActionStatusesResponse>> statuses)
    {
        _collectClient
            .GetActionStatuses(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<IReadOnlyList<Organisation>>(),
                _cancellationToken
            )
            .Returns(statuses);
    }

    private void OrganisationsResolveTo(params Organisation[] organisations)
    {
        _organisationResolver
            .GetOrganisations(Arg.Any<Organisation>(), _cancellationToken)
            .Returns(organisations);
    }
}
