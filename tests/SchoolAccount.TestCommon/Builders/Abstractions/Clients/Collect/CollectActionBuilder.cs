using SchoolAccount.Application.Abstractions.Clients.Collect;
using SchoolAccount.SharedKernel;

namespace SchoolAccount.TestCommon.Builders.Abstractions.Clients.Collect;

public class CollectActionBuilder
{
    private readonly List<CollectActionPhase> _timeline = [];
    private string _actionName = "Test action";
    private Uri? _guidanceUrl = new("https://example.com/guidance");
    private ActionState _currentState = ActionState.Open;
    private bool _interested = true;

    public static CollectActionBuilder ACollectAction()
    {
        return new CollectActionBuilder();
    }

    public CollectActionBuilder WithActionName(string actionName)
    {
        _actionName = actionName;
        return this;
    }

    public CollectActionBuilder WithGuidanceUrl(Uri? guidanceUrl)
    {
        _guidanceUrl = guidanceUrl;
        return this;
    }

    public CollectActionBuilder WithCurrentState(ActionState currentState)
    {
        _currentState = currentState;
        return this;
    }

    public CollectActionBuilder WithInterested(bool interested)
    {
        _interested = interested;
        return this;
    }

    public CollectActionBuilder WithPhase(string key, DateTimeOffset dateFrom)
    {
        _timeline.Add(new CollectActionPhase { Key = key, DateFrom = dateFrom });
        return this;
    }

    public CollectAction Build()
    {
        return new CollectAction
        {
            ActionName = _actionName,
            Timeline = _timeline,
            GuidanceUrl = _guidanceUrl,
            CurrentState = _currentState,
            Interested = _interested,
        };
    }
}
