using SchoolAccount.Infrastructure.Clients.Collect.Actions.GetAction;
using SchoolAccount.SharedKernel;
using SchoolAccount.SharedKernel.Authentication;
using Shouldly;

namespace SchoolAccount.Infrastructure.UnitTests.Clients.Collect.Actions.GetAction;

public class GetActionMapperTests
{
    [Fact]
    public void An_action_is_mapped_to_a_response()
    {
        // Arrange
        var guidanceUrl = new Uri("https://example.com/guidance");
        var apiResponse = new GetActionApiResponse
        {
            ActionName = "Autumn School Census",
            Timeline = [],
            GuidanceUrl = guidanceUrl,
            CurrentState = ActionState.Closed,
            Interested = true,
        };

        // Act
        var response = GetActionMapper.ToResponse(apiResponse);

        // Assert
        response.ShouldSatisfyAllConditions(
            action => action.ActionName.ShouldBe("Autumn School Census"),
            action => action.GuidanceUrl.ShouldBe(guidanceUrl),
            action => action.CurrentState.ShouldBe(ActionState.Closed),
            action => action.Interested.ShouldBeTrue()
        );
    }

    [Fact]
    public void Every_phase_in_the_timeline_is_mapped_in_order()
    {
        // Arrange
        var septemberFirst2026 = new DateTimeOffset(2026, 9, 1, 9, 0, 0, TimeSpan.Zero);
        var octoberFirst2026 = new DateTimeOffset(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);
        var apiResponse = new GetActionApiResponse
        {
            ActionName = "Autumn School Census",
            Timeline =
            [
                new() { Key = "Open", DateFrom = septemberFirst2026 },
                new() { Key = "Due", DateFrom = octoberFirst2026 },
            ],
        };

        // Act
        var response = GetActionMapper.ToResponse(apiResponse);

        // Assert
        response.ShouldSatisfyAllConditions(
            action => action.Timeline.Count.ShouldBe(2),
            action => action.Timeline[0].Key.ShouldBe("Open"),
            action => action.Timeline[0].DateFrom.ShouldBe(septemberFirst2026),
            action => action.Timeline[1].Key.ShouldBe("Due"),
            action => action.Timeline[1].DateFrom.ShouldBe(octoberFirst2026)
        );
    }

    [Fact]
    public void The_user_is_mapped_to_an_api_request()
    {
        // Arrange
        var organisations = new List<Organisation>
        {
            new() { Id = "org-id", Name = "Test School" },
        };

        // Act
        var request = GetActionMapper.ToApiRequest(
            "test-user-id",
            "test-user@example.com",
            organisations
        );

        // Assert
        request.ShouldSatisfyAllConditions(
            r => r.Id.ShouldBe("test-user-id"),
            r => r.Email.ShouldBe("test-user@example.com"),
            r => r.Organisations.ShouldBe(organisations)
        );
    }

    [Fact]
    public void An_action_with_an_empty_timeline_is_mapped_with_no_phases()
    {
        // Arrange
        var apiResponse = new GetActionApiResponse
        {
            ActionName = "Autumn School Census",
            Timeline = [],
        };

        // Act
        var response = GetActionMapper.ToResponse(apiResponse);

        // Assert
        response.Timeline.ShouldBeEmpty();
    }

    [Fact]
    public void An_action_without_guidance_is_mapped_with_no_guidance_url()
    {
        // Arrange
        var apiResponse = new GetActionApiResponse
        {
            ActionName = "Autumn School Census",
            Timeline = [],
            GuidanceUrl = null,
        };

        // Act
        var response = GetActionMapper.ToResponse(apiResponse);

        // Assert
        response.GuidanceUrl.ShouldBeNull();
    }
}
