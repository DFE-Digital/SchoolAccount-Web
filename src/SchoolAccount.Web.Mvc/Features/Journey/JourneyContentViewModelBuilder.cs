using SchoolAccount.Application.Abstractions.Clients.Guidance;
using SchoolAccount.SharedKernel.Authentication;
using SchoolAccount.Web.Mvc.Features.Shared.Analytics;
using SchoolAccount.Web.Mvc.Features.Shared.Formatting;
using SchoolAccount.Web.Mvc.Features.Shared.LinkList;
using SchoolAccount.Web.Mvc.Features.Shared.StepByStep;
using GuidanceLink = SchoolAccount.Application.Abstractions.Clients.Guidance.GuidanceLink;

namespace SchoolAccount.Web.Mvc.Features.Journey;

public class JourneyContentViewModelBuilder(TimeProvider timeProvider)
{
    private readonly DateFormatter _dateFormatter = new(timeProvider);

    public JourneyContentViewModel Build(
        GuidanceContent guidance,
        Organisation organisation,
        bool isCensusClosed,
        string guidanceStyle
    )
    {
        return new JourneyContentViewModel
        {
            Analytics = new OrganisationAnalyticsViewModel(organisation),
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
            Steps = StepByStepViewModelCollection
                .Create("Journey:StepByStep")
                .AddSteps(guidance.Steps),
            GuidanceLinks = new LinkListViewModel
            {
                Links = guidance
                    .Links.Select(link => new LinkItem
                    {
                        Title = link.Title,
                        Url = link.Url,
                        Description = link.Description,
                        LastUpdated = _dateFormatter.ToDayMonthNameAndYear(link.LastUpdated),
                    })
                    .ToList(),
            },
            IsCensusClosed = isCensusClosed,
            GuidanceStyle = guidanceStyle,
        };
    }
}
