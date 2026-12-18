using SchoolAccount.Application.Abstractions.Clients.Guidance;

namespace SchoolAccount.Infrastructure.Clients.Guidance;

public static class GuidanceMapper
{
    public static GuidanceContent ToContent(GuidanceFileResponse file)
    {
        return new GuidanceContent
        {
            Title = file.Title,
            Caption = file.Caption,
            Overview = file.Overview,
            ImportantDates = file
                .ImportantDates.Select(importantDate => new GuidanceImportantDate
                {
                    Label = importantDate.Label,
                    Date = importantDate.Date,
                })
                .ToList(),
            UnderstandStatuses = file
                .UnderstandStatuses.Select(understandStatus => new GuidanceUnderstandStatus
                {
                    Name = understandStatus.Name,
                    Description = understandStatus.Description,
                })
                .ToList(),
            SupportService = new GuidanceSupportService
            {
                Title = file.SupportService.Title,
                Description = file.SupportService.Description,
                Url = file.SupportService.Url,
            },
            CallToAction = new GuidanceCallToAction
            {
                Label = file.CallToAction.Label,
                Url = file.CallToAction.Url,
            },
            Steps = file
                .Steps.OrderBy(step => step.Order)
                .Select(step => new GuidanceStep
                {
                    Order = step.Order,
                    Key = step.Key,
                    Title = step.Title,
                    Body = step.Body.Content,
                })
                .ToList(),
            Links = file
                .Links.Select(link => new GuidanceLink
                {
                    Title = link.Title,
                    Url = link.Url,
                    Description = link.Description,
                    LastUpdated = link.LastUpdated,
                })
                .ToList(),
        };
    }
}
