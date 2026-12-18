using SchoolAccount.Web.Mvc.Features.Shared.SchoolStatuses;

namespace SchoolAccount.Web.Mvc.Features.Shared.MultipleSchoolsStatusTable;

public class MultipleSchoolsStatusTableViewModel
{
    public string OrganisationName { get; init; }

    public IReadOnlyList<SchoolStatus> Schools { get; init; } = [];

    public string Title => "Schools in your trust";

    public bool AllStatusesUnavailable =>
        Schools.Any() && Schools.All(school => school.IsUnavailable);
}
