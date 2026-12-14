using SchoolAccount.Application.Features.Collect.Actions.GetAction;
using SchoolAccount.SharedKernel.Authentication;

namespace SchoolAccount.Infrastructure.Clients.Collect.Actions.GetAction;

public static class GetActionMapper
{
    public static GetActionApiRequest ToApiRequest(
        string id,
        string emailAddress,
        IReadOnlyList<Organisation> organisations
    )
    {
        return new GetActionApiRequest
        {
            Id = id,
            Email = emailAddress,
            Organisations = organisations,
        };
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
                    DateFrom = phase.DateFrom,
                })
                .ToList(),
            GuidanceUrl = response.GuidanceUrl,
            CurrentState = response.CurrentState,
            Interested = response.Interested,
        };
    }
}
