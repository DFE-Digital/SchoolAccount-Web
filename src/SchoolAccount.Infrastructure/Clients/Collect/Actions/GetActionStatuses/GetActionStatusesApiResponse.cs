using System.Diagnostics.CodeAnalysis;
using static System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes;

namespace SchoolAccount.Infrastructure.Clients.Collect.Actions.GetActionStatuses;

public class GetActionStatusesApiResponse
{
    public string ActionId { get; init; }

    public IReadOnlyList<OrganisationStatusApiResponse> Statuses { get; init; } = [];
}

[DynamicallyAccessedMembers(AllProperties | AllConstructors)]
public class OrganisationStatusApiResponse
{
    public string OrganisationId { get; init; }
    public string Status { get; init; }
    public int? Errors { get; init; }
    public int? Queries { get; init; }
    public DateTime? UpdatedAt { get; init; }
}
