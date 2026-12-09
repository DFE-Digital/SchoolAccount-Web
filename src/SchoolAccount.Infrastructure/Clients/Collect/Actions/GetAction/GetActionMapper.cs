using SchoolAccount.Application.Features.Collect.Actions.GetAction;

namespace SchoolAccount.Infrastructure.Clients.Collect.Actions.GetAction;

public static class GetActionMapper
{
    public static GetActionApiRequest ToApiRequest(string actionId)
    {
        return new GetActionApiRequest { ActionId = actionId };
    }

    public static GetActionResponse ToResponse(GetActionApiResponse response)
    {
        return new GetActionResponse
        {
            ActionName = response.ActionName,
            Timeline = response
                .Timeline.Select(phase => new GetActionResponsePhase
                {
                    Key = phase.Key,
                    State = phase.State,
                    DateFrom = phase.DateFrom,
                })
                .ToList(),
            GuidanceUrl = response.GuidanceUrl,
            CurrentState = response.CurrentState,
        };
    }
}
