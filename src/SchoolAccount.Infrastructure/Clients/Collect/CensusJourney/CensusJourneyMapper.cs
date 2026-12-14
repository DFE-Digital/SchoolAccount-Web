using SchoolAccount.Application.Features.Collect.GetCensusJourney.Responses;
using SchoolAccount.SharedKernel.Authentication;

namespace SchoolAccount.Infrastructure.Clients.Collect.CensusJourney;

public static class CensusJourneyMapper
{
    public static GetCensusJourneyApiRequest ToApiRequest(
        string id,
        string emailAddress,
        IReadOnlyList<Organisation> organisations
    )
    {
        return new GetCensusJourneyApiRequest
        {
            Id = id,
            Email = emailAddress,
            Organisations = organisations,
        };
    }

    public static GetCensusJourneyContentResponse ToResponse(
        GetCensusJourneyApiResponse apiResponse,
        GetCensusJourneyGuidanceContainerResponse guidanceContent
    )
    {
        return new GetCensusJourneyContentResponse
        {
            Title = guidanceContent.Title,
            Caption = guidanceContent.Caption,
            Overview = guidanceContent.Overview,
            Status = apiResponse.Status.Label,
            SupportService = new SupportService
            {
                Title = guidanceContent.SupportService.Title,
                Description = guidanceContent.SupportService.Description,
                Url = guidanceContent.SupportService.Url,
            },
            ImportantDates = apiResponse
                .ImportantDates.Select(importantDate => new ImportantDate
                {
                    Label = importantDate.Label,
                    Date = importantDate.Date,
                })
                .ToList(),
            UnderstandStatuses = guidanceContent
                .UnderstandStatuses.Select(understandStatus => new UnderstandStatus
                {
                    Name = understandStatus.Name,
                    Description = understandStatus.Description,
                })
                .ToList(),
            StepByStep = guidanceContent
                .Steps.OrderBy(step => step.Order)
                .Select(step => new StepByStep
                {
                    Order = step.Order,
                    Key = step.Key,
                    Title = step.Title,
                    Body = step.Body.Content,
                })
                .ToList(),
            CallToAction = new CallToAction
            {
                Url = guidanceContent.CallToAction.Url,
                Label = guidanceContent.CallToAction.Label,
            },
        };
    }
}
