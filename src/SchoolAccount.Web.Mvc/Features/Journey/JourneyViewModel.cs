using SchoolAccount.SharedKernel.Authentication;
using SchoolAccount.Web.Mvc.Features.Shared.Analytics;
using SchoolAccount.Web.Mvc.Features.Shared.SchoolsStatusDetails;
using SchoolAccount.Web.Mvc.Features.Shared.StepByStep;
using static SchoolAccount.Web.Mvc.Features.Shared.SchoolsStatusDetails.SchoolsStatusDetailsViewModel;

namespace SchoolAccount.Web.Mvc.Features.Journey;

public sealed class JourneyViewModel
{
    public Organisation Organisation { get; init; }

    public OrganisationAnalyticsViewModel Analytics => new(Organisation);

    public string Title { get; init; }

    public string Caption { get; init; }

    public string? Overview { get; init; }

    public SchoolsStatusDetailsViewModel SchoolsStatusDetails { get; init; }

    public IReadOnlyList<ImportantDate> ImportantDates { get; init; } = [];

    public IReadOnlyList<UnderstandStatus> UnderstandStatuses { get; init; } = [];

    public StepByStepViewModelCollection? Steps { get; init; }

    public SupportService SupportService { get; init; }

    public CallToAction CallToAction { get; init; }

    public bool MatView => !Organisation.IsEstablishment;

    public bool DisplayImportantDates => ImportantDates.Any();

    public bool DisplayOverview => !string.IsNullOrWhiteSpace(Overview);

    public bool DisplayUnderstandStatuses => UnderstandStatuses.Any();

    public bool AreAllSchoolStatusesUnavailable => SchoolsStatusDetails.AllStatusesUnavailable;

    public bool SchoolStatusIsUnavailableOrNoData =>
        SchoolsStatusDetails.AllStatusesUnavailable || SchoolsStatusDetails.AllStatusesNoData;

    public bool IsCensusClosed { get; init; }

    public string CurrentStatusDescription =>
        !MatView && DisplayUnderstandStatuses
            ? UnderstandStatuses
                .FirstOrDefault(s =>
                    string.Equals(s.Name?.Trim(), Status, StringComparison.OrdinalIgnoreCase)
                )
                ?.Description
                ?? string.Empty
            : string.Empty;

    public bool TryGetSteps(out StepByStepViewModelCollection steps)
    {
        steps = Steps!;
        return Steps?.HasItems() == true;
    }

    public SchoolStatusDetails? SingleSchoolStatusDetails =>
        SchoolsStatusDetails.SchoolStatuses is { Count: 1 } statusDetails ? statusDetails[0] : null;

    public string CurrentStatusDescription
    {
        get
        {
            if (MatView || !DisplayUnderstandStatuses)
            {
                return string.Empty;
            }

            var status = SingleSchoolStatusDetails?.Status;
            return UnderstandStatuses.FirstOrDefault(s => s.Name == status)?.Description
                ?? string.Empty;
        }
    }
}

public sealed class ImportantDate
{
    public string Label { get; init; }

    public string FormattedDate { get; init; }
}

public sealed class UnderstandStatus
{
    public string Name { get; init; }

    public string Description { get; init; }
}

public sealed class SupportService
{
    public required string Title { get; init; }

    public required string Description { get; init; }

    public required Uri Url { get; init; }
}

public sealed class CallToAction
{
    public Uri Url { get; init; }

    public string Label { get; init; }
}
