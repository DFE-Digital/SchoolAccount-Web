using SchoolAccount.Infrastructure.Clients.Collect.Actions.GetAction;
using SchoolAccount.SharedKernel;
using Shouldly;

namespace SchoolAccount.Infrastructure.UnitTests.Clients.Collect.Actions.GetAction;

public class GetActionMapperTests
{
    [Fact]
    public void An_action_id_is_mapped_to_an_api_request()
    {
        // Arrange & Act
        var request = GetActionMapper.ToApiRequest("test-action-id");

        // Assert
        request.ActionId.ShouldBe("test-action-id");
    }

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
            CurrentState = PhaseState.Open,
        };

        // Act
        var response = GetActionMapper.ToResponse(apiResponse);

        // Assert
        response.ShouldSatisfyAllConditions(
            action => action.ActionName.ShouldBe("Autumn School Census"),
            action => action.GuidanceUrl.ShouldBe(guidanceUrl),
            action => action.CurrentState.ShouldBe(PhaseState.Open)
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
                new()
                {
                    Key = "familiarisation",
                    State = PhaseState.Close,
                    DateFrom = septemberFirst2026,
                },
                new()
                {
                    Key = "collection",
                    State = PhaseState.Open,
                    DateFrom = octoberFirst2026,
                },
            ],
            CurrentState = PhaseState.Open,
        };

        // Act
        var response = GetActionMapper.ToResponse(apiResponse);

        // Assert
        response.ShouldSatisfyAllConditions(
            action => action.Timeline.Count.ShouldBe(2),
            action => action.Timeline[0].Key.ShouldBe("familiarisation"),
            action => action.Timeline[0].State.ShouldBe(PhaseState.Close),
            action => action.Timeline[0].DateFrom.ShouldBe(septemberFirst2026),
            action => action.Timeline[1].Key.ShouldBe("collection"),
            action => action.Timeline[1].State.ShouldBe(PhaseState.Open),
            action => action.Timeline[1].DateFrom.ShouldBe(octoberFirst2026)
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
