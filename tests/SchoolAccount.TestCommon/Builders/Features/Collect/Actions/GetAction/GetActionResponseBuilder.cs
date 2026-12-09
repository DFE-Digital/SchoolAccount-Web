using SchoolAccount.Application.Features.Collect.Actions.GetAction;
using SchoolAccount.SharedKernel;

namespace SchoolAccount.TestCommon.Builders.Features.Collect.Actions.GetAction;

public class GetActionResponseBuilder
{
    private readonly List<GetActionResponsePhase> _timeline = [];
    private string _actionName = "Test action";
    private Uri? _guidanceUrl = new("https://example.com/guidance");
    private PhaseState _currentState;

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

    public GetActionResponseBuilder WithCurrentState(PhaseState currentState)
    {
        _currentState = currentState;
        return this;
    }

    public GetActionResponseBuilder WithPhase(string key, PhaseState state, DateTimeOffset dateFrom)
    {
        _timeline.Add(
            new GetActionResponsePhase
            {
                Key = key,
                State = state,
                DateFrom = dateFrom,
            }
        );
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
