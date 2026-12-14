using SchoolAccount.Application.Features.Collect.CensusStatuses;
using Shouldly;
using static SchoolAccount.Application.Features.Collect.GetCensusJourney.GetCensusJourneyMapper;
using static SchoolAccount.TestCommon.Builders.Features.Collect.Actions.GetAction.GetActionResponseBuilder;
using static SchoolAccount.TestCommon.Builders.Features.Collect.CensusStatuses.CensusStatusesResponseBuilder;
using static SchoolAccount.TestCommon.Builders.Features.Collect.GetCensusJourney.Responses.GetCensusJourneyContentResponseBuilder;

namespace SchoolAccount.Application.UnitTests.Features.Collect.GetCensusJourney;

public class GetCensusJourneyMapperTests
{
    [Fact]
    public void The_content_statuses_and_action_are_mapped_onto_the_response()
    {
        // Arrange
        var content = ACensusJourneyContentResponse().Build();
        var statuses = new List<GetCensusStatusesResponse> { ACensusStatusResponse().Build() };
        var action = AnActionResponse().Build();

        // Act
        var censusJourneyResponse = CreateGetCensusJourneyResponse(content, statuses, action);

        // Assert
        censusJourneyResponse.Content.ShouldBe(content);
        censusJourneyResponse.SchoolStatuses.ShouldBe(statuses);
        censusJourneyResponse.Action.ShouldBe(action);
    }
}
