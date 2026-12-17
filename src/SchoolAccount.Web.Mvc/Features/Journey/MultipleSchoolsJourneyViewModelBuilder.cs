using SchoolAccount.Application.Features.Actions.GetAction;
using SchoolAccount.SharedKernel.Authentication;
using SchoolAccount.Web.Mvc.Features.Shared.MultipleSchoolsStatusTable;
using SchoolAccount.Web.Mvc.Features.Shared.SchoolStatuses;

namespace SchoolAccount.Web.Mvc.Features.Journey;

public class MultipleSchoolsJourneyViewModelBuilder(TimeProvider timeProvider)
{
    private readonly JourneyContentViewModelBuilder _contentBuilder = new(timeProvider);
    private readonly SchoolStatusBuilder _schoolStatusBuilder = new(timeProvider);

    public MultipleSchoolsJourneyViewModel Build(
        GetActionResponse action,
        Organisation organisation,
        bool isCensusClosed,
        string guidanceStyle
    )
    {
        return new MultipleSchoolsJourneyViewModel
        {
            Content = _contentBuilder.Build(
                action.Guidance,
                organisation,
                isCensusClosed,
                guidanceStyle
            ),
            StatusTable = new MultipleSchoolsStatusTableViewModel
            {
                OrganisationName = organisation.Name,
                Schools = _schoolStatusBuilder.Build(action.Statuses, isCensusClosed),
            },
        };
    }
}
