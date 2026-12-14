using NSubstitute;
using SchoolAccount.Application.Abstractions.Clients;
using SchoolAccount.Application.Features.Collect.Actions.GetAction;
using SchoolAccount.SharedKernel;
using SchoolAccount.SharedKernel.Authentication;
using SchoolAccount.TestCommon.Builders.Features.Collect.Actions.GetAction;
using Shouldly;

namespace SchoolAccount.Application.UnitTests.Features.Collect.Actions.GetAction;

public class GetActionHandlerTests
{
    private readonly CancellationToken _cancellationToken = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Query_values_are_passed_to_the_client()
    {
        // Arrange
        var query = CreateQuery();
        var response = GetActionResponseBuilder.AnActionResponse().Build();
        var collectApiClient = ClientReturning(query, response);
        var handler = new GetActionHandler(collectApiClient);

        // Act
        await handler.Handle(query, _cancellationToken);

        // Assert
        await collectApiClient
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
    public async Task The_clients_action_is_returned_as_a_success()
    {
        // Arrange
        var query = CreateQuery();
        var response = GetActionResponseBuilder.AnActionResponse().Build();
        var handler = new GetActionHandler(ClientReturning(query, response));

        // Act
        var result = await handler.Handle(query, _cancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(response);
    }

    [Fact]
    public async Task A_failure_from_the_client_is_returned_as_a_failure()
    {
        // Arrange
        var query = CreateQuery();
        var error = Error.NotFound("Action.NotFound", "The action could not be found.");
        var handler = new GetActionHandler(
            ClientReturning(query, Result.Failure<GetActionResponse>(error))
        );

        // Act
        var result = await handler.Handle(query, _cancellationToken);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(error);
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

    private ICollectApiClient ClientReturning(
        GetActionQuery query,
        Result<GetActionResponse> response
    )
    {
        var collectApiClient = Substitute.For<ICollectApiClient>();
        collectApiClient
            .GetAction(
                query.ActionId,
                query.Id,
                query.EmailAddress,
                query.Organisations,
                _cancellationToken
            )
            .Returns(response);

        return collectApiClient;
    }
}
