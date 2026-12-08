using SchoolAccount.Application.Features.Collect.Actions.GetAction;
using SchoolAccount.Application.Features.Collect.GetCensusJourney.Responses;
using SchoolAccount.SharedKernel;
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
        GetCensusJourneyResponse getCensusJourneyResponse,
        Organisation organisation,
        bool isCensusClosed
    )
    {
        return new JourneyViewModel
        {
            Organisation = organisation,
            Title = getCensusJourneyResponse.Content.Title,
            Caption = getCensusJourneyResponse.Content.Caption,
            Overview = getCensusJourneyResponse.Content.Overview,
            Status = _statusFormatter.FormatStatus(getCensusJourneyResponse.Content.Status),
            ImportantDates = getCensusJourneyResponse
                .Content.ImportantDates.OrderBy(date => date.Date)
                .Select(date => new ImportantDate
                {
                    Label = date.Label,
                    FormattedDate = _dateFormatter.ToDayMonthNameAndYear(date.Date),
                })
                .ToList(),
            UnderstandStatuses = getCensusJourneyResponse
                .Content.UnderstandStatuses.Select(understandStatus => new UnderstandStatus
                {
                    Name = understandStatus.Name,
                    Description = understandStatus.Description,
                })
                .ToList(),
            SupportService = new SupportService
            {
                Title = getCensusJourneyResponse.Content.SupportService.Title,
                Description = getCensusJourneyResponse.Content.SupportService.Description,
                Url = getCensusJourneyResponse.Content.SupportService.Url,
            },
            CallToAction = new CallToAction
            {
                Label = getCensusJourneyResponse.Content.CallToAction.Label,
                Url = getCensusJourneyResponse.Content.CallToAction.Url,
            },
            Steps = StepByStepViewModelCollection
                .Create("Journey:StepByStep")
                .AddSteps(getCensusJourneyResponse.Content.StepByStep),
            MatSchoolsStatuses = !organisation.IsEstablishment
                ? new MultipleSchoolsStatusTableViewModel
                {
                    OrganisationName = organisation.Name,
                    SchoolStatuses = getCensusJourneyResponse
                        .SchoolStatuses.SelectMany(a =>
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
            IsCensusClosed =
                GetCurrentPhaseState(
                    getCensusJourneyResponse.Action.Timeline,
                    timeProvider.GetUtcNow()
                ) == PhaseState.Close,
        };
    }

    private string CalculateLastUpdated(DateTime updatedAt, bool isCensusClosed)
    {
        return isCensusClosed
            ? _dateFormatter.ToDayMonthNameAndYear(updatedAt)
            : _dateFormatter.ToDaysAgo(updatedAt, _oneDayLag);
    }

    private static PhaseState? GetCurrentPhaseState(
        IReadOnlyCollection<GetActionResponsePhase> phases,
        DateTimeOffset now
    ) => phases.Where(p => p.DateFrom <= now).MaxBy(p => p.DateFrom)?.State;
}
