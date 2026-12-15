using SchoolAccount.Application.Abstractions.Clients.Collect;
using SchoolAccount.Application.Features.Actions.GetAction;
using SchoolAccount.SharedKernel.Authentication;
using SchoolAccount.Web.Mvc.Features.Shared.SchoolsStatusDetails;
using SchoolAccount.Web.Mvc.Features.Shared.StepByStep;
using SchoolAccount.Web.Mvc.Helpers;
using static SchoolAccount.Web.Mvc.Features.Shared.SchoolsStatusDetails.SchoolsStatusDetailsViewModel;

namespace SchoolAccount.Web.Mvc.Features.Journey;

public class JourneyViewModelBuilder(TimeProvider timeProvider)
{
    private readonly DateFormatter _dateFormatter = new(timeProvider);
    private readonly StatusFormatter _statusFormatter = new();
    private const int _oneDayLag = 1;

    public JourneyViewModel Build(
        GetActionResponse action,
        Organisation organisation,
        bool isCensusClosed
    )
    {
        var guidance = action.Guidance;

        return new JourneyViewModel
        {
            Organisation = organisation,
            Title = guidance.Title,
            Caption = guidance.Caption,
            Overview = guidance.Overview,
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
            SchoolsStatusDetails = new SchoolsStatusDetailsViewModel
            {
                OrganisationName = organisation.Name,
                SchoolStatuses = action
                    .Statuses.SelectMany(a =>
                        a.Actions.Select(x => new SchoolStatusDetails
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
            },
            IsCensusClosed = isCensusClosed,
        };
    }

    private string CalculateLastUpdated(DateTime updatedAt, bool isCensusClosed)
    {
        return isCensusClosed
            ? _dateFormatter.ToDayMonthNameAndYear(updatedAt)
            : _dateFormatter.ToDaysAgo(updatedAt, _oneDayLag);
    }
}
