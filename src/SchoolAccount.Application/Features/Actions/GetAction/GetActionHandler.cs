using SchoolAccount.Application.Abstractions.Clients.Collect;
using SchoolAccount.Application.Abstractions.Clients.Guidance;
using SchoolAccount.Application.Abstractions.Messaging;
using SchoolAccount.Application.Organisations;
using SchoolAccount.SharedKernel;

namespace SchoolAccount.Application.Features.Actions.GetAction;

public class GetActionHandler(
    ICollectApiClient collectApiClient,
    IGuidanceClient guidanceClient,
    IOrganisationResolver organisationResolver
) : IQueryHandler<GetActionQuery, GetActionResponse>
{
    public async Task<Result<GetActionResponse>> Handle(
        GetActionQuery query,
        CancellationToken cancellationToken
    )
    {
        var organisations = await organisationResolver.GetOrganisations(
            query.Organisation,
            cancellationToken
        );

        var actionResult = await collectApiClient.GetAction(
            query.ActionId,
            query.Id,
            query.EmailAddress,
            organisations,
            cancellationToken
        );

        if (actionResult.IsFailure)
        {
            return Result.Failure<GetActionResponse>(actionResult.Error);
        }

        var action = actionResult.Value;

        if (action.GuidanceUrl is null)
        {
            return Result.Failure<GetActionResponse>(
                Error.Problem(
                    "Action.GuidanceUrlMissing",
                    $"No guidance URL was returned for action {query.ActionId}"
                )
            );
        }

        var guidanceResult = await guidanceClient.GetGuidance(
            action.GuidanceUrl,
            cancellationToken
        );

        if (guidanceResult.IsFailure)
        {
            var guidanceError = guidanceResult.Error;

            return Result.Failure<GetActionResponse>(
                new Error(
                    guidanceError.Code,
                    $"No guidance was loaded for action {query.ActionId}. {guidanceError.Description}",
                    guidanceError.Type
                )
            );
        }

        var statusesResult = await collectApiClient.GetActionStatuses(
            query.ActionId,
            query.Id,
            query.EmailAddress,
            organisations,
            cancellationToken
        );

        if (statusesResult.IsFailure)
        {
            return Result.Failure<GetActionResponse>(statusesResult.Error);
        }

        return ToResponse(action, guidanceResult.Value, statusesResult.Value);
    }

    private static GetActionResponse ToResponse(
        CollectAction action,
        GuidanceContent guidance,
        IReadOnlyList<GetActionStatusesResponse> statuses
    )
    {
        return new GetActionResponse
        {
            ActionName = action.ActionName,
            Timeline = action
                .Timeline.Select(phase => new GetActionResponsePhase
                {
                    Key = phase.Key,
                    DateFrom = phase.DateFrom,
                })
                .ToList(),
            GuidanceUrl = action.GuidanceUrl,
            CurrentState = action.CurrentState,
            Interested = action.Interested,
            Guidance = guidance,
            Statuses = statuses,
        };
    }
}
