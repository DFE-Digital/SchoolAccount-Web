namespace SchoolAccount.Infrastructure.Clients.Collect.CensusJourney;

public class GetCensusJourneyGuidanceContainerResponse
{
    public string Title { get; init; }

    public string Caption { get; init; }

    public string Overview { get; init; }

    public GetCensusJourneyContainerResponseSupportService SupportService { get; init; }

    public IReadOnlyList<GetCensusJourneyContainerResponseUnderstandStatus> UnderstandStatuses { get; init; } =
    [];

    public required IReadOnlyList<GetCensusJourneyContainerResponseStep> Steps { get; init; } = [];

    public required GetCensusJourneyContainerResponseCallToAction CallToAction { get; init; }
}

public sealed class GetCensusJourneyContainerResponseSupportService
{
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required Uri Url { get; init; }
}

public class GetCensusJourneyContainerResponseUnderstandStatus
{
    public string Name { get; init; }
    public string Description { get; init; }
}

public class GetCensusJourneyContainerResponseStep
{
    public int Order { get; init; }
    public string Key { get; init; }
    public string Title { get; init; }
    public required GetCensusJourneyContainerResponseStepBody Body { get; init; }
}

public class GetCensusJourneyContainerResponseStepBody
{
    public string MimeType { get; init; }
    public required string Content { get; init; }
}

public class GetCensusJourneyContainerResponseCallToAction
{
    public string Label { get; init; }
    public Uri Url { get; init; }
}
