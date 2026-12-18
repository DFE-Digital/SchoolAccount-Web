using SchoolAccount.Web.Mvc.Features.Shared.Analytics;
using SchoolAccount.Web.Mvc.Features.Shared.LinkList;
using SchoolAccount.Web.Mvc.Features.Shared.StepByStep;

namespace SchoolAccount.Web.Mvc.Features.Journey;

public sealed class JourneyContentViewModel
{
    public OrganisationAnalyticsViewModel Analytics { get; init; }

    public string Title { get; init; }

    public string Caption { get; init; }

    public string? Overview { get; init; }

    public IReadOnlyList<ImportantDate> ImportantDates { get; init; } = [];

    public IReadOnlyList<UnderstandStatus> UnderstandStatuses { get; init; } = [];

    public StepByStepViewModelCollection? Steps { get; init; }

    public LinkListViewModel GuidanceLinks { get; init; }

    public SupportService SupportService { get; init; }

    public bool IsCensusClosed { get; init; }

    /// <summary>
    /// The user's guidance style in the guidance A/B test, from <see cref="GuidanceStyles"/>.
    /// </summary>
    public required string GuidanceStyle { get; init; }

    public bool DisplayImportantDates => ImportantDates.Any();

    public bool DisplayOverview => !string.IsNullOrWhiteSpace(Overview);

    public bool DisplayUnderstandStatuses => UnderstandStatuses.Any();

    public bool TryGetSteps(out StepByStepViewModelCollection steps)
    {
        steps = Steps!;
        return Steps?.HasItems() == true;
    }

    public string? FindStatusDescription(string status)
    {
        return UnderstandStatuses
            .FirstOrDefault(understandStatus => understandStatus.NameMatches(status))
            ?.Description;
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

    public bool NameMatches(string? status)
    {
        return string.Equals(Name.Trim(), status, StringComparison.OrdinalIgnoreCase);
    }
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
