using SchoolAccount.Application.Features.Collect.Actions.GetActionStatuses;
using SchoolAccount.SharedKernel.Authentication;

namespace SchoolAccount.Infrastructure.Clients.Collect.Actions.GetActionStatuses;

public static class GetActionStatusesMapper
{
    // CollectAPI gives organisations without a LAEstab this status, and the action does not
    // apply to them
    public const string NotApplicableStatus = "Not_Applicable";

    public static GetActionStatusesApiRequest ToApiRequest(
        string id,
        string emailAddress,
        IReadOnlyList<Organisation> organisations
    )
    {
        return new GetActionStatusesApiRequest
        {
            Id = id,
            Email = emailAddress,
            Organisations = organisations,
        };
    }

    public static GetActionStatusesResponse ToResponse(
        OrganisationStatusApiResponse status,
        string actionId,
        IReadOnlyList<Organisation> organisations
    )
    {
        var organisation = organisations.FirstOrDefault(org => org.Id == status.OrganisationId);
        var interesting = status.Status != NotApplicableStatus;

        return new GetActionStatusesResponse
        {
            Id = status.OrganisationId,
            SchoolName = organisation?.Name ?? string.Empty,
            Interesting = interesting,
            Actions = interesting
                ?
                [
                    new GetActionStatusesResponseAction
                    {
                        Name = actionId,
                        Status = new GetActionStatusesResponseStatus { Name = status.Status },
                        Errors = status.Errors,
                        Queries = status.Queries,
                        UpdatedAt = status.UpdatedAt,
                    },
                ]
                : [],
        };
    }
}
