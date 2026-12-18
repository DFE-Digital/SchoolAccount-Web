using static SchoolAccount.Web.Mvc.Features.Shared.Formatting.StatusFormatter;

namespace SchoolAccount.Web.Mvc.Features.Shared.SchoolStatuses;

public class SchoolStatus
{
    public string Name { get; init; }

    public string Status { get; init; }

    public int? Errors { get; init; }

    public int? Queries { get; init; }

    public string UpdatedAt { get; init; }

    public bool IsUnavailable => Status is StatusUnavailableLabel;

    public bool ShowErrors => HasCounts && Errors is not null;

    public bool ShowQueries => HasCounts && Queries is not null;

    private bool HasCounts => Status is not (StatusUnavailableLabel or CollectNoDataStatus);

    public static SchoolStatus Unavailable(string name)
    {
        return new SchoolStatus
        {
            Name = name,
            Status = StatusUnavailableLabel,
            UpdatedAt = string.Empty,
        };
    }
}
