using SchoolAccount.Application.Features.Collect.Actions.GetAction;
using SchoolAccount.SharedKernel;

namespace SchoolAccount.TestCommon.Builders.Features.Collect.Actions.GetAction;

public class GetActionResponseBuilder
{
    private readonly List<GetActionResponsePhase> _timeline = [];
    private string _actionName = "Test action";
    private Uri? _guidanceUrl = new("https://example.com/guidance");
    private ActionState _currentState = ActionState.Open;
    private bool _interested = true;

    public static GetActionResponseBuilder AnActionResponse() => new();

    public GetActionResponseBuilder WithActionName(string actionName)
    {
        _actionName = actionName;
        return this;
    }

    public GetActionResponseBuilder WithGuidanceUrl(Uri? guidanceUrl)
    {
        _guidanceUrl = guidanceUrl;
        return this;
    }

    public GetActionResponseBuilder WithCurrentState(ActionState currentState)
    {
        _currentState = currentState;
        return this;
    }

    public GetActionResponseBuilder WithInterested(bool interested)
    {
        _interested = interested;
        return this;
    }

    public GetActionResponseBuilder WithPhase(string key, DateTimeOffset dateFrom)
    {
        _timeline.Add(new GetActionResponsePhase { Key = key, DateFrom = dateFrom });
        return this;
    }

    public GetActionResponse Build()
    {
        return new GetActionResponse
        {
            ActionName = _actionName,
            Timeline = _timeline,
            GuidanceUrl = _guidanceUrl,
            CurrentState = _currentState,
            Interested = _interested,
        };
    }

    public Result<GetActionResponse> AsSuccess()
    {
        return Result.Success(Build());
    }

    public static readonly Error FetchFailed = Error.Failure(
        "GetAction.Test",
        "Action could not be fetched"
    );

    public static Result<GetActionResponse> AsFailure(Error? error = null)
    {
        return Result.Failure<GetActionResponse>(error ?? FetchFailed);
    }
}
