using SchoolAccount.Application.Features.Collect.Actions.GetActionStatuses;
using SchoolAccount.SharedKernel;

namespace SchoolAccount.TestCommon.Builders.Features.Collect.Actions.GetActionStatuses;

public class GetActionStatusesResponseBuilder
{
    private readonly List<GetActionStatusesResponseAction> _actions = [];
    private string _id = "Test-id";
    private string _name = "Test School";
    private readonly bool _interesting = true;

    public static GetActionStatusesResponseBuilder AnActionStatusesResponse() => new();

    public GetActionStatusesResponseBuilder WithId(string id)
    {
        _id = id;
        return this;
    }

    public GetActionStatusesResponseBuilder WithName(string name)
    {
        _name = name;
        return this;
    }

    public GetActionStatusesResponseBuilder WithAction(
        string name,
        string status,
        int? errors = null,
        int? queries = null,
        DateTime? updatedAt = null
    )
    {
        _actions.Add(
            new GetActionStatusesResponseAction
            {
                Name = name,
                Status = new GetActionStatusesResponseStatus { Name = status },
                Errors = errors,
                Queries = queries,
                UpdatedAt = updatedAt,
            }
        );
        return this;
    }

    public GetActionStatusesResponse Build()
    {
        return new GetActionStatusesResponse
        {
            Id = _id,
            SchoolName = _name,
            Interesting = _interesting,
            Actions = _actions,
        };
    }

    public Result<List<GetActionStatusesResponse>> AsSuccess()
    {
        return Result.Success<List<GetActionStatusesResponse>>([Build()]);
    }

    public static readonly Error FetchFailed = Error.Failure(
        "ActionStatuses.Test",
        "Census statuses could not be fetched"
    );

    public static Result<List<GetActionStatusesResponse>> AsFailure(Error? error = null)
    {
        return Result.Failure<List<GetActionStatusesResponse>>(error ?? FetchFailed);
    }
}
