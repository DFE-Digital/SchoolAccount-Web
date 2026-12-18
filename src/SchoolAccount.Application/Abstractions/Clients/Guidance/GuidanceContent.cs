namespace SchoolAccount.Application.Abstractions.Clients.Guidance;

public record GuidanceContent
{
    public required string Title { get; init; }

    public required string Caption { get; init; }

    public required string Overview { get; init; }

    public IReadOnlyList<GuidanceImportantDate> ImportantDates { get; init; } = [];

    public IReadOnlyList<GuidanceUnderstandStatus> UnderstandStatuses { get; init; } = [];

    public required GuidanceSupportService SupportService { get; init; }

    public required GuidanceCallToAction CallToAction { get; init; }

    public IReadOnlyList<GuidanceStep> Steps { get; init; } = [];

    public IReadOnlyList<GuidanceLink> Links { get; init; } = [];
}

public record GuidanceImportantDate
{
    public required string Label { get; init; }

    public required DateOnly Date { get; init; }
}

public record GuidanceUnderstandStatus
{
    public required string Name { get; init; }

    public required string Description { get; init; }
}

public record GuidanceSupportService
{
    public required string Title { get; init; }

    public required string Description { get; init; }

    public required Uri Url { get; init; }
}

public record GuidanceCallToAction
{
    public required string Label { get; init; }

    public required Uri Url { get; init; }
}

public record GuidanceStep
{
    public required int Order { get; init; }

    public required string Key { get; init; }

    public required string Title { get; init; }

    public required string Body { get; init; }
}

public record GuidanceLink
{
    public required string Title { get; init; }

    public required Uri Url { get; init; }

    public required string Description { get; init; }

    public required DateOnly LastUpdated { get; init; }
}
