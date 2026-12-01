namespace SchoolAccount.Infrastructure.Clients.Collect.CensusJourney;

public class GetCensusJourneyApiResponse
{
    public GetCensusJourneyApiResponseStatus Status { get; init; }

    public IReadOnlyList<GetCensusJourneyApiResponseImportantDate> ImportantDates { get; init; } =
    [];

    public string GuidanceUrl { get; init; }
}

public class GetCensusJourneyApiResponseStatus
{
    public string Label { get; init; }
}

public class GetCensusJourneyApiResponseImportantDate
{
    public string Label { get; init; }
    public DateOnly Date { get; init; }
}
