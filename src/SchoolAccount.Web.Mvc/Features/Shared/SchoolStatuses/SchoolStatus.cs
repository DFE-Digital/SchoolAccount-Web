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
