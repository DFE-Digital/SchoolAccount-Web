using SchoolAccount.Application.Features.Actions.GetAction;
using SchoolAccount.SharedKernel.Authentication;
using SchoolAccount.Web.Mvc.Features.Shared.SchoolStatuses;

namespace SchoolAccount.Web.Mvc.Features.Journey;

public class SingleSchoolJourneyViewModelBuilder(TimeProvider timeProvider)
{
    private readonly JourneyContentViewModelBuilder _contentBuilder = new(timeProvider);
    private readonly SchoolStatusBuilder _schoolStatusBuilder = new(timeProvider);

    public SingleSchoolJourneyViewModel Build(
        GetActionResponse action,
        Organisation organisation,
        bool isCensusClosed,
        string guidanceStyle
    )
    {
        var guidance = action.Guidance;

        var organisationStatuses = action
            .Statuses.Where(status => status.Id == organisation.Id)
            .ToList();

        var schoolStatus = _schoolStatusBuilder
            .Build(organisationStatuses, isCensusClosed)
            .FirstOrDefault()
            ?? SchoolStatus.Unavailable(organisation.Name);

        return new SingleSchoolJourneyViewModel
        {
            Content = _contentBuilder.Build(guidance, organisation, isCensusClosed, guidanceStyle),
            SchoolStatus = schoolStatus,
            CallToAction = new CallToAction
            {
                Label = guidance.CallToAction.Label,
                Url = guidance.CallToAction.Url,
            },
        };
    }
}
