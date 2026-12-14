using SchoolAccount.Application.Features.Collect.CensusStatuses;
using SchoolAccount.SharedKernel.Authentication;

namespace SchoolAccount.Infrastructure.Clients.Collect.CensusStatuses;

public static class CensusStatusMapper
{
    // CollectAPI gives organisations without a LAEstab this status, and the action does not
    // apply to them
    public const string NotApplicableStatus = "Not_Applicable";

    public static GetCensusStatusesApiRequest ToApiRequest(
        string id,
        string emailAddress,
        IReadOnlyList<Organisation> organisations
    )
    {
        return new GetCensusStatusesApiRequest
        {
            Id = id,
            Email = emailAddress,
            Organisations = organisations,
        };
    }

    public static GetCensusStatusesResponse ToResponse(
        OrganisationStatusApiResponse status,
        string actionId,
        IReadOnlyList<Organisation> organisations
    )
    {
        var organisation = organisations.FirstOrDefault(org => org.Id == status.OrganisationId);
        var interesting = status.Status != NotApplicableStatus;

        return new GetCensusStatusesResponse
        {
            Id = status.OrganisationId,
            SchoolName = organisation?.Name ?? string.Empty,
            Interesting = interesting,
            Actions = interesting
                ?
                [
                    new CensusAction
                    {
                        Name = actionId,
                        Status = new CensusStatus { Name = status.Status },
                        Errors = status.Errors,
                        Queries = status.Queries,
                        UpdatedAt = status.UpdatedAt,
                    },
                ]
                : [],
        };
    }
}
