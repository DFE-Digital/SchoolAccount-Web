using SchoolAccount.Application.Abstractions.Clients;
using SchoolAccount.Application.Abstractions.Messaging;
using SchoolAccount.SharedKernel;

namespace SchoolAccount.Application.Features.Collect.Actions.GetAction;

public class GetActionHandler(ICollectApiClient collectApiClient)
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

        return actionResult;
    }
}
