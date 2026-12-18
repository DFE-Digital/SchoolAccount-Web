using SchoolAccount.Application.Abstractions.Clients.Collect;
using SchoolAccount.Web.Mvc.Features.Shared.Formatting;

namespace SchoolAccount.Web.Mvc.Features.Shared.SchoolStatuses;

public class SchoolStatusBuilder(TimeProvider timeProvider)
{
    private const int _oneDayLag = 1;
    private readonly DateFormatter _dateFormatter = new(timeProvider);
    private readonly StatusFormatter _statusFormatter = new();

    public List<SchoolStatus> Build(
        IReadOnlyList<GetActionStatusesResponse> statuses,
        bool isCensusClosed
    )
    {
        return statuses
            .SelectMany(school =>
                school.Actions.Select(action => new SchoolStatus
                {
                    Name = school.SchoolName,
                    Status = _statusFormatter.FormatStatus(action.Status.Name),
                    Errors = action.Errors,
                    Queries = action.Queries,
                    UpdatedAt = action.UpdatedAt is null
                        ? string.Empty
                        : CalculateLastUpdated(action.UpdatedAt.Value, isCensusClosed),
                })
            )
            .ToList();
    }

    private string CalculateLastUpdated(DateTime updatedAt, bool isCensusClosed)
    {
        return isCensusClosed
            ? _dateFormatter.ToDayMonthNameAndYear(updatedAt)
            : _dateFormatter.ToDaysAgo(updatedAt, _oneDayLag);
    }
}
