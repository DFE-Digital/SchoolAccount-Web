using SchoolAccount.Application.Features.Collect.Actions.GetAction;
using SchoolAccount.Application.Features.Collect.CensusStatuses;
using SchoolAccount.Application.Features.Collect.GetCensusJourney.Responses;

namespace SchoolAccount.Application.Features.Collect.GetCensusJourney;

public static class GetCensusJourneyMapper
{
    public static GetCensusJourneyResponse CreateGetCensusJourneyResponse(
        GetCensusJourneyContentResponse censusJourneyContentResult,
        List<GetCensusStatusesResponse> censusStatusesResult,
        GetActionResponse action
    )
    {
        return new GetCensusJourneyResponse
        {
            Content = censusJourneyContentResult,
            SchoolStatuses = censusStatusesResult,
            Action = action,
        };
    }
}
