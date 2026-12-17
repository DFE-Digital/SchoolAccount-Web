using SchoolAccount.Web.Mvc.Features.Shared.SchoolStatuses;

namespace SchoolAccount.Web.Mvc.Features.Journey;

public sealed class SingleSchoolJourneyViewModel
{
    public required JourneyContentViewModel Content { get; init; }

    public required SchoolStatus SchoolStatus { get; init; }

    public required CallToAction CallToAction { get; init; }

    public string? CurrentStatusDescription =>
        Content
            .UnderstandStatuses.FirstOrDefault(s => s.NameMatches(SchoolStatus.Status))
            ?.Description;
}
