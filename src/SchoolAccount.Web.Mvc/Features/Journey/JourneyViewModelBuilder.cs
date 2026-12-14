using SchoolAccount.Application.Features.Collect.Actions.GetAction;
using SchoolAccount.Application.Features.Collect.Actions.GetActionStatuses;
using SchoolAccount.SharedKernel.Authentication;
using SchoolAccount.Web.Mvc.Features.Shared.MultipleSchoolsStatusTable;
using SchoolAccount.Web.Mvc.Features.Shared.StepByStep;
using SchoolAccount.Web.Mvc.Helpers;
using static SchoolAccount.Web.Mvc.Features.Shared.MultipleSchoolsStatusTable.MultipleSchoolsStatusTableViewModel;

namespace SchoolAccount.Web.Mvc.Features.Journey;

public class JourneyViewModelBuilder(TimeProvider timeProvider)
{
    private readonly DateFormatter _dateFormatter = new(timeProvider);
    private readonly StatusFormatter _statusFormatter = new();
    private const int _oneDayLag = 1;

    public JourneyViewModel Build(
        string? user,
        GetActionResponse action,
        Organisation organisation,
        bool isCensusClosed
    )
    {
        var guidance = action.Guidance
            ?? throw new InvalidOperationException("The action was returned without its guidance");

        return new JourneyViewModel
        {
            Organisation = organisation,
            Title = guidance.Title,
            Caption = guidance.Caption,
            Overview = guidance.Overview,
            Status = _statusFormatter.FormatStatus(
                GetOrganisationStatus(action.Statuses, organisation)
            ),
            ImportantDates = guidance
                .ImportantDates.OrderBy(date => date.Date)
                .Select(date => new ImportantDate
                {
                    Label = date.Label,
                    FormattedDate = _dateFormatter.ToDayMonthNameAndYear(date.Date),
                })
                .ToList(),
            UnderstandStatuses = guidance
                .UnderstandStatuses.Select(understandStatus => new UnderstandStatus
                {
                    Name = understandStatus.Name,
                    Description = understandStatus.Description,
                })
                .ToList(),
            SupportService = new SupportService
            {
                Title = guidance.SupportService.Title,
                Description = guidance.SupportService.Description,
                Url = guidance.SupportService.Url,
            },
            CallToAction = new CallToAction
            {
                Label = guidance.CallToAction.Label,
                Url = guidance.CallToAction.Url,
            },
            Steps = StepByStepViewModelCollection
                .Create("Journey:StepByStep")
                .AddSteps(guidance.Steps),
            MatSchoolsStatuses = !organisation.IsEstablishment
                ? new MultipleSchoolsStatusTableViewModel
                {
                    OrganisationName = organisation.Name,
                    SchoolStatuses = action
                        .Statuses.SelectMany(a =>
                            a.Actions.Select(x => new SchoolStatus
                            {
                                Name = a.SchoolName,
                                Status = _statusFormatter.FormatStatus(x.Status.Name),
                                Errors = x.Errors,
                                Queries = x.Queries,
                                UpdatedAt = x.UpdatedAt is null
                                    ? string.Empty
                                    : CalculateLastUpdated(x.UpdatedAt.Value, isCensusClosed),
                            })
                        )
                        .ToList(),
                }
                : null,
            IsCensusClosed = isCensusClosed,
        };
    }

    // A single school sends only itself to the statuses endpoint, so its status is its own entry
    private static string GetOrganisationStatus(
        IReadOnlyList<GetActionStatusesResponse> statuses,
        Organisation organisation
    )
    {
        var organisationStatus = statuses
            .Where(status => status.Id == organisation.Id)
            .SelectMany(status => status.Actions)
            .FirstOrDefault();

        return organisationStatus?.Status.Name ?? StatusFormatter.CollectUnavailableStatus;
    }

    private string CalculateLastUpdated(DateTime updatedAt, bool isCensusClosed)
    {
        return isCensusClosed
            ? _dateFormatter.ToDayMonthNameAndYear(updatedAt)
            : _dateFormatter.ToDaysAgo(updatedAt, _oneDayLag);
    }
}
