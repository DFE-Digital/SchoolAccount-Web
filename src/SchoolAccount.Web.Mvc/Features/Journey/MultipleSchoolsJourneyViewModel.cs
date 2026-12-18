using SchoolAccount.Web.Mvc.Features.Shared.MultipleSchoolsStatusTable;

namespace SchoolAccount.Web.Mvc.Features.Journey;

public sealed class MultipleSchoolsJourneyViewModel
{
    public required JourneyContentViewModel Content { get; init; }

    public required MultipleSchoolsStatusTableViewModel StatusTable { get; init; }
}
