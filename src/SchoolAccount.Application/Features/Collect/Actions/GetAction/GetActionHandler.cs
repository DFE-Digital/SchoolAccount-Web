using SchoolAccount.Application.Abstractions.Clients;
using SchoolAccount.Application.Abstractions.Messaging;
using SchoolAccount.SharedKernel;

namespace SchoolAccount.Application.Features.Collect.Actions.GetAction;

public class GetActionHandler(ICollectApiClient collectApiClient, IGuidanceClient guidanceClient)
    : IQueryHandler<GetActionQuery, GetActionResponse>
{
    public async Task<Result<GetActionResponse>> Handle(
        GetActionQuery query,
        CancellationToken cancellationToken
    )
    {
        var actionResult = await collectApiClient.GetAction(
            query.ActionId,
            query.Id,
            query.EmailAddress,
            query.Organisations,
            cancellationToken
        );

        if (actionResult.IsFailure)
        {
            return actionResult;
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

        return action with
        {
            Guidance = guidanceResult.Value,
        };
    }
}
