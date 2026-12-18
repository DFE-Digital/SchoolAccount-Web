using System.Diagnostics.CodeAnalysis;
using static System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes;

namespace SchoolAccount.Infrastructure.Clients.Guidance;

[DynamicallyAccessedMembers(AllProperties | AllConstructors)]
public class GuidanceFileResponse
{
    public string Title { get; init; }

    public string Caption { get; init; }

    public string Overview { get; init; }

    public IReadOnlyList<GuidanceFileResponseImportantDate> ImportantDates { get; init; } = [];

    public GuidanceFileResponseSupportService SupportService { get; init; }

    public IReadOnlyList<GuidanceFileResponseUnderstandStatus> UnderstandStatuses { get; init; } =
    [];

    public required IReadOnlyList<GuidanceFileResponseStep> Steps { get; init; } = [];

    public required IReadOnlyList<GuidanceFileResponseLink> Links { get; init; } = [];

    public required GuidanceFileResponseCallToAction CallToAction { get; init; }
}

[DynamicallyAccessedMembers(AllProperties | AllConstructors)]
public class GuidanceFileResponseImportantDate
{
    public string Label { get; init; }
    public DateOnly Date { get; init; }
}

[DynamicallyAccessedMembers(AllProperties | AllConstructors)]
public sealed class GuidanceFileResponseSupportService
{
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required Uri Url { get; init; }
}

[DynamicallyAccessedMembers(AllProperties | AllConstructors)]
public class GuidanceFileResponseUnderstandStatus
{
    public string Name { get; init; }
    public string Description { get; init; }
}

[DynamicallyAccessedMembers(AllProperties | AllConstructors)]
public class GuidanceFileResponseStep
{
    public int Order { get; init; }
    public string Key { get; init; }
    public string Title { get; init; }
    public required GuidanceFileResponseStepBody Body { get; init; }
}

[DynamicallyAccessedMembers(AllProperties | AllConstructors)]
public class GuidanceFileResponseStepBody
{
    public string MimeType { get; init; }
    public required string Content { get; init; }
}

public record GuidanceFileResponseLink
{
    public required string Title { get; init; }

    public required Uri Url { get; init; }

    public required string Description { get; init; }

    public required DateOnly LastUpdated { get; init; }
}

[DynamicallyAccessedMembers(AllProperties | AllConstructors)]
public class GuidanceFileResponseCallToAction
{
    public string Label { get; init; }
    public Uri Url { get; init; }
}
